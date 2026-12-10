using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Api.Domain;

namespace Payment.Api.Infrastructure.Configurations;

/// <summary>
/// Database mapping for payments. Unique indexes on the gateway reference and idempotency key make duplicates
/// impossible at database level.
/// </summary>
public sealed class PaymentConfiguration : IEntityTypeConfiguration<PaymentRecord>
{
    public void Configure(EntityTypeBuilder<PaymentRecord> b)
    {
        b.ToTable("Payments");
        b.HasKey(x => x.Id);
        // A Stripe reference belongs to exactly one payment.
        b.HasIndex(x => x.GatewayRef).IsUnique();
        // The database itself rejects a second payment with the same idempotency key, even under concurrent
        // requests.
        b.HasIndex(x => x.IdempotencyKey).IsUnique();

        b.Property(x => x.Gateway).HasMaxLength(30).IsRequired();
        b.Property(x => x.GatewayRef).HasMaxLength(200).IsRequired();
        b.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        b.Property(x => x.Amount).HasPrecision(18, 2);
        b.Property(x => x.IdempotencyKey).HasMaxLength(100).IsRequired();
        b.Property(x => x.FailureReason).HasMaxLength(500);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Ignore(x => x.DomainEvents);
    }
}