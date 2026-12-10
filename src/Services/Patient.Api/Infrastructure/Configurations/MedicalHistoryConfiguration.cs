using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Patient.Api.Domain;

namespace Patient.Api.Infrastructure.Configurations;

/// <summary>
/// Database mapping for medical history entries: sizes, concurrency control and a lookup index by patient.
/// </summary>
public sealed class MedicalHistoryConfiguration : IEntityTypeConfiguration<MedicalHistory>
{
    public void Configure(EntityTypeBuilder<MedicalHistory> b)
    {
        b.ToTable("MedicalHistories");
        b.HasKey(x => x.Id);
        b.Property(x => x.Condition).HasMaxLength(200).IsRequired();
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.HasIndex(x => x.PatientId);
    }
}