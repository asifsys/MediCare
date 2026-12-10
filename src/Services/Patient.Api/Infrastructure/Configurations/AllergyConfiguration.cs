using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Patient.Api.Domain;

namespace Patient.Api.Infrastructure.Configurations;

/// <summary>
/// Database mapping for allergies: sizes, concurrency control and a lookup index by patient.
/// </summary>
public sealed class AllergyConfiguration : IEntityTypeConfiguration<Allergy>
{
    public void Configure(EntityTypeBuilder<Allergy> b)
    {
        b.ToTable("Allergies");
        b.HasKey(x => x.Id);
        b.Property(x => x.Allergen).HasMaxLength(200).IsRequired();
        b.Property(x => x.Severity).HasMaxLength(20).IsRequired();
        b.Property(x => x.Reaction).HasMaxLength(500);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.HasIndex(x => x.PatientId);
    }
}