using MediCare.SharedKernel;

namespace Report.Api.Domain;

/// <summary>
/// Permission for one user to open a report, with an optional expiry. Sharing is explicit and can run out, so
/// access to private records is never open-ended.
/// </summary>
public class ReportShare : Entity
{
    public Guid ReportId { get; private set; }
    public Guid SharedWithUserId { get; private set; }
    public DateTime? ExpiresAt { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    /// <summary>
    /// A share works until its expiry time; with no expiry it stays active.
    /// </summary>
    public bool IsActive
    {
        get
        {
            return ExpiresAt is null || ExpiresAt > DateTime.UtcNow;
        }
    }

    private ReportShare() { }

    internal static ReportShare Create(Guid reportId, Guid userId, DateTime? expiresAt)
    {
        return new()
        {
            ReportId = reportId,
            SharedWithUserId = userId,
            ExpiresAt = expiresAt
        };
    }
}