using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Doctor.Api.Domain;

namespace Doctor.Api.Infrastructure.Configurations;

/// <summary>
/// Database mapping for doctors: sizes, unique user and licence indexes, exact money precision and
/// concurrency control.
/// </summary>
public sealed class DoctorConfiguration : IEntityTypeConfiguration<DoctorProfile>
{
    public void Configure(EntityTypeBuilder<DoctorProfile> b)
    {
        b.ToTable("Doctors");
        b.HasKey(x => x.Id);
        // One doctor profile per user account, enforced by the database as well as the handler.
        b.HasIndex(x => x.UserId).IsUnique();
        // A licence number can only be registered once, even under concurrent requests.
        b.HasIndex(x => x.LicenseNumber).IsUnique();
        // Supports common directory sort/filter paths; text contains searches still need full-text/search
        // strategy at larger scale because they use leading-wildcard LIKE predicates.
        b.HasIndex(x => new { x.IsVerified, x.Rating });
        b.HasIndex(x => x.ConsultationFee);

        b.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        b.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        b.Property(x => x.LicenseNumber).HasMaxLength(50).IsRequired();
        b.Property(x => x.Bio).HasMaxLength(2000);
        // Money needs exact decimals, not floating point.
        b.Property(x => x.ConsultationFee).HasPrecision(18, 2);
        // Optimistic concurrency: a save fails if someone else changed the row first.
        b.Property(x => x.RowVersion).IsRowVersion();

        b.HasMany(x => x.Specialties).WithOne().HasForeignKey(s => s.DoctorId)
            .OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Availability).WithOne().HasForeignKey(a => a.DoctorId)
            .OnDelete(DeleteBehavior.Cascade);

        // EF fills the private lists directly, so outside code cannot add items without going through the
        // aggregate's rules.
        b.Metadata.FindNavigation(nameof(DoctorProfile.Specialties))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
        b.Metadata.FindNavigation(nameof(DoctorProfile.Availability))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}
