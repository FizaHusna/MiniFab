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
    private static readonly string[] Products = ["MCU-28NM", "SENSOR-40NM"];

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
        using var scope = scopes.CreateScope();       // DbContext is "scoped": new one per tick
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
                // Normal distribution around the target, spread = 2% of target
                var value = NextGaussian(r.Target.Value, r.Target.Value * 0.02);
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
    }

    // Box-Muller: turns two random numbers into a normally distributed value
    private double NextGaussian(double mean, double sd)
    {
        var u1 = 1.0 - rng.NextDouble();
        var u2 = rng.NextDouble();
        return mean + sd * Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2);
    }
}