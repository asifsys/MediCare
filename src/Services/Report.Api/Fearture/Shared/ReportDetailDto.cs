using Report.Api.Domain;

namespace Report.Api.Features.Shared;

/// <summary>
/// One page of results plus the total count, so the UI can build pagination without a second request.
/// </summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int Size);

/// <summary>
/// Slim report row for lists. It leaves out the storage location and prescriptions.
/// </summary>
public sealed class ReportListItemDto
{
    public Guid Id { get; init; }
    public Guid PatientId { get; init; }
    public Guid DoctorId { get; init; }
    public Guid? AppointmentId { get; init; }
    public ReportType Type { get; init; }
    public string Title { get; init; } = default!;
    public string? Summary { get; init; }
    public string FileName { get; init; } = default!;
    public string MimeType { get; init; } = default!;
    public long SizeBytes { get; init; }
    public bool IsConfidential { get; init; }
    public DateTime IssuedAt { get; init; }
    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// Full report view with prescriptions and shares. DTOs separate what the API returns from the domain model,
/// so internal changes do not break clients.
/// </summary>
public sealed class ReportDetailDto
{
    public Guid Id { get; init; }
    public Guid PatientId { get; init; }
    public Guid DoctorId { get; init; }
    public Guid? AppointmentId { get; init; }
    public ReportType Type { get; init; }
    public string Title { get; init; } = default!;
    public string? Summary { get; init; }
    public string BlobUrl { get; init; } = default!;
    public string FileName { get; init; } = default!;
    public string MimeType { get; init; } = default!;
    public long SizeBytes { get; init; }
    public bool IsConfidential { get; init; }
    public DateTime IssuedAt { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }

    public List<PrescriptionDto> Prescriptions { get; set; } = [];
    public List<ReportShareDto> Shares { get; set; } = [];
}

/// <summary>
/// A prescription line as shown to clients.
/// </summary>
public sealed record PrescriptionDto(
    Guid Id, string Medicine, string Dosage,
    string Frequency, string Duration, string? Instructions);

/// <summary>
/// A share (who and until when) as shown to clients.
/// </summary>
public sealed record ReportShareDto(
    Guid Id, Guid SharedWithUserId, DateTime? ExpiresAt, DateTime CreatedAt);