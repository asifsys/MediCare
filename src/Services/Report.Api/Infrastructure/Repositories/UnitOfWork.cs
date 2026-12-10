using Microsoft.EntityFrameworkCore;

namespace Report.Api.Infrastructure.Repositories;

/// <summary>
/// EF Core implementation of the commit boundary around the Report database. NOTE: it only saves; domain
/// events raised by aggregates are not dispatched here yet.
/// </summary>
public sealed class UnitOfWork : IUnitOfWork
{
    private readonly ReportDbContext _db;
    public UnitOfWork(ReportDbContext db)
    {
        _db = db;
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        return _db.SaveChangesAsync(ct);
    }

    public async Task<IDisposable> BeginTransactionAsync(CancellationToken ct = default)
    {
        return await _db.Database.BeginTransactionAsync(ct);
    }
}