using Report.Api.Features.Shared;

namespace Report.Api.Infrastructure.Repositories;

/// <summary>
/// Contract for read-only report queries, kept apart from the write repository.
/// </summary>
public interface IReportReadRepository
{
    Task<PagedResult<ReportListItemDto>> SearchAsync(
        Guid? patientId,
        Guid? doctorId,
        string? type,
        DateTime? fromUtc,
        DateTime? toUtc,
        string? query,
        Dictionary<string, string>? filters,
        string? sortBy,
        string sortDir,
        int page,
        int size,
        CancellationToken ct = default);

    Task<ReportDetailDto?> GetDetailAsync(Guid id, CancellationToken ct = default);
}