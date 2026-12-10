using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Notification.Api.Domain;

namespace Notification.Api.Infrastructure.Configurations;

/// <summary>
/// Database mapping for notifications: sizes and indexes for 'my notifications' and 'unread' lookups.
/// </summary>
public sealed class NotificationConfiguration : IEntityTypeConfiguration<NotificationRecord>
{
    public void Configure(EntityTypeBuilder<NotificationRecord> b)
    {
        b.ToTable("Notifications");
        b.HasKey(x => x.Id);
        // Speeds up the inbox and the unread badge, the most common queries.
        b.HasIndex(x => new { x.UserId, x.IsRead });
        b.HasIndex(x => x.CreatedAt);

        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Body).HasMaxLength(2000).IsRequired();
        b.Property(x => x.Category).HasMaxLength(50).IsRequired();
        b.Property(x => x.DeepLink).HasMaxLength(500);
        b.Property(x => x.RowVersion).IsRowVersion();

        b.Ignore(x => x.DomainEvents);
    }
}