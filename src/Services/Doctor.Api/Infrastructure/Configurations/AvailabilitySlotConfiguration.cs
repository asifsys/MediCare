using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Doctor.Api.Domain;

namespace Doctor.Api.Infrastructure.Configurations;

/// <summary>
/// Database mapping for availability windows, including a lookup index by doctor and weekday.
/// </summary>
public sealed class AvailabilitySlotConfiguration : IEntityTypeConfiguration<AvailabilitySlot>
{
    public void Configure(EntityTypeBuilder<AvailabilitySlot> b)
    {
        b.ToTable("AvailabilitySlots");
        b.HasKey(x => x.Id);
        // Speeds up loading one doctor's windows for a weekday.
        b.HasIndex(x => new { x.DoctorId, x.DayOfWeek, x.IsActive });
        b.Property(x => x.RowVersion).IsRowVersion();
    }
}
