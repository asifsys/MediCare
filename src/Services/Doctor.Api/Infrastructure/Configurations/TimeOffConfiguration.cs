using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Doctor.Api.Domain;

namespace Doctor.Api.Infrastructure.Configurations;

/// <summary>
/// Database mapping for doctor time off.
/// </summary>
public sealed class TimeOffConfiguration : IEntityTypeConfiguration<TimeOff>
{
    public void Configure(EntityTypeBuilder<TimeOff> b)
    {
        b.ToTable("TimeOffs");
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.DoctorId, x.StartUtc });
        b.Property(x => x.Reason).HasMaxLength(500);
    }
}