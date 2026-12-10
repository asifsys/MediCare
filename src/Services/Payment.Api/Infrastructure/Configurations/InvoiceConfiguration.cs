using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Api.Domain;

namespace Payment.Api.Infrastructure.Configurations;

/// <summary>
/// Database mapping for invoices: unique invoice number, exact money precision, concurrency control and the
/// link to payments.
/// </summary>
public sealed class InvoiceConfiguration : IEntityTypeConfiguration<InvoiceRecord>
{
    public void Configure(EntityTypeBuilder<InvoiceRecord> b)
    {
        b.ToTable("Invoices");
        b.HasKey(x => x.Id);
        // The human-friendly invoice number must be unique.
        b.HasIndex(x => x.InvoiceNo).IsUnique();
        b.HasIndex(x => x.AppointmentId);
        b.HasIndex(x => x.PatientId);

        b.Property(x => x.InvoiceNo).HasMaxLength(30).IsRequired();
        b.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        // Money needs exact decimals, not floating point.
        b.Property(x => x.Amount).HasPrecision(18, 2);
        b.Property(x => x.Tax).HasPrecision(18, 2);
        b.Property(x => x.Total).HasPrecision(18, 2);
        // Optimistic concurrency: a save fails if someone else changed the row first, which matters when a
        // webhook and an admin act on the same invoice.
        b.Property(x => x.RowVersion).IsRowVersion();

        b.HasMany(x => x.Payments).WithOne().HasForeignKey(p => p.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        b.Metadata.FindNavigation(nameof(InvoiceRecord.Payments))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
        b.Ignore(x => x.DomainEvents);
    }
}