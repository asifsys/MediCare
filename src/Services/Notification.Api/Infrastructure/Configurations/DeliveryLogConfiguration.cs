using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Notification.Api.Domain;

namespace Notification.Api.Infrastructure.Configurations;

/// <summary>
/// Database mapping for delivery logs, with a lookup index by notification.
/// </summary>
public sealed class DeliveryLogConfiguration : IEntityTypeConfiguration<DeliveryLog>
{
    public void Configure(EntityTypeBuilder<DeliveryLog> b)
    {
        b.ToTable("DeliveryLogs");
        b.HasKey(x => x.Id);
        b.HasIndex(x => x.NotificationId);
        b.Property(x => x.Channel).HasMaxLength(20).IsRequired();
        b.Property(x => x.Status).HasMaxLength(20).IsRequired();
        b.Property(x => x.Error).HasMaxLength(500);
        b.Property(x => x.RowVersion).IsRowVersion();
    }
}