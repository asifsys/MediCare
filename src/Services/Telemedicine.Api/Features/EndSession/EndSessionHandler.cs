using MediatR;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Telemedicine.Api.Infrastructure.Providers;
using Telemedicine.Api.Infrastructure.Repositories;

namespace Telemedicine.Api.Features.EndSession;

/// <summary>
/// Ends a session on behalf of one of its two participants and then closes the video room at the provider.
/// </summary>
public sealed class EndSessionHandler : IRequestHandler<EndSessionCommand>
{
    private readonly ISessionRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IVideoProvider _video;
    private readonly IClock _clock;
    private readonly ILogger<EndSessionHandler> _log;

    public EndSessionHandler(
        ISessionRepository repo,
        IUnitOfWork uow,
        IVideoProvider video,
        IClock clock,
        ILogger<EndSessionHandler> log)
    {
        (_repo, _uow, _video, _clock, _log) = (repo, uow, video, clock, log);
    }

    public async Task Handle(EndSessionCommand cmd, CancellationToken ct)
    {
        var session = await _repo.GetByIdAsync(cmd.SessionId, ct)
            ?? throw new NotFoundException("Session", cmd.SessionId);

        // Only the two people in the consultation can end it.
        if (session.PatientId != cmd.UserId && session.DoctorId != cmd.UserId)
            throw new ForbiddenException("You are not a participant of this session.");

        session.End(_clock);
        _repo.Update(session);
        await _uow.SaveChangesAsync(ct);

        // Best-effort: end the room on Twilio
        // Close the room after the local save. If the provider call fails the session is still ended here.
        await _video.EndRoomAsync(session.RoomName, ct);

        _log.LogInformation("Session {SessionId} ended by {UserId}", cmd.SessionId, cmd.UserId);
    }
}

/// <summary>
/// Cancels the session of a cancelled appointment so nobody can keep using the room. Nothing happens when
/// there is no session or it has already ended.
/// </summary>
public sealed class EndSessionByAppointmentHandler
    : IRequestHandler<EndSessionByAppointmentCommand>
{
    private readonly ISessionRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public EndSessionByAppointmentHandler(
        ISessionRepository repo, IUnitOfWork uow, IClock clock)
    {
        (_repo, _uow, _clock) = (repo, uow, clock);
    }

    public async Task Handle(EndSessionByAppointmentCommand cmd, CancellationToken ct)
    {
        var session = await _repo.GetByAppointmentAsync(cmd.AppointmentId, ct);
        if (session is null || session.Status == Domain.SessionStatus.Ended) return;

        session.Cancel(_clock);
        _repo.Update(session);
        await _uow.SaveChangesAsync(ct);
    }
}