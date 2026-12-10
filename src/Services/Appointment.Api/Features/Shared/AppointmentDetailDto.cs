using Appointment.Api.Domain;

namespace Appointment.Api.Features.Shared;

/// <summary>
/// One page of results plus the total count, so the UI can build pagination without a second request.
/// </summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int Size);

/// <summary>
/// Slim row used in lists and search grids. It leaves out heavy fields like notes and history.
/// </summary>
public sealed class AppointmentListItemDto
{
    public Guid Id { get; init; }
    public string AppointmentNo { get; init; } = default!;
    public Guid PatientId { get; init; }
    public string PatientFullName { get; set; } = default!;
    public Guid DoctorId { get; init; }
    public string DoctorNameSnapshot { get; init; } = default!;
    public DateTime ScheduledAtUtc { get; init; }
    public int DurationMinutes { get; init; }
    public AppointmentType Type { get; init; }
    public AppointmentStatus Status { get; init; }
    public decimal ConsultationFee { get; init; }
    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// Full appointment view including notes and the status history. DTOs separate what the API returns from the
/// domain model, so internal changes do not break clients.
/// </summary>
public sealed class AppointmentDetailDto
{
    public Guid Id { get; init; }
    public string AppointmentNo { get; init; } = default!;
    public Guid PatientId { get; init; }
    public string PatientFullName { get; init; } = default!;
    public Guid DoctorId { get; init; }
    public string DoctorNameSnapshot { get; init; } = default!;
    public DateTime ScheduledAtUtc { get; init; }
    public int DurationMinutes { get; init; }
    public AppointmentType Type { get; init; }
    public AppointmentStatus Status { get; init; }
    public string? Reason { get; init; }
    public string? Notes { get; init; }
    public decimal ConsultationFee { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }

    public List<StatusHistoryDto> StatusHistory { get; set; } = [];
}

/// <summary>
/// One entry of the audit trail as shown to clients.
/// </summary>
public sealed record StatusHistoryDto(
    AppointmentStatus? FromStatus, AppointmentStatus ToStatus,
    Guid ChangedBy, string? Note, DateTime ChangedAt);

/// <summary>
/// Doctor details as returned by Doctor.Api.
/// </summary>
public sealed record DoctorInfoDto(
    Guid Id, Guid UserId, string FirstName, string LastName,
    string LicenseNumber, decimal ConsultationFee, bool IsVerified);
