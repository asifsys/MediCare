using Microsoft.EntityFrameworkCore;
using Doctor.Api.Domain;

namespace Doctor.Api.Infrastructure;

/// <summary>
/// EF Core context for the Doctor database. Each microservice owns its own database, so doctor data can be
/// changed and scaled independently.
/// </summary>
public class DoctorDbContext : DbContext
{
    public DbSet<DoctorProfile> Doctors
    {
        get
        {
            return Set<DoctorProfile>();
        }
    }
    public DbSet<Specialty> Specialties
    {
        get
        {
            return Set<Specialty>();
        }
    }
    public DbSet<DoctorSpecialty> DoctorSpecialties
    {
        get
        {
            return Set<DoctorSpecialty>();
        }
    }
    public DbSet<AvailabilitySlot> AvailabilitySlots
    {
        get
        {
            return Set<AvailabilitySlot>();
        }
    }
    public DbSet<TimeOff> TimeOffs
    {
        get
        {
            return Set<TimeOff>();
        }
    }

    public DoctorDbContext(DbContextOptions<DoctorDbContext> opts) : base(opts) { }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.ApplyConfigurationsFromAssembly(typeof(DoctorDbContext).Assembly);
        // App-assigned Guid keys: see GuidKeyConvention for why this prevents HTTP 500s when adding child rows.
        GuidKeyConvention.Apply(mb);
        base.OnModelCreating(mb);
    }
}