using MediatR;

namespace Telemedicine.Api.Features.StartRecording;

/// <summary>
/// Request from the doctor to start recording a session.
/// </summary>
public sealed record StartRecordingCommand(Guid SessionId, Guid UserId) : IRequest<RecordingResult>;

/// <summary>
/// Current recording state of a session.
/// </summary>
public sealed record RecordingResult(Guid SessionId, bool RecordingEnabled, string? Url);