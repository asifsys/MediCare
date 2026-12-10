using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Patient.Api.Domain;

namespace Patient.Api.Infrastructure.Configurations;

/// <summary>
/// Database mapping for patients: column sizes, a unique index on the user account, concurrency control and
/// cascading children.
/// </summary>
public sealed class PatientConfiguration : IEntityTypeConfiguration< PatientProfile>
{
    public void Configure(EntityTypeBuilder<PatientProfile> b)
    {
        b.ToTable("Patients");
        b.HasKey(x => x.Id);
        // One patient profile per user account, enforced by the database as well as the handler.
        b.HasIndex(x => x.UserId).IsUnique();
        // Supports the default newest-first staff directory ordering.
        b.HasIndex(x => x.CreatedAt);

        b.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        b.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        b.Property(x => x.Gender).HasMaxLength(20).IsRequired();
        b.Property(x => x.BloodGroup).HasMaxLength(5);
        b.Property(x => x.Phone).HasMaxLength(30);
        b.Property(x => x.Address).HasMaxLength(500);
        b.Property(x => x.EmergencyContactName).HasMaxLength(200);
        b.Property(x => x.EmergencyContactPhone).HasMaxLength(30);
        b.Property(x => x.InsuranceProvider).HasMaxLength(200);
        b.Property(x => x.InsuranceNumber).HasMaxLength(100);
        // Optimistic concurrency: a save fails if someone else changed the row first.
        b.Property(x => x.RowVersion).IsRowVersion();

        b.HasMany(x => x.MedicalHistory).WithOne().HasForeignKey(m => m.PatientId)
            .OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Allergies).WithOne().HasForeignKey(a => a.PatientId)
            .OnDelete(DeleteBehavior.Cascade);

        // EF fills the private lists directly, so outside code cannot add items without going through the
        // aggregate.
        b.Metadata.FindNavigation(nameof(PatientProfile.MedicalHistory))!.SetPropertyAccessMode(PropertyAccessMode.Field);
        b.Metadata.FindNavigation(nameof(PatientProfile.Allergies))!.SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}
