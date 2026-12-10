using MediatR;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Microsoft.Extensions.Options;
using Telemedicine.Api.Domain;
using Telemedicine.Api.Infrastructure.Clients;
using Telemedicine.Api.Infrastructure.Providers;
using Telemedicine.Api.Infrastructure.Repositories;
using Telemedicine.Api.Options;

namespace Telemedicine.Api.Features.StartSession;

/// <summary>
/// Starts or resumes the consultation for an appointment. It verifies the appointment, that the caller is one
/// of its two participants and that it is a video visit that is still open, then gets or creates the session
/// and issues a video access token.
/// </summary>
public sealed class StartSessionHandler
    : IRequestHandler<StartSessionCommand, StartSessionResult>
{
    private readonly IAppointmentClient _appointments;
    private readonly IVideoProvider _video;
    private readonly ISessionRepository _sessions;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly VideoOptions _opts;

    public StartSessionHandler(
        IAppointmentClient appointments,
        IVideoProvider video,
        ISessionRepository sessions,
        IUnitOfWork uow,
        IClock clock,
        IOptions<VideoOptions> opts)
    {
        (_appointments, _video, _sessions, _uow, _clock, _opts)
            = (appointments, video, sessions, uow, clock, opts.Value);
    }

    public async Task<StartSessionResult> Handle(
        StartSessionCommand cmd, CancellationToken ct)
    {
        // 1. Verify appointment exists
        var appt = await _appointments.GetAsync(cmd.AppointmentId, ct)
            ?? throw new NotFoundException("Appointment", cmd.AppointmentId);

        // 2. Verify user is a participant
        if (appt.PatientId != cmd.UserId && appt.DoctorId != cmd.UserId)
            throw new ForbiddenException(
                "You are not a participant of this appointment.");

        // 3. Verify it's a video appointment
        if (!appt.Type.Equals("Video", StringComparison.OrdinalIgnoreCase))
            throw new DomainException("This appointment is not a video consultation.");

        // 4. Verify status allows starting
        if (appt.Status is "Cancelled" or "Completed")
            throw new DomainException(
                $"Cannot start a session for an appointment with status '{appt.Status}'.");

        // 5. Get or create session
        // A call that drops and is rejoined reuses the same session instead of creating a second one.
        var session = await _sessions.GetByAppointmentAsync(cmd.AppointmentId, ct);

        if (session is null)
        {
            session = TelemedSession.Create(
                appt.Id,
                appt.PatientId,
                appt.DoctorId,
                _video.Name,
                _opts.EnableRecording,
                _clock);

            await _sessions.AddAsync(session, ct);
        }

        session.Start(_clock);
        await _uow.SaveChangesAsync(ct);

        // 6. Issue video access token
        // NOTE: this lifetime is passed to the provider, but the Twilio implementation ignores it and uses
        // its default of one hour.
        var ttl = TimeSpan.FromMinutes(_opts.SessionTtlMinutes);
        // The identity other participants see in the room: the role plus the user id.
        var identity = $"{cmd.Role}-{cmd.UserId}";
        var token = await _video.CreateAccessTokenAsync(
            session.RoomName, identity, ttl, ct);

        return new StartSessionResult(
            session.Id,
            session.RoomName,
            token.Token,
            token.ExpiresAt,
            _video.Name,
            identity);
    }
}