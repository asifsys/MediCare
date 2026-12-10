using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using MediCare.SharedKernel;

namespace Report.Api.Domain;

/// <summary>
/// Kind of report: Lab, Prescription, Radiology or Discharge. It drives filtering and how the UI presents the
/// file.
/// </summary>
public enum ReportType
{
    Lab = 0,
    Prescription = 1,
    Radiology = 2,
    Discharge = 3
}

/// <summary>
/// Aggregate root for one uploaded report. The file itself lives in file storage; this record holds the
/// metadata, who may see it (owner, author and active shares) and its prescriptions.
/// </summary>
public class ReportRecord : AggregateRoot
{
    public Guid PatientId { get; private set; }
    public Guid DoctorId { get; private set; }
    public Guid? AppointmentId { get; private set; }
    public ReportType Type { get; private set; }
    public string Title { get; private set; } = default!;
    public string? Summary { get; private set; }
    public string BlobUrl { get; private set; } = default!;
    public string FileName { get; private set; } = default!;
    public string MimeType { get; private set; } = default!;
    public long SizeBytes { get; private set; }
    public bool IsConfidential { get; private set; }
    public DateTime IssuedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private readonly List<Prescription> _prescriptions = [];
    public IReadOnlyList<Prescription> Prescriptions
    {
        get
        {
            return [.. _prescriptions];
        }
    }

    private readonly List<ReportShare> _shares = [];
    public IReadOnlyList<ReportShare> Shares
    {
        get
        {
            return [.. _shares];
        }
    }

    private ReportRecord() { }   // EF Core

    /// <summary>
    /// The only way to create a report. It requires a patient, a doctor, a title, a stored file and a non-
    /// empty size, and raises an 'uploaded' event.
    /// </summary>
    public static ReportRecord Create(
        Guid patientId,
        Guid doctorId,
        Guid? appointmentId,
        ReportType type,
        string title,
        string? summary,
        string blobUrl,
        string fileName,
        string mimeType,
        long sizeBytes,
        bool isConfidential,
        IClock clock)
    {
        // A report must belong to a patient, be written by a doctor and point to a real file.
        if (patientId == Guid.Empty)
            throw new DomainException("PatientId is required.");
        if (doctorId == Guid.Empty)
            throw new DomainException("DoctorId is required.");
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Title is required.");
        if (string.IsNullOrWhiteSpace(blobUrl))
            throw new DomainException("Blob URL is required.");
        if (sizeBytes <= 0)
            throw new DomainException("File must not be empty.");

        var report = new ReportRecord
        {
            PatientId = patientId,
            DoctorId = doctorId,
            AppointmentId = appointmentId,
            Type = type,
            Title = title.Trim(),
            Summary = summary?.Trim(),
            BlobUrl = blobUrl,
            FileName = fileName,
            MimeType = mimeType,
            SizeBytes = sizeBytes,
            IsConfidential = isConfidential,
            IssuedAt = clock.UtcNow,
            CreatedAt = clock.UtcNow,
            UpdatedAt = clock.UtcNow
        };

        // Raise an 'uploaded' event. NOTE: events are collected on the aggregate but nothing dispatches them
        // yet.
        report.AddDomainEvent(new ReportUploadedDomainEvent(
            report.Id, report.PatientId, report.DoctorId, report.Title));

        return report;
    }

    public void UpdateSummary(string? summary, IClock clock)
    {
        Summary = summary?.Trim();
        UpdatedAt = clock.UtcNow;
    }

    public Guid AddPrescription(
        string medicine, string dosage, string frequency,
        string duration, string? instructions)
    {
        var p = Prescription.Create(Id, medicine, dosage, frequency, duration, instructions);
        _prescriptions.Add(p);
        return p.Id;
    }

    /// <summary>
    /// Shares the report with a user. Sharing again with the same user returns the existing share instead of
    /// creating a duplicate.
    /// </summary>
    public Guid ShareWith(Guid userId, DateTime? expiresAtUtc, IClock clock)
    {
        // Sharing is idempotent: the same person is never added twice.
        var existing = _shares.FirstOrDefault(s => s.SharedWithUserId == userId);
        if (existing is not null) return existing.Id;

        var share = ReportShare.Create(Id, userId, expiresAtUtc);
        _shares.Add(share);
        UpdatedAt = clock.UtcNow;
        return share.Id;
    }

    /// <summary>
    /// Removes a user's access.
    /// </summary>
    public void RevokeShare(Guid userId, IClock clock)
    {
        var share = _shares.FirstOrDefault(s => s.SharedWithUserId == userId);
        if (share is null) return;
        _shares.Remove(share);
        UpdatedAt = clock.UtcNow;
    }

    /// <summary>
    /// True when the user has a share that has not expired.
    /// </summary>
    public bool IsSharedWith(Guid userId)
    {
        return _shares.Any(s => s.SharedWithUserId == userId && s.IsActive);
    }
}

/// <summary>
/// Fact: a report was uploaded, so others (for example notifications) could react. It is raised on the
/// aggregate but nothing dispatches it yet.
/// </summary>
public sealed record ReportUploadedDomainEvent(
    Guid ReportId, Guid PatientId, Guid DoctorId, string Title) : IDomainEvent;