using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Appointment.Api.Domain;

namespace Appointment.Api.Infrastructure.Configurations;

/// <summary>
/// Database mapping for the status history table.
/// </summary>
public sealed class AppointmentStatusHistoryConfiguration : IEntityTypeConfiguration<AppointmentStatusHistory>
{
    public void Configure(EntityTypeBuilder<AppointmentStatusHistory> b)
    {
        b.ToTable("AppointmentStatusHistory");
        b.HasKey(x => x.Id);
        b.Property(x => x.Note).HasMaxLength(500);
        b.HasIndex(x => x.AppointmentId);
    }
}