using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Appointment.Api.Domain;

namespace Appointment.Api.Infrastructure.Configurations;

/// <summary>
/// Database mapping for the hand-written outbox table.
/// </summary>
public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> b)
    {
        // Named AppOutboxMessages so it does not clash with MassTransit's own OutboxMessage table in the same
        // database.
        b.ToTable("AppOutboxMessages");
        b.HasKey(x => x.Id);
        b.Property(x => x.EventType).HasMaxLength(200).IsRequired();
        b.Property(x => x.Payload).IsRequired();
        b.HasIndex(x => x.ProcessedOn);
    }
}