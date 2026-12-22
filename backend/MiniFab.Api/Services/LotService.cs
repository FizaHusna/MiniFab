using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using MiniFab.Api.Data;
using MiniFab.Api.Hubs;
using MiniFab.Api.Models;

namespace MiniFab.Api.Services;

// hub is optional: the API passes it in, unit tests don't (so tests still work)
public class LotService(FabDbContext db, IHubContext<FabHub>? hub = null)
{
    // ---------- Start a new lot at the first step ----------
    public async Task<Lot> StartLotAsync(string product)
    {
        var firstStep = await db.Steps.OrderBy(s => s.Sequence).FirstAsync();
        var count = await db.Lots.CountAsync();

        var lot = new Lot
        {
            LotNumber = $"LOT-{count + 1:0000}",
            Product = product,
            CurrentStepId = firstStep.Id,
            State = LotState.Queued
        };
        lot.History.Add(new LotHistory { Action = "Start", StepName = firstStep.Name });

        db.Lots.Add(lot);
        await db.SaveChangesAsync();
        await NotifyAsync("lotChanged", new { lotId = lot.Id });
        return lot;
    }

    // ---------- Track in: lot starts processing on a tool ----------
    public async Task TrackInAsync(int lotId, int equipmentId)
    {
        var lot = await GetLotAsync(lotId);
        var tool = await db.Equipment.FirstOrDefaultAsync(e => e.Id == equipmentId)
                   ?? throw new KeyNotFoundException($"Equipment {equipmentId} not found");

        if (lot.State != LotState.Queued)
            throw new InvalidOperationException($"{lot.LotNumber} is {lot.State}, not Queued");
        if (tool.StepId != lot.CurrentStepId)
            throw new InvalidOperationException($"{tool.Name} cannot run step {lot.CurrentStep.Name}");
        if (tool.State != E10State.Standby)
            throw new InvalidOperationException($"{tool.Name} is {tool.State}, not Standby");

        lot.State = LotState.Processing;
        lot.EquipmentId = tool.Id;
        await SetToolStateAsync(tool, E10State.Productive);

        AddHistory(lot, "TrackIn", tool.Name);
        await db.SaveChangesAsync();
        await NotifyAsync("lotChanged", new { lotId = lot.Id });
        await NotifyAsync("equipmentChanged", new { equipmentId = tool.Id });
    }

    // ---------- Track out: lot finishes and moves to the next step ----------
    public async Task TrackOutAsync(int lotId)
    {
        var lot = await GetLotAsync(lotId);
        if (lot.State != LotState.Processing)
            throw new InvalidOperationException($"{lot.LotNumber} is {lot.State}, not Processing");

        var tool = lot.Equipment!;
        var finishedStep = lot.CurrentStep;
        await SetToolStateAsync(tool, E10State.Standby);
        AddHistory(lot, "TrackOut", tool.Name);

        var nextStep = await db.Steps
            .Where(s => s.Sequence > finishedStep.Sequence)
            .OrderBy(s => s.Sequence)
            .FirstOrDefaultAsync();

        lot.EquipmentId = null;
        if (nextStep is null)
        {
            lot.State = LotState.Completed;
        }
        else
        {
            lot.CurrentStepId = nextStep.Id;
            lot.CurrentStep = nextStep;
            lot.State = LotState.Queued;

            // SPC: if this lot's measurement at the finished step broke a rule, hold it
            var alarm = await db.SpcAlarms
                .Where(a => a.LotId == lot.Id && a.StepId == finishedStep.Id && !a.Acknowledged)
                .OrderByDescending(a => a.Id)
                .FirstOrDefaultAsync();

            if (alarm is not null)
            {
                lot.State = LotState.OnHold;
                lot.HoldReason = $"SPC {alarm.Message}";
                AddHistory(lot, "Hold", null, lot.HoldReason);
            }
        }

        await db.SaveChangesAsync();
        await NotifyAsync("lotChanged", new { lotId = lot.Id });
        await NotifyAsync("equipmentChanged", new { equipmentId = tool.Id });
    }

    // ---------- Hold and release ----------
    public async Task HoldAsync(int lotId, string reason)
    {
        var lot = await GetLotAsync(lotId);
        if (lot.State != LotState.Queued)
            throw new InvalidOperationException($"Only Queued lots can be held ({lot.LotNumber} is {lot.State})");

        lot.State = LotState.OnHold;
        lot.HoldReason = reason;
        AddHistory(lot, "Hold", null, reason);
        await db.SaveChangesAsync();
        await NotifyAsync("lotChanged", new { lotId = lot.Id });
    }

    public async Task ReleaseAsync(int lotId)
    {
        var lot = await GetLotAsync(lotId);
        if (lot.State != LotState.OnHold)
            throw new InvalidOperationException($"{lot.LotNumber} is not on hold");

        lot.State = LotState.Queued;
        lot.HoldReason = null;
        AddHistory(lot, "Release");

        // Releasing = an engineer reviewed the lot, so its SPC alarms are acknowledged
        var openAlarms = await db.SpcAlarms
            .Where(a => a.LotId == lot.Id && !a.Acknowledged)
            .ToListAsync();
        foreach (var a in openAlarms) a.Acknowledged = true;

        await db.SaveChangesAsync();
        await NotifyAsync("lotChanged", new { lotId = lot.Id });
    }

    // ---------- Record a measurement and run SPC ----------
    public async Task AddMeasurementAsync(int lotId, double value)
    {
        var lot = await GetLotAsync(lotId);
        if (lot.State != LotState.Processing)
            throw new InvalidOperationException($"{lot.LotNumber} must be Processing to be measured");
        if (lot.CurrentStep.Parameter is null)
            throw new InvalidOperationException($"Step {lot.CurrentStep.Name} has no measured parameter");

        var measurement = new Measurement
        {
            LotId = lot.Id,
            StepId = lot.CurrentStepId,
            Value = value
        };
        db.Measurements.Add(measurement);
        await db.SaveChangesAsync();

        await EvaluateSpcAsync(lot, measurement);
        await NotifyAsync("measurementAdded", new { lotId = lot.Id, stepId = lot.CurrentStepId, value });
    }

    // ---------- Change a tool's E10 state by hand ----------
    public async Task ChangeEquipmentStateAsync(int equipmentId, E10State newState)
    {
        var tool = await db.Equipment.FirstOrDefaultAsync(e => e.Id == equipmentId)
                   ?? throw new KeyNotFoundException($"Equipment {equipmentId} not found");

        if (tool.State == E10State.Productive)
            throw new InvalidOperationException($"{tool.Name} is running a lot; track it out first");
        if (newState == E10State.Productive)
            throw new InvalidOperationException("Productive is set only by track-in");

        await SetToolStateAsync(tool, newState);
        await db.SaveChangesAsync();
        await NotifyAsync("equipmentChanged", new { equipmentId = tool.Id });
    }

    // ---------- SPC ----------
    private async Task EvaluateSpcAsync(Lot lot, Measurement measurement)
    {
        var stepId = lot.CurrentStepId;

        // 1. Get control limits; calculate them once we have enough measurements
        var limit = await db.ControlLimits.FirstOrDefaultAsync(c => c.StepId == stepId);
        if (limit is null)
        {
            var first = await db.Measurements
                .Where(m => m.StepId == stepId)
                .OrderBy(m => m.Id)
                .Take(SpcRules.SampleSize)
                .Select(m => m.Value)
                .ToListAsync();

            if (first.Count < SpcRules.SampleSize) return;   // still learning what "normal" is

            var (mean, sigma) = SpcRules.Limits(first);
            limit = new ControlLimit
            {
                StepId = stepId,
                Mean = mean,
                Sigma = sigma,
                Ucl = mean + 3 * sigma,
                Lcl = mean - 3 * sigma,
                SampleSize = first.Count
            };
            db.ControlLimits.Add(limit);
            await db.SaveChangesAsync();
        }

        // 2. Check the latest points against the rules (oldest → newest)
        var recent = await db.Measurements
            .Where(m => m.StepId == stepId)
            .OrderByDescending(m => m.Id)
            .Take(SpcRules.RunLength)
            .Select(m => m.Value)
            .ToListAsync();
        recent.Reverse();

        var violation = SpcRules.Check(recent, limit.Mean, limit.Ucl, limit.Lcl);
        if (violation is null) return;

        // 3. Out of control: flag the measurement and raise an alarm
        measurement.OutOfControl = true;
        db.SpcAlarms.Add(new SpcAlarm
        {
            LotId = lot.Id,
            StepId = stepId,
            MeasurementId = measurement.Id,
            Message = $"{lot.CurrentStep.Name}: {violation}"
        });
        await db.SaveChangesAsync();
        await NotifyAsync("spcAlarm", new { lotId = lot.Id, stepId });
    }

    // ---------- Helpers ----------
    private async Task<Lot> GetLotAsync(int lotId) =>
        await db.Lots
            .Include(l => l.CurrentStep)
            .Include(l => l.Equipment)
            .FirstOrDefaultAsync(l => l.Id == lotId)
        ?? throw new KeyNotFoundException($"Lot {lotId} not found");

    private void AddHistory(Lot lot, string action, string? equipmentName = null, string? comment = null) =>
        db.LotHistory.Add(new LotHistory
        {
            LotId = lot.Id,
            Action = action,
            StepName = lot.CurrentStep.Name,
            EquipmentName = equipmentName,
            Comment = comment
        });

    private async Task SetToolStateAsync(Equipment tool, E10State newState)
    {
        var now = DateTime.UtcNow;
        var open = await db.EquipmentStateLogs
            .FirstOrDefaultAsync(s => s.EquipmentId == tool.Id && s.End == null);
        if (open is not null) open.End = now;

        db.EquipmentStateLogs.Add(new EquipmentStateLog
        {
            EquipmentId = tool.Id, State = newState, Start = now
        });

        tool.State = newState;
        tool.StateSince = now;
    }

    // Tells every connected browser that something changed
    private Task NotifyAsync(string eventName, object data) =>
        hub is null ? Task.CompletedTask : hub.Clients.All.SendAsync(eventName, data);
}