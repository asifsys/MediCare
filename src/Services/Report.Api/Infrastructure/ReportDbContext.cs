using MassTransit;                    // ← needed for AddInbox/Outbox extensions
using Microsoft.EntityFrameworkCore;
using Report.Api.Domain;

namespace Report.Api.Infrastructure;

/// <summary>
/// EF Core context for the Report database (each service owns its own). It also hosts MassTransit's outbox
/// tables.
/// </summary>
public class ReportDbContext : DbContext
{
    public DbSet<ReportRecord> Reports
    {
        get
        {
            return Set<ReportRecord>();
        }
    }
    public DbSet<Prescription> Prescriptions
    {
        get
        {
            return Set<Prescription>();
        }
    }
    public DbSet<ReportShare> Shares
    {
        get
        {
            return Set<ReportShare>();
        }
    }

    public ReportDbContext(DbContextOptions<ReportDbContext> opts) : base(opts) { }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.ApplyConfigurationsFromAssembly(typeof(ReportDbContext).Assembly);
        // App-assigned Guid keys: see GuidKeyConvention for why this prevents HTTP 500s when adding child rows.
        GuidKeyConvention.Apply(mb);

        // MassTransit outbox tables
        mb.AddInboxStateEntity();
        mb.AddOutboxMessageEntity();
        mb.AddOutboxStateEntity();

        base.OnModelCreating(mb);
    }
}