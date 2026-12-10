using MediatR;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Telemedicine.Api.Infrastructure.Repositories;

namespace Telemedicine.Api.Features.StartRecording;

/// <summary>
/// Checks that the caller is the consulting doctor and that recording is enabled. It does not start a
/// recording yet; it only returns the current state until the provider's recording API is wired in.
/// </summary>
public sealed class StartRecordingHandler
    : IRequestHandler<StartRecordingCommand, RecordingResult>
{
    private readonly ISessionRepository _repo;
    private readonly IUnitOfWork _uow;

    public StartRecordingHandler(ISessionRepository repo, IUnitOfWork uow)
    {
        (_repo, _uow) = (repo, uow);
    }

    public async Task<RecordingResult> Handle(
        StartRecordingCommand cmd, CancellationToken ct)
    {
        var session = await _repo.GetByIdAsync(cmd.SessionId, ct)
            ?? throw new NotFoundException("Session", cmd.SessionId);

        // Only the consulting doctor may record, as recording is a privacy-sensitive action.
        if (session.DoctorId != cmd.UserId)
            throw new ForbiddenException("Only the consulting doctor can start recording.");

        if (!session.RecordingEnabled)
            throw new DomainException("Recording is not enabled for this session.");

        // Real implementation would call Twilio's Composition/Recording API.
        // Return current state for now.
        return new RecordingResult(session.Id, session.RecordingEnabled, session.RecordingUrl);
    }
}