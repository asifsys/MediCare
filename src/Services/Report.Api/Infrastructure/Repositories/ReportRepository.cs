using Microsoft.EntityFrameworkCore;
using Report.Api.Domain;

namespace Report.Api.Infrastructure.Repositories;

/// <summary>
/// Write side: loads and stores report aggregates together with their prescriptions and shares.
/// </summary>
public sealed class ReportRepository : IReportRepository
{
    private readonly ReportDbContext _db;
    public ReportRepository(ReportDbContext db)
    {
        _db = db;
    }

    public Task<ReportRecord?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return _db.Reports
            .Include(r => r.Prescriptions)
            .Include(r => r.Shares)
            .FirstOrDefaultAsync(r => r.Id == id, ct);
    }

    public async Task AddAsync(ReportRecord report, CancellationToken ct = default)
    {
        await _db.Reports.AddAsync(report, ct);
    }

    public void Update(ReportRecord report)
    {
        // Already tracked when loaded through this context; re-attaching would mark newly added shares as Modified.
        if (_db.Entry(report).State == Microsoft.EntityFrameworkCore.EntityState.Detached) _db.Reports.Update(report);
    }

    public void Remove(ReportRecord report)
    {
        _db.Reports.Remove(report);
    }
}