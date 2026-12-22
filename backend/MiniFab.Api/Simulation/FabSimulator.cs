using Microsoft.EntityFrameworkCore;
using MiniFab.Api.Data;
using MiniFab.Api.Models;
using MiniFab.Api.Services;

namespace MiniFab.Api.Simulation;

public class FabSimulator(
    IServiceScopeFactory scopes,
    IConfiguration config,
    ILogger<FabSimulator> logger) : BackgroundService
{
    private readonly Random rng = new();
    private readonly bool enabled = config.GetValue("Simulation:Enabled", true);
    private readonly int tickSeconds = config.GetValue("Simulation:TickSeconds", 2);
    private readonly int maxActiveLots = config.GetValue("Simulation:MaxActiveLots", 15);
    private readonly int spcReviewSeconds = config.GetValue("Simulation:SpcReviewSeconds", 45);
    private static readonly string[] Products = ["MCU-28NM", "SENSOR-40NM"];

    // Active process drifts per step: how far the process has shifted, and for how many more measurements
    private readonly Dictionary<int, (double Offset, int Remaining)> drifts = new();

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        if (!enabled)
        {
            logger.LogInformation("Fab simulator is disabled");
            return;
        }

        logger.LogInformation("Fab simulator started (every {Seconds}s)", tickSeconds);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(tickSeconds));

        while (await timer.WaitForNextTickAsync(stop))
        {
            try
            {
                await TickAsync();
            }
            catch (Exception ex)
            {
                // One bad tick should never stop the whole fab
                logger.LogWarning(ex, "Simulator tick failed");
            }
        }
    }

    // One round of fab work
    private async Task TickAsync()
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FabDbContext>();
        var lots = scope.ServiceProvider.GetRequiredService<LotService>();
        var now = DateTime.UtcNow;

        // 1. Start a new lot if the line is not full
        var active = await db.Lots.CountAsync(l => l.State != LotState.Completed);
        if (active < maxActiveLots)
        {
            await lots.StartLotAsync(Products[rng.Next(Products.Length)]);
        }

        // 2. Finish lots that have processed long enough (at least 5 s, then random)
        var running = await db.Lots
            .Where(l => l.State == LotState.Processing)
            .Select(l => new
            {
                l.Id,
                l.CurrentStepId,
                l.Equipment!.StateSince,
                l.CurrentStep.Parameter,
                l.CurrentStep.Target
            })
            .ToListAsync();

        foreach (var r in running)
        {
            var seconds = (now - r.StateSince).TotalSeconds;
            if (seconds < 5 || rng.NextDouble() > 0.4) continue;   // still processing

            if (r.Parameter is not null && r.Target is not null)
            {
                var sd = r.Target.Value * 0.02;                       // normal spread = 2% of target
                var value = NextGaussian(r.Target.Value, sd) + Disturbance(r.CurrentStepId, sd);
                await lots.AddMeasurementAsync(r.Id, Math.Round(value, 2));
            }

            await lots.TrackOutAsync(r.Id);
        }

        // 3. Dispatch queued lots to free tools (oldest lot first)
        var queued = await db.Lots
            .Where(l => l.State == LotState.Queued)
            .OrderBy(l => l.Id)
            .Select(l => new { l.Id, l.CurrentStepId })
            .ToListAsync();

        foreach (var q in queued)
        {
            var tool = await db.Equipment
                .Where(e => e.StepId == q.CurrentStepId && e.State == E10State.Standby)
                .OrderBy(e => e.Name)
                .FirstOrDefaultAsync();

            if (tool is not null)
            {
                await lots.TrackInAsync(q.Id, tool.Id);
            }
        }

        // 4. Random breakdowns and repairs
        var tools = await db.Equipment.ToListAsync();
        foreach (var t in tools)
        {
            if (t.State == E10State.Standby && rng.NextDouble() < 0.01)
            {
                await lots.ChangeEquipmentStateAsync(t.Id, E10State.UnscheduledDown);
                logger.LogWarning("{Tool} broke down", t.Name);
            }
            else if (t.State == E10State.UnscheduledDown
                     && (now - t.StateSince).TotalSeconds > 20
                     && rng.NextDouble() < 0.2)
            {
                await lots.ChangeEquipmentStateAsync(t.Id, E10State.Standby);
                logger.LogInformation("{Tool} repaired", t.Name);
            }
        }

        // 5. "Engineer review": release SPC holds after a while
        //    (manual holds stay until you release them yourself)
        var spcHolds = await db.Lots
            .Where(l => l.State == LotState.OnHold
                        && l.HoldReason != null
                        && l.HoldReason.StartsWith("SPC"))
            .Select(l => new
            {
                l.Id,
                l.LotNumber,
                HeldAt = db.LotHistory
                    .Where(h => h.LotId == l.Id && h.Action == "Hold")
                    .Max(h => (DateTime?)h.Timestamp)
            })
            .ToListAsync();

        foreach (var h in spcHolds)
        {
            if (h.HeldAt is not null && (now - h.HeldAt.Value).TotalSeconds > spcReviewSeconds)
            {
                await lots.ReleaseAsync(h.Id);
                logger.LogInformation("Engineer reviewed and released {Lot}", h.LotNumber);
            }
        }
    }

    // Adds realistic process problems on top of normal variation
    private double Disturbance(int stepId, double sd)
    {
        // A drift is already happening: keep the process shifted
        if (drifts.TryGetValue(stepId, out var d))
        {
            if (d.Remaining <= 1) drifts.Remove(stepId);
            else drifts[stepId] = (d.Offset, d.Remaining - 1);
            return d.Offset;
        }

        var direction = rng.Next(2) == 0 ? 1 : -1;

        // 3% chance: start a slow drift of 1.5 sigma for the next 12 measurements (SPC Rule 2)
        if (rng.NextDouble() < 0.03)
        {
            var offset = direction * 1.5 * sd;
            drifts[stepId] = (offset, 12);
            logger.LogWarning("Process drift started at step {StepId} ({Offset:+0.0;-0.0})", stepId, offset);
            return offset;
        }

        // 2% chance: a sudden spike of 4 sigma (SPC Rule 1)
        if (rng.NextDouble() < 0.02)
        {
            return direction * 4 * sd;
        }

        return 0;
    }

    // Box-Muller: turns two random numbers into a normally distributed value
    private double NextGaussian(double mean, double sd)
    {
        var u1 = 1.0 - rng.NextDouble();
        var u2 = rng.NextDouble();
        return mean + sd * Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2);
    }
}