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
        await SetToolStateAsync(tool, E10State.Standby);
        AddHistory(lot, "TrackOut", tool.Name);

        var nextStep = await db.Steps
            .Where(s => s.Sequence > lot.CurrentStep.Sequence)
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
            lot.State = LotState.Queued;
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
        await db.SaveChangesAsync();
        await NotifyAsync("lotChanged", new { lotId = lot.Id });
    }

    // ---------- Record a measurement for the lot's current step ----------
    public async Task AddMeasurementAsync(int lotId, double value)
    {
        var lot = await GetLotAsync(lotId);
        if (lot.State != LotState.Processing)
            throw new InvalidOperationException($"{lot.LotNumber} must be Processing to be measured");
        if (lot.CurrentStep.Parameter is null)
            throw new InvalidOperationException($"Step {lot.CurrentStep.Name} has no measured parameter");

        db.Measurements.Add(new Measurement
        {
            LotId = lot.Id,
            StepId = lot.CurrentStepId,
            Value = value
        });
        await db.SaveChangesAsync();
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