using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniFab.Api.Data;
using MiniFab.Api.Models;

namespace MiniFab.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController(FabDbContext db) : ControllerBase
{
    // GET /api/dashboard/wip : how many lots are at each step, by state
    [HttpGet("wip")]
    public async Task<IActionResult> Wip() =>
        Ok(await db.Steps
            .OrderBy(s => s.Sequence)
            .Select(s => new
            {
                s.Sequence,
                Step = s.Name,
                Queued = db.Lots.Count(l => l.CurrentStepId == s.Id && l.State == LotState.Queued),
                Processing = db.Lots.Count(l => l.CurrentStepId == s.Id && l.State == LotState.Processing),
                OnHold = db.Lots.Count(l => l.CurrentStepId == s.Id && l.State == LotState.OnHold)
            })
            .ToListAsync());

                // GET /api/dashboard/summary : numbers for the KPI tiles
    [HttpGet("summary")]
    public async Task<IActionResult> Summary()
    {
        var since = DateTime.UtcNow.AddHours(-24);
        return Ok(new
        {
            ActiveLots = await db.Lots.CountAsync(l => l.State != LotState.Completed),
            LotsOnHold = await db.Lots.CountAsync(l => l.State == LotState.OnHold),
            ToolsDown = await db.Equipment.CountAsync(e =>
                e.State == E10State.UnscheduledDown || e.State == E10State.ScheduledDown),
            Completed24h = await db.LotHistory.CountAsync(h =>
                h.Action == "TrackOut" && h.StepName == "Electrical Test" && h.Timestamp >= since)
        });
    }
}

