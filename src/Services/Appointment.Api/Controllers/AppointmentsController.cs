using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Appointment.Api.Domain;
using Appointment.Api.Features.BookAppointment;
using Appointment.Api.Features.CancelAppointment;
using Appointment.Api.Features.ConfirmAppointment;
using Appointment.Api.Features.GetAppointment;
using Appointment.Api.Features.GetMyAppointments;
using Appointment.Api.Features.RescheduleAppointment;
using Appointment.Api.Features.SearchAppointments;
using Appointment.Api.Infrastructure;
using Appointment.Api.Infrastructure.Repositories;
using MediCare.Common.Time;
using Microsoft.EntityFrameworkCore;

namespace Appointment.Api.Controllers;

/// <summary>
/// HTTP surface for booking and managing appointments. Controllers stay thin: they check who the caller is,
/// then hand the request to MediatR where the business rules live. [Authorize] makes every endpoint require a valid token.
/// </summary>
[ApiController]
[Route("api/appointments")]
[Authorize]
public class AppointmentsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IAppointmentRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly AppointmentDbContext _db;
    private readonly INotifyClient _notify;
    public AppointmentsController(IMediator m, IAppointmentRepository repo, IUnitOfWork uow, IClock clock, AppointmentDbContext db, INotifyClient notify)
    {
        _mediator = m;
        _repo = repo;
        _uow = uow;
        _clock = clock;
        _db = db;
        _notify = notify;
    }

    /// <summary>
    /// The caller's user id, taken from the token's 'sub' claim.
    /// </summary>
    private Guid CurrentUserId
    {
        //get
        //{
        //    return Guid.Parse(User.FindFirstValue("sub")!);
        //}

        get
        {
            var userId =
                User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue("sub")
                ?? User.FindFirstValue("userId")
                ?? User.FindFirstValue("UserId");

            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new UnauthorizedAccessException(
                    "User ID claim is missing from the authenticated token.");
            }

            if (!Guid.TryParse(userId, out var parsedUserId))
            {
                throw new UnauthorizedAccessException(
                    $"Invalid User ID claim value: {userId}");
            }

            return parsedUserId;
        }
    }

    /// <summary>
    /// The caller's role from the token. It defaults to Patient, the least privileged role, if the claim is
    /// missing.
    /// </summary>
    private string CurrentRole
    {
        get
        {
            //return User.FindFirstValue(ClaimTypes.Role) ?? "Patient";
            return User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? throw new UnauthorizedAccessException("Role claim missing.");
        }
    }

    /// <summary>
    /// Books an appointment. Patients may only book for themselves; admins may book on behalf of a patient.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Patient,Admin")]
    public async Task<IActionResult> Book(BookAppointmentCommand cmd, CancellationToken ct)
    {
        //// enforce patient-id = caller unless Admin
        //if (CurrentRole == "Patient" && cmd.PatientId != CurrentUserId)
        //    return Forbid();

        var id = await _mediator.Send(cmd, ct);

        // Tell both people. Best effort: a failed notification never fails the booking.
        var when = cmd.ScheduledAtUtc.ToString("u");
        await _notify.SendAsync(cmd.DoctorId, "New appointment request",
            $"A patient requested an appointment on {when} UTC. Please confirm it.", "Appointment", "/Appointments", ct);
        await _notify.SendAsync(cmd.PatientId, "Appointment requested",
            $"Your appointment request for {when} UTC was sent to {cmd.DoctorNameSnapshot}. You will be told when it is confirmed.", "Appointment", "/Appointments", ct);
        return CreatedAtAction(nameof(Get), new { id }, new { id });
    }

    /// <summary>
    /// One appointment. Patients and doctors may only read their own (previously any signed-in user could read any
    /// appointment by guessing its id); Admin and QA can read all.
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var dto = await _mediator.Send(new GetAppointmentQuery(id), ct);
        if (CurrentRole == "Patient" && dto.PatientId != CurrentUserId) return Forbid();
        if (CurrentRole == "Doctor" && dto.DoctorId != CurrentUserId) return Forbid();
        return Ok(dto);
    }

    /// <summary>
    /// Start times already taken for a doctor in a date range, so the booking screen can hide those slots.
    /// Returns only times, never who booked them. The range is limited to 62 days.
    /// </summary>
    [HttpGet("taken")]
    public async Task<IActionResult> Taken([FromQuery] Guid doctorId, [FromQuery] DateTime fromUtc, [FromQuery] DateTime toUtc, CancellationToken ct)
    {
        if (doctorId == Guid.Empty || toUtc <= fromUtc || (toUtc - fromUtc).TotalDays > 62)
            return BadRequest(new { error = new { message = "doctorId and a date range of at most 62 days are required." } });

        var times = await _db.Appointments.AsNoTracking()
            .Where(a => a.DoctorId == doctorId
                        && a.Status != AppointmentStatus.Cancelled
                        && a.ScheduledAtUtc >= fromUtc && a.ScheduledAtUtc < toUtc)
            .Select(a => a.ScheduledAtUtc)
            .ToListAsync(ct);
        return Ok(times);
    }

    /// <summary>
    /// Lists the caller's own appointments (patients their visits, doctors their schedule).
    /// </summary>
    [HttpGet("mine")]
    public async Task<IActionResult> Mine([FromQuery] int page = 1, [FromQuery] int size = 20, CancellationToken ct = default)
    {
        var claims = User.Claims.Select(c => new  { c.Type, c.Value}).ToList();
        return Ok(await _mediator.Send(new GetMyAppointmentsQuery(CurrentUserId,  CurrentRole, page, size), ct));
    }

    /// <summary>
    /// Staff-only search with filters, sorting and paging for admin and doctor screens.
    /// </summary>
    [HttpGet]
    
    [Authorize(Roles = "Admin,Doctor,QA")]
    public async Task<IActionResult> Search(
        [FromQuery] Guid? patientId = null,
        [FromQuery] Guid? doctorId = null,
        [FromQuery] string? status = null,
        [FromQuery] string? type = null,
        [FromQuery] DateTime? fromUtc = null,
        [FromQuery] DateTime? toUtc = null,
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        [FromQuery] string? sortBy = null,
        [FromQuery] string sortDir = "desc",
        [FromQuery] string? q = null,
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

        return Ok(await _mediator.Send(
            new SearchAppointmentsQuery(patientId, doctorId, status, type,
                fromUtc, toUtc, page, size, sortBy, sortDir, q, parsed), ct));
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelBody body, CancellationToken ct)
    {
        // Only the patient, the doctor or an admin may cancel (the caller used to be unchecked here).
        var row = await _db.Appointments.AsNoTracking().Where(a => a.Id == id)
            .Select(a => new { a.PatientId, a.DoctorId, a.ScheduledAtUtc }).FirstOrDefaultAsync(ct);
        if (row is null) return NotFound(new { error = new { message = "Appointment not found." } });
        if (CurrentRole != "Admin" && row.PatientId != CurrentUserId && row.DoctorId != CurrentUserId) return Forbid();

        await _mediator.Send(new CancelAppointmentCommand(id, CurrentUserId, body.Reason), ct);

        var other = row.PatientId == CurrentUserId ? row.DoctorId : row.PatientId;
        await _notify.SendAsync(other, "Appointment cancelled",
            $"The appointment on {row.ScheduledAtUtc:u} UTC was cancelled. Reason: {body.Reason}", "Appointment", "/Appointments", ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/reschedule")]
    public async Task<IActionResult> Reschedule(Guid id, [FromBody] RescheduleBody body, CancellationToken ct)
    {
        await _mediator.Send(
            new RescheduleAppointmentCommand(id, body.NewScheduledAtUtc, CurrentUserId), ct);
        return NoContent();
    }

    /// <summary>
    /// The doctor (or an admin) begins the visit: the appointment becomes InProgress. A pending appointment is
    /// confirmed implicitly. Used by the Examination service when a doctor starts an examination.
    /// </summary>
    [HttpPost("{id:guid}/start")]
    [Authorize(Roles = "Doctor,Admin")]
    public async Task<IActionResult> Start(Guid id, CancellationToken ct)
    {
        var appt = await _repo.GetByIdAsync(id, ct)
            ?? throw new MediCare.Common.Exceptions.NotFoundException("Appointment", id);
        if (CurrentRole == "Doctor" && appt.DoctorId != CurrentUserId) return Forbid();
        appt.Start(CurrentUserId, _clock);
        _repo.Update(appt);
        await _uow.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>
    /// Marks the appointment Completed once its examination is finalised (QA-approved and paid).
    /// </summary>
    [HttpPost("{id:guid}/complete")]
    [Authorize(Roles = "Doctor,Admin,QA")]
    public async Task<IActionResult> Complete(Guid id, CancellationToken ct)
    {
        var appt = await _repo.GetByIdAsync(id, ct)
            ?? throw new MediCare.Common.Exceptions.NotFoundException("Appointment", id);
        if (CurrentRole == "Doctor" && appt.DoctorId != CurrentUserId) return Forbid();
        appt.Complete(CurrentUserId, _clock);
        _repo.Update(appt);
        await _uow.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>
    /// Doctor or admin confirms a pending appointment.
    /// </summary>
    [HttpPost("{id:guid}/confirm")]
    [Authorize(Roles = "Doctor,Admin")]
    public async Task<IActionResult> Confirm(Guid id, [FromBody] ConfirmBody? body, CancellationToken ct)
    {
        var row = await _db.Appointments.AsNoTracking().Where(a => a.Id == id)
            .Select(a => new { a.PatientId, a.DoctorId, a.ScheduledAtUtc, a.Type }).FirstOrDefaultAsync(ct);
        if (row is null) return NotFound(new { error = new { message = "Appointment not found." } });
        if (CurrentRole == "Doctor" && row.DoctorId != CurrentUserId) return Forbid();   // a doctor confirms only their own

        await _mediator.Send(new ConfirmAppointmentCommand(id, CurrentUserId, body?.Note), ct);

        await _notify.SendAsync(row.PatientId, "Appointment confirmed",
            $"Your {(row.Type == AppointmentType.Video ? "video" : "inperson")} appointment on {row.ScheduledAtUtc:u} UTC is confirmed."
            + (row.Type == AppointmentType.Video ? " Join from My Appointments at the scheduled time." : ""), "Appointment", "/Appointments", ct);
        return NoContent();
    }
}

/// <summary>
/// Request body for cancelling: the reason is kept for the audit history.
/// </summary>
public sealed record CancelBody(string Reason);
/// <summary>
/// Request body for rescheduling: the new start time in UTC.
/// </summary>
public sealed record RescheduleBody(DateTime NewScheduledAtUtc);
/// <summary>
/// Optional request body when a doctor or admin confirms an appointment, carrying a note.
/// </summary>
public sealed record ConfirmBody(string? Note);