using MediatR;

namespace Telemedicine.Api.Features.EndSession;

/// <summary>
/// Request from a participant to end a session.
/// </summary>
public sealed record EndSessionCommand(Guid SessionId, Guid UserId) : IRequest;

/// <summary>
/// Internal request to close the session of an appointment, sent when that appointment is cancelled.
/// </summary>
public sealed record EndSessionByAppointmentCommand(Guid AppointmentId) : IRequest;