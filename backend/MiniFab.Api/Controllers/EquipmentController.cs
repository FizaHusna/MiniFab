using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniFab.Api.Data;
using MiniFab.Api.Models;
using MiniFab.Api.Services;

namespace MiniFab.Api.Controllers;

[ApiController]
[Route("api/equipment")]
public class EquipmentController(FabDbContext db, LotService lots) : ControllerBase
{
    // GET /api/equipment : all tools with their E10 state
    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await db.Equipment
            .OrderBy(e => e.Step.Sequence).ThenBy(e => e.Name)
            .Select(e => new
            {
                e.Id, e.Name, e.State, e.StateSince,
                Step = e.Step.Name,
                RunningLot = db.Lots
                    .Where(l => l.EquipmentId == e.Id)
                    .Select(l => l.LotNumber)
                    .FirstOrDefault()
            })
            .ToListAsync());

    // PUT /api/equipment/3/state : change a tool's state (e.g. to UnscheduledDown)
    [HttpPut("{id}/state")]
    public async Task<IActionResult> ChangeState(int id, ChangeStateRequest req)
    {
        try
        {
            await lots.ChangeEquipmentStateAsync(id, req.State);
            return Ok();
        }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
    }
}