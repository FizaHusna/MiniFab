using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniFab.Api.Data;
using MiniFab.Api.Models;
using MiniFab.Api.Services;

namespace MiniFab.Api.Controllers;

[ApiController]
[Route("api/lots")]
public class LotsController(FabDbContext db, LotService lots) : ControllerBase
{
    // GET /api/lots                         : active lots only
    // GET /api/lots?includeCompleted=true   : latest 200 lots, including completed
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool includeCompleted = false)
    {
        IQueryable<Lot> query = includeCompleted
            ? db.Lots.OrderByDescending(l => l.Id).Take(200)
            : db.Lots.Where(l => l.State != LotState.Completed).OrderBy(l => l.Id);

        return Ok(await query
            .Select(l => new
            {
                l.Id, l.LotNumber, l.Product, l.WaferCount, l.State, l.HoldReason,
                Step = l.CurrentStep.Name,
                StepSequence = l.CurrentStep.Sequence,
                Equipment = l.Equipment != null ? l.Equipment.Name : null
            })
            .ToListAsync());
    }

    // GET /api/lots/5 : one lot with its full history
    [HttpGet("{id}")]
    public async Task<IActionResult> GetOne(int id)
    {
        var lot = await db.Lots
            .Where(l => l.Id == id)
            .Select(l => new
            {
                l.Id, l.LotNumber, l.Product, l.WaferCount, l.State, l.HoldReason, l.CreatedAt,
                Step = l.CurrentStep.Name,
                Equipment = l.Equipment != null ? l.Equipment.Name : null,
                History = db.LotHistory
                    .Where(h => h.LotId == l.Id)
                    .OrderBy(h => h.Timestamp)
                    .Select(h => new { h.Action, h.StepName, h.EquipmentName, h.Comment, h.Timestamp })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        return lot is null ? NotFound() : Ok(lot);
    }

    [HttpPost]
    public async Task<IActionResult> Start(StartLotRequest req)
    {
        var lot = await lots.StartLotAsync(req.Product);
        return Ok(new { lot.Id, lot.LotNumber });
    }

    [HttpPost("{id}/track-in")]
    public Task<IActionResult> TrackIn(int id, TrackInRequest req) => Run(() => lots.TrackInAsync(id, req.EquipmentId));

    [HttpPost("{id}/track-out")]
    public Task<IActionResult> TrackOut(int id) => Run(() => lots.TrackOutAsync(id));

    [HttpPost("{id}/hold")]
    public Task<IActionResult> Hold(int id, HoldRequest req) => Run(() => lots.HoldAsync(id, req.Reason));

    [HttpPost("{id}/release")]
    public Task<IActionResult> Release(int id) => Run(() => lots.ReleaseAsync(id));

    // Turns rule errors into clear HTTP responses (400 / 404)
    private static async Task<IActionResult> Run(Func<Task> action)
    {
        try
        {
            await action();
            return new OkResult();
        }
        catch (InvalidOperationException ex) { return new BadRequestObjectResult(new { error = ex.Message }); }
        catch (KeyNotFoundException ex) { return new NotFoundObjectResult(new { error = ex.Message }); }
    }
}