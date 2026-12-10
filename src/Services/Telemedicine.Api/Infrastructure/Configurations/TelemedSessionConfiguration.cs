using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Telemedicine.Api.Domain;

namespace Telemedicine.Api.Infrastructure.Configurations;

/// <summary>
/// Database mapping for sessions. Unique indexes on the appointment and the room name guarantee one session
/// and one room per appointment.
/// </summary>
public sealed class TelemedSessionConfiguration : IEntityTypeConfiguration<TelemedSession>
{
    public void Configure(EntityTypeBuilder<TelemedSession> b)
    {
        b.ToTable("TelemedSessions");
        b.HasKey(x => x.Id);
        // At most one session per appointment.
        b.HasIndex(x => x.AppointmentId).IsUnique();
        // Room names must be unique so two consultations can never share a room.
        b.HasIndex(x => x.RoomName).IsUnique();
        b.HasIndex(x => x.PatientId);
        b.HasIndex(x => x.DoctorId);
        b.HasIndex(x => x.Status);

        b.Property(x => x.RoomName).HasMaxLength(100).IsRequired();
        b.Property(x => x.Provider).HasMaxLength(50).IsRequired();
        b.Property(x => x.RecordingUrl).HasMaxLength(1000);
        b.Property(x => x.RowVersion).IsRowVersion();

        b.Ignore(x => x.DomainEvents);
    }
}