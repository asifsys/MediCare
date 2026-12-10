using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Doctor.Api.Domain;

namespace Doctor.Api.Infrastructure.Configurations;

/// <summary>
/// Database mapping for specialties, with a unique code.
/// </summary>
public sealed class SpecialtyConfiguration : IEntityTypeConfiguration<Specialty>
{
    public void Configure(EntityTypeBuilder<Specialty> b)
    {
        b.ToTable("Specialties");
        b.HasKey(x => x.Id);
        // Each specialty code must be unique.
        b.HasIndex(x => x.Code).IsUnique();
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Code).HasMaxLength(20).IsRequired();
    }
}