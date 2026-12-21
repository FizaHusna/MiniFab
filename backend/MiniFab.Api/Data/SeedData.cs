using Microsoft.EntityFrameworkCore;
using MiniFab.Api.Models;

namespace MiniFab.Api.Data;

public static class SeedData
{
    public static async Task SeedAsync(FabDbContext db)
    {
        // Only seed once: if steps already exist, do nothing
        if (await db.Steps.AnyAsync()) return;

        // 1. The process route (6 steps)
        var steps = new List<Step>
        {
            new() { Sequence = 1, Name = "Oxidation" },
            new() { Sequence = 2, Name = "Lithography" },
            new() { Sequence = 3, Name = "Etch" },
            new() { Sequence = 4, Name = "Deposition", Parameter = "Film thickness (nm)", Target = 100 },
            new() { Sequence = 5, Name = "CMP", Parameter = "Remaining thickness (nm)", Target = 80 },
            new() { Sequence = 6, Name = "Electrical Test" },
        };
        db.Steps.AddRange(steps);
        await db.SaveChangesAsync();

        // 2. Two tools per step (12 tools)
        var codes = new[] { "OXI", "LITHO", "ETCH", "DEP", "CMP", "TEST" };
        for (int i = 0; i < steps.Count; i++)
        {
            for (int n = 1; n <= 2; n++)
            {
                db.Equipment.Add(new Equipment
                {
                    Name = $"{codes[i]}-{n:00}",        // e.g. ETCH-01
                    StepId = steps[i].Id,
                    State = E10State.Standby
                });
            }
        }

        // 3. Ten starting lots, all queued at step 1
        var products = new[] { "MCU-28NM", "SENSOR-40NM" };
        for (int i = 1; i <= 10; i++)
        {
            var lot = new Lot
            {
                LotNumber = $"LOT-{i:0000}",            // e.g. LOT-0001
                Product = products[i % 2],
                CurrentStepId = steps[0].Id,
                State = LotState.Queued
            };
            lot.History.Add(new LotHistory { Action = "Start", StepName = steps[0].Name });
            db.Lots.Add(lot);
        }

        await db.SaveChangesAsync();
    }
}