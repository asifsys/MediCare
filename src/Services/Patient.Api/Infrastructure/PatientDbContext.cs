using Microsoft.EntityFrameworkCore;
using Patient.Api.Domain;

namespace Patient.Api.Infrastructure
{
    /// <summary>
    /// EF Core context for the Patient database. Each microservice owns its own database, so sensitive
    /// patient data is isolated from other services.
    /// </summary>
    public class PatientDbContext : DbContext
    {
        public DbSet<PatientProfile> Patients
        {
            get
            {
                return Set<PatientProfile>();
            }
        }
        public DbSet<MedicalHistory> MedicalHistories
        {
            get
            {
                return Set<MedicalHistory>();
            }
        }
        public DbSet<Allergy> Allergies
        {
            get
            {
                return Set<Allergy>();
            }
        }

        public PatientDbContext(DbContextOptions<PatientDbContext> opts) : base(opts) { }

        protected override void OnModelCreating(ModelBuilder mb)
        {
            mb.ApplyConfigurationsFromAssembly(typeof(PatientDbContext).Assembly);
        // App-assigned Guid keys: see GuidKeyConvention for why this prevents HTTP 500s when adding child rows.
        GuidKeyConvention.Apply(mb);
            base.OnModelCreating(mb);
        }
    }
}