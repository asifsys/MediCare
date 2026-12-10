using Report.Api.Domain;

namespace Report.Api.Infrastructure.Repositories;

/// <summary>
/// Contract for loading, saving and removing report aggregates.
/// </summary>
public interface IReportRepository
{
    Task<ReportRecord?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(ReportRecord report, CancellationToken ct = default);
    void Update(ReportRecord report);
    void Remove(ReportRecord report);
}