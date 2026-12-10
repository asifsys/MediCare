using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Telemedicine.Api.Features.EndSession;
using Telemedicine.Api.Features.GetSession;
using Telemedicine.Api.Features.StartRecording;
using Telemedicine.Api.Features.StartSession;
using Telemedicine.Api.Hubs;
using Telemedicine.Api.Infrastructure.Repositories;

namespace Telemedicine.Api.Controllers;

/// <summary>
/// HTTP surface for video consultations: start or join a session, look it up, end it and (for doctors) start
/// recording. It only identifies the caller; the rules about who may join are in the handlers.
/// </summary>
[ApiController]
[Route("api/telemed")]
[Authorize]
public class TelemedController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ISessionRepository _sessions;
    public TelemedController(IMediator m, ISessionRepository sessions)
    {
        _mediator = m;
        _sessions = sessions;
    }

    /// <summary>
    /// The caller's user id from the token's 'sub' claim; a token without it is rejected.
    /// </summary>
    private Guid CurrentUserId
    {
        get
        {
            return Guid.Parse(User.FindFirstValue("sub")
                ?? throw new UnauthorizedAccessException("Missing sub claim."));
        }
    }

    /// <summary>
    /// The caller's role from the token, defaulting to the least privileged role (Patient).
    /// </summary>
    private string CurrentRole
    {
        get
        {
            return User.FindFirstValue(ClaimTypes.Role) ?? "Patient";
        }
    }

    /// <summary>
    /// Start (or resume) a video consultation session for an appointment.
    /// Returns a Twilio access token and the room name.
    /// </summary>
    [HttpPost("sessions")]
    public async Task<IActionResult> Start(
        [FromBody] StartSessionBody body, CancellationToken ct)
    {
        var result = await _mediator.Send(
            new StartSessionCommand(body.AppointmentId, CurrentUserId, CurrentRole), ct);
        return Ok(result);
    }

    /// <summary>
    /// Who is currently in the video room of an appointment. A doctor polls this to see that the remote patient
    /// has connected and can then start the telehealth visit and examination. Only the two participants (or an
    /// admin) may ask.
    /// </summary>
    [HttpGet("appointments/{appointmentId:guid}/presence")]
    public async Task<IActionResult> Presence(Guid appointmentId, CancellationToken ct)
    {
        var session = await _sessions.GetByAppointmentAsync(appointmentId, ct);
        if (session is null)
            return Ok(new { exists = false, status = "None", patientOnline = false, doctorOnline = false });

        if (CurrentRole != "Admin" && session.PatientId != CurrentUserId && session.DoctorId != CurrentUserId)
            return Forbid();

        return Ok(new
        {
            exists = true,
            status = session.Status.ToString(),
            sessionId = session.Id,
            roomName = session.RoomName,
            patientOnline = TelemedPresence.IsOnline(session.RoomName, "Patient"),
            doctorOnline = TelemedPresence.IsOnline(session.RoomName, "Doctor")
        });
    }

    /// <summary>
    /// Get session details by id.
    /// </summary>
    [HttpGet("sessions/{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        return Ok(await _mediator.Send(new GetSessionQuery(id), ct));
    }

    /// <summary>
    /// End an active session.
    /// </summary>
    [HttpPost("sessions/{id:guid}/end")]
    public async Task<IActionResult> End(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new EndSessionCommand(id, CurrentUserId), ct);
        return NoContent();
    }

    /// <summary>
    /// Start recording (doctor only).
    /// </summary>
    [HttpPost("sessions/{id:guid}/recording/start")]
    [Authorize(Roles = "Doctor,Admin")]
    public async Task<IActionResult> StartRecording(Guid id, CancellationToken ct)
    {
        return Ok(await _mediator.Send(new StartRecordingCommand(id, CurrentUserId), ct));
    }
}

/// <summary>
/// Request body for starting a session: the appointment it belongs to.
/// </summary>
public sealed record StartSessionBody(Guid AppointmentId);