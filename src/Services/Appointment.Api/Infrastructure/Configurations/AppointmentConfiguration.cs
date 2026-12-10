using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Appointment.Api.Domain;

namespace Appointment.Api.Infrastructure.Configurations;

/// <summary>
/// Database mapping for appointments: column sizes, indexes for the common lookups and optimistic
/// concurrency. It keeps persistence details out of the domain class.
/// </summary>
public sealed class AppointmentConfiguration : IEntityTypeConfiguration<AppointmentRecord>
{
    public void Configure(EntityTypeBuilder<AppointmentRecord> b)
    {
        b.ToTable("Appointments");
        b.HasKey(x => x.Id);
        // The human-friendly reference number must be unique.
        b.HasIndex(x => x.AppointmentNo).IsUnique();
        // Speeds up 'my appointments' for a patient.
        b.HasIndex(x => new { x.PatientId, x.ScheduledAtUtc });
        b.Property(x => x.PatientFullName).HasMaxLength(200).IsRequired();
        // Speeds up the slot-availability check and a doctor's schedule.
        b.HasIndex(x => new { x.DoctorId, x.ScheduledAtUtc });
        b.HasIndex(x => x.Status);

        b.Property(x => x.AppointmentNo).HasMaxLength(30).IsRequired();
        b.Property(x => x.DoctorNameSnapshot).HasMaxLength(200).IsRequired();
        b.Property(x => x.Reason).HasMaxLength(500);
        b.Property(x => x.Notes).HasMaxLength(2000);
        // Money needs exact decimals, not floating point.
        b.Property(x => x.ConsultationFee).HasPrecision(18, 2);
        // Optimistic concurrency: a save fails if someone else changed the row first.
        b.Property(x => x.RowVersion).IsRowVersion();

        b.HasMany(x => x.StatusHistory).WithOne()
            .HasForeignKey(h => h.AppointmentId).OnDelete(DeleteBehavior.Cascade);

        // EF fills the private history list directly, so outside code cannot add history entries.
        b.Metadata.FindNavigation(nameof(AppointmentRecord.StatusHistory))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        // Domain events exist only in memory and are not stored in a table.
        b.Ignore(x => x.DomainEvents);
    }
}