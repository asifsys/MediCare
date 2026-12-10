using MediatR;

namespace Telemedicine.Api.Features.StartSession;

/// <summary>
/// Request to join the video consultation of an appointment.
/// </summary>
public sealed record StartSessionCommand(
    Guid AppointmentId,
    Guid UserId,
    string Role) : IRequest<StartSessionResult>;

/// <summary>
/// Everything the browser needs to join the call: the room name, a short-lived access token and the identity
/// to join with.
/// </summary>
public sealed record StartSessionResult(
    Guid SessionId,
    string RoomName,
    string Token,
    DateTime TokenExpiresAt,
    string Provider,
    string Identity);