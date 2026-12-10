using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Report.Api.Domain;

namespace Report.Api.Infrastructure.Configurations;

/// <summary>
/// Database mapping for prescriptions: required fields, sizes and a lookup index by report.
/// </summary>
public sealed class PrescriptionConfiguration : IEntityTypeConfiguration<Prescription>
{
    public void Configure(EntityTypeBuilder<Prescription> b)
    {
        b.ToTable("Prescriptions");
        b.HasKey(x => x.Id);
        b.HasIndex(x => x.ReportId);
        b.Property(x => x.Medicine).HasMaxLength(200).IsRequired();
        b.Property(x => x.Dosage).HasMaxLength(100).IsRequired();
        b.Property(x => x.Frequency).HasMaxLength(100).IsRequired();
        b.Property(x => x.Duration).HasMaxLength(100).IsRequired();
        b.Property(x => x.Instructions).HasMaxLength(1000);
        b.Property(x => x.RowVersion).IsRowVersion();
    }
}