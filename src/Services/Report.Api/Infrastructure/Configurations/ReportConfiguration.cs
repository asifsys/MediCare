using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Report.Api.Domain;

namespace Report.Api.Infrastructure.Configurations;

/// <summary>
/// Database mapping for reports: sizes, indexes for the common filters, concurrency control and cascading
/// children.
/// </summary>
public sealed class ReportConfiguration : IEntityTypeConfiguration<ReportRecord>
{
    public void Configure(EntityTypeBuilder<ReportRecord> b)
    {
        b.ToTable("Reports");
        b.HasKey(x => x.Id);
        // Speeds up 'my reports' for a patient.
        b.HasIndex(x => x.PatientId);
        // Speeds up the list of reports a doctor has written.
        b.HasIndex(x => x.DoctorId);
        b.HasIndex(x => x.IssuedAt);
        b.HasIndex(x => x.Type);

        b.Property(x => x.Title).HasMaxLength(300).IsRequired();
        b.Property(x => x.Summary).HasMaxLength(2000);
        b.Property(x => x.BlobUrl).HasMaxLength(1000).IsRequired();
        b.Property(x => x.FileName).HasMaxLength(300).IsRequired();
        b.Property(x => x.MimeType).HasMaxLength(100).IsRequired();
        // Optimistic concurrency: a save fails if someone else changed the row first.
        b.Property(x => x.RowVersion).IsRowVersion();

        b.HasMany(x => x.Prescriptions).WithOne().HasForeignKey(p => p.ReportId)
            .OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Shares).WithOne().HasForeignKey(s => s.ReportId)
            .OnDelete(DeleteBehavior.Cascade);

        // EF fills the private lists directly, so outside code cannot add items without going through the
        // aggregate.
        b.Metadata.FindNavigation(nameof(ReportRecord.Prescriptions))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
        b.Metadata.FindNavigation(nameof(ReportRecord.Shares))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        b.Ignore(x => x.DomainEvents);
    }
}