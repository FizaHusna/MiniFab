using Microsoft.EntityFrameworkCore;
using MiniFab.Api.Data;
using MiniFab.Api.Models;
using MiniFab.Api.Services;

namespace MiniFab.Tests;

public class LotServiceTests
{
    // Each test gets its own fresh fab: 6 steps, 12 tools, 10 lots
    private static async Task<FabDbContext> CreateDbAsync()
    {
        var options = new DbContextOptionsBuilder<FabDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new FabDbContext(options);
        await SeedData.SeedAsync(db);
        return db;
    }

    // Finds a free tool that can run the lot's current step
    private static Task<Equipment> ToolForAsync(FabDbContext db, Lot lot) =>
        db.Equipment.FirstAsync(e => e.StepId == lot.CurrentStepId && e.State == E10State.Standby);

    [Fact]
    public async Task TrackIn_ToCorrectTool_StartsProcessing()
    {
        var db = await CreateDbAsync();
        var service = new LotService(db);
        var lot = await db.Lots.FirstAsync();
        var tool = await ToolForAsync(db, lot);

        await service.TrackInAsync(lot.Id, tool.Id);

        Assert.Equal(LotState.Processing, lot.State);
        Assert.Equal(tool.Id, lot.EquipmentId);
        Assert.Equal(E10State.Productive, tool.State);
    }

    [Fact]
    public async Task TrackIn_ToToolOfAnotherStep_IsRejected()
    {
        var db = await CreateDbAsync();
        var service = new LotService(db);
        var lot = await db.Lots.FirstAsync();
        var wrongTool = await db.Equipment.FirstAsync(e => e.StepId != lot.CurrentStepId);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.TrackInAsync(lot.Id, wrongTool.Id));

        Assert.Contains("cannot run step", ex.Message);
        Assert.Equal(LotState.Queued, lot.State);   // lot did not change
    }

    [Fact]
    public async Task TrackOut_MovesLotToNextStep()
    {
        var db = await CreateDbAsync();
        var service = new LotService(db);
        var lot = await db.Lots.FirstAsync();
        var tool = await ToolForAsync(db, lot);

        await service.TrackInAsync(lot.Id, tool.Id);
        await service.TrackOutAsync(lot.Id);

        var step = await db.Steps.FirstAsync(s => s.Id == lot.CurrentStepId);
        Assert.Equal(2, step.Sequence);              // now at Lithography
        Assert.Equal(LotState.Queued, lot.State);
        Assert.Null(lot.EquipmentId);
        Assert.Equal(E10State.Standby, tool.State);  // tool is free again
    }

    [Fact]
    public async Task Lot_ThatFinishesAllSteps_IsCompleted()
    {
        var db = await CreateDbAsync();
        var service = new LotService(db);
        var lot = await db.Lots.FirstAsync();

        for (int i = 0; i < 6; i++)                  // run all 6 steps
        {
            var tool = await ToolForAsync(db, lot);
            await service.TrackInAsync(lot.Id, tool.Id);
            await service.TrackOutAsync(lot.Id);
        }

        Assert.Equal(LotState.Completed, lot.State);
    }

    [Fact]
    public async Task LotOnHold_CannotTrackIn_UntilReleased()
    {
        var db = await CreateDbAsync();
        var service = new LotService(db);
        var lot = await db.Lots.FirstAsync();
        var tool = await ToolForAsync(db, lot);

        await service.HoldAsync(lot.Id, "Test hold");
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.TrackInAsync(lot.Id, tool.Id));

        await service.ReleaseAsync(lot.Id);
        await service.TrackInAsync(lot.Id, tool.Id);

        Assert.Equal(LotState.Processing, lot.State);
    }

    [Fact]
    public async Task Tool_RunningALot_CannotBeSetDown()
    {
        var db = await CreateDbAsync();
        var service = new LotService(db);
        var lot = await db.Lots.FirstAsync();
        var tool = await ToolForAsync(db, lot);
        await service.TrackInAsync(lot.Id, tool.Id);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.ChangeEquipmentStateAsync(tool.Id, E10State.UnscheduledDown));
    }

    [Fact]
    public async Task EveryAction_IsRecordedInHistory()
    {
        var db = await CreateDbAsync();
        var service = new LotService(db);
        var lot = await db.Lots.FirstAsync();
        var tool = await ToolForAsync(db, lot);

        await service.TrackInAsync(lot.Id, tool.Id);
        await service.TrackOutAsync(lot.Id);

        var actions = await db.LotHistory
            .Where(h => h.LotId == lot.Id)
            .OrderBy(h => h.Id)
            .Select(h => h.Action)
            .ToListAsync();

        Assert.Equal(["Start", "TrackIn", "TrackOut"], actions);
    }
}