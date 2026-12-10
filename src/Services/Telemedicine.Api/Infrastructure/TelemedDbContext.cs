using MassTransit;
using Microsoft.EntityFrameworkCore;
using Telemedicine.Api.Domain;

namespace Telemedicine.Api.Infrastructure;

/// <summary>
/// EF Core context for the Telemedicine database (each service owns its own). It also hosts MassTransit's
/// outbox tables.
/// </summary>
public class TelemedDbContext : DbContext
{
    public DbSet<TelemedSession> Sessions
    {
        get
        {
            return Set<TelemedSession>();
        }
    }

    public TelemedDbContext(DbContextOptions<TelemedDbContext> opts) : base(opts) { }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.ApplyConfigurationsFromAssembly(typeof(TelemedDbContext).Assembly);

        // MassTransit outbox tables
        mb.AddInboxStateEntity();
        mb.AddOutboxMessageEntity();
        mb.AddOutboxStateEntity();

        base.OnModelCreating(mb);
    }
}