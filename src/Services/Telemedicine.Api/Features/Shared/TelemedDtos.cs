using Telemedicine.Api.Domain;

namespace Telemedicine.Api.Features.Shared;

/// <summary>
/// One page of results plus the total count, so the UI can build pagination without a second request.
/// </summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int Size);

/// <summary>
/// Full session view returned to clients.
/// </summary>
public sealed class SessionDto
{
    public Guid Id { get; init; }
    public Guid AppointmentId { get; init; }
    public string RoomName { get; init; } = default!;
    public Guid PatientId { get; init; }
    public Guid DoctorId { get; init; }
    public SessionStatus Status { get; init; }
    public string Provider { get; init; } = default!;
    public string? RecordingUrl { get; init; }
    public bool RecordingEnabled { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? StartedAt { get; init; }
    public DateTime? EndedAt { get; init; }
}

/// <summary>
/// Slim session row for lists.
/// </summary>
public sealed class SessionListItemDto
{
    public Guid Id { get; init; }
    public Guid AppointmentId { get; init; }
    public string RoomName { get; init; } = default!;
    public Guid PatientId { get; init; }
    public Guid DoctorId { get; init; }
    public SessionStatus Status { get; init; }
    public string Provider { get; init; } = default!;
    public DateTime CreatedAt { get; init; }
    public DateTime? StartedAt { get; init; }
    public DateTime? EndedAt { get; init; }
}