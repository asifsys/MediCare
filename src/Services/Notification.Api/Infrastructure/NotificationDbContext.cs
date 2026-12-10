using MassTransit;                        // ← needed for AddInbox/Outbox extensions
using Microsoft.EntityFrameworkCore;
using Notification.Api.Domain;

namespace Notification.Api.Infrastructure;

/// <summary>
/// EF Core context for the Notification database (each service owns its own). It also hosts MassTransit's
/// outbox tables.
/// </summary>
public class NotificationDbContext : DbContext
{
    public DbSet<NotificationRecord> Notifications
    {
        get
        {
            return Set<NotificationRecord>();
        }
    }
    public DbSet<DeliveryLog> DeliveryLogs
    {
        get
        {
            return Set<DeliveryLog>();
        }
    }

    public NotificationDbContext(DbContextOptions<NotificationDbContext> opts) : base(opts) { }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.ApplyConfigurationsFromAssembly(typeof(NotificationDbContext).Assembly);

        // MassTransit outbox tables
        mb.AddInboxStateEntity();
        mb.AddOutboxMessageEntity();
        mb.AddOutboxStateEntity();

        base.OnModelCreating(mb);
    }
}