using Doctor.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Doctor.Api.Infrastructure.Configurations;

public sealed class DoctorSpecialtyConfiguration : IEntityTypeConfiguration<DoctorSpecialty>
{
    public void Configure(EntityTypeBuilder<DoctorSpecialty> b)
    {
        b.ToTable("DoctorSpecialties");
        b.HasKey(x => x.Id);
        // Prevent duplicate assignments and support both doctor->specialties and specialty->doctors lookups.
        b.HasIndex(x => new { x.DoctorId, x.SpecialtyId }).IsUnique();
        b.HasIndex(x => x.SpecialtyId);
        b.HasOne(x => x.Specialty).WithMany().HasForeignKey(x => x.SpecialtyId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
