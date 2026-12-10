using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Doctor.Api.Features.AddAvailability;
using Doctor.Api.Features.AddSpecialty;
using Doctor.Api.Features.CreateDoctor;
using Doctor.Api.Features.DeleteDoctor;
using Doctor.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Doctor.Api.Features.GetAvailability;
using Doctor.Api.Features.GetDoctor;
using Doctor.Api.Features.SearchDoctors;
using Doctor.Api.Features.UpdateAvailability;
using Doctor.Api.Features.UpdateDoctor;

namespace Doctor.Api.Controllers;

/// <summary>
/// HTTP surface for the doctor directory and schedules. Browsing (search, profile, free slots) is anonymous
/// so patients can look around before signing up; anything that changes data requires the Doctor or Admin
/// role.
/// </summary>
[ApiController]
[Route("api/doctors")]
public class DoctorsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly DoctorDbContext _db;

    public DoctorsController(IMediator mediator, DoctorDbContext db)
    {
        _mediator = mediator;
        _db = db;
    }

    /// <summary>Active specialties available for the admin create/edit dropdown.</summary>
    [HttpGet("specialties")]
    [AllowAnonymous]
    public async Task<IActionResult> Specialties(CancellationToken ct)
    {
        var items = await _db.Specialties.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new { x.Id, x.Name, x.Code })
            .ToListAsync(ct);
        return Ok(items);
    }

    /// <summary>
    /// Public doctor directory search with text, specialty, column filters, sorting and paging.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Search(
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        [FromQuery] string? sortBy = null,
        [FromQuery] string sortDir = "desc",
        [FromQuery] string? q = null,
        [FromQuery] Guid? specialtyId = null,
        [FromQuery] string? filters = null,
        CancellationToken ct = default)
    {
        // The grid sends column filters as a JSON string in the query. Parse it safely and answer 400 for bad
        // JSON instead of failing with a 500.
        Dictionary<string, string>? parsed = null;
        if (!string.IsNullOrWhiteSpace(filters))
        {
            try { parsed = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(filters); }
            catch { return BadRequest(new { error = "Invalid filters JSON." }); }
        }
        var result = await _mediator.Send(new SearchDoctorsQuery(page, size, sortBy, sortDir, q, specialtyId, parsed), ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        return Ok(await _mediator.Send(new GetDoctorQuery(id), ct));
    }

    /// <summary>
    /// Creates a doctor profile. Restricted to administrators because the current command can assign a profile
    /// to any user ID.
    /// </summary>
    // NOTE: [Authorize] had been commented out, which let anyone create doctor profiles. Keep it enabled.
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(CreateDoctorCommand cmd, CancellationToken ct)
    {
        var id = await _mediator.Send(cmd, ct);
        return CreatedAtAction(nameof(Get), new { id }, new { id });
    }

    /// <summary>
    /// Updates a doctor. The id in the URL must match the id in the body. Restricted to administrators because
    /// the command can change verification and does not yet enforce profile ownership.
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(Guid id, UpdateDoctorCommand cmd, CancellationToken ct)
    {
        // The URL and body must agree on which doctor is being edited.
        if (cmd.Id != id) return BadRequest(new { error = "Id mismatch." });
        await _mediator.Send(cmd, ct);
        return NoContent();
    }

    /// <summary>
    /// Deletes the doctor profile and its owned specialties/availability. The identity account is retained.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new DeleteDoctorCommand(id), ct);
        return NoContent();
    }

    /// <summary>
    /// Public: a doctor's active weekly availability, used by the booking screen.
    /// </summary>
    [HttpGet("{id:guid}/slots")]
    [AllowAnonymous]
    public async Task<IActionResult> Slots(Guid id, CancellationToken ct)
    {
        return Ok(await _mediator.Send(new GetAvailabilityQuery(id), ct));
    }

    [HttpPost("{id:guid}/availability")]
    [Authorize(Roles = "Doctor,Admin")]
    public async Task<IActionResult> AddAvailability(Guid id, [FromBody] AddAvailabilityBody body, CancellationToken ct)
    {
        var slotId = await _mediator.Send( new AddAvailabilityCommand(id, body.DayOfWeek, body.StartTime, body.EndTime, body.SlotMinutes), ct);
        return Ok(new { id = slotId });
    }

    [HttpPut("{id:guid}/availability/{slotId:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateAvailability(Guid id, Guid slotId, [FromBody] UpdateAvailabilityBody body, CancellationToken ct)
    {
        await _mediator.Send(new UpdateAvailabilityCommand(id, slotId, body.Deactivate), ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/specialties")]
    [Authorize(Roles = "Doctor,Admin")]
    public async Task<IActionResult> AddSpecialty(Guid id, [FromBody] AddSpecialtyBody body, CancellationToken ct)
    {
        await _mediator.Send(new AddSpecialtyCommand(id, body.SpecialtyId), ct);
        return NoContent();
    }
}

/// <summary>
/// Request body for adding a weekly availability window: weekday, start and end time and the length of one
/// slot.
/// </summary>
public sealed record AddAvailabilityBody(DayOfWeek DayOfWeek, TimeOnly StartTime, TimeOnly EndTime, int SlotMinutes);
/// <summary>
/// Request body for changing an availability window (currently only deactivating it).
/// </summary>
public sealed record UpdateAvailabilityBody(bool Deactivate);
/// <summary>
/// Request body for tagging a doctor with a specialty.
/// </summary>
public sealed record AddSpecialtyBody(Guid SpecialtyId);
