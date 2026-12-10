
using Examination.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Examination.Api.Infrastructure
{
    public class ExaminationDbContext : DbContext
    {
        public ExaminationDbContext(
            DbContextOptions<ExaminationDbContext> options)
            : base(options)
        {
        }

        // Main examination table
        public DbSet<ExaminationRecord> Examinations
            => Set<ExaminationRecord>();

        // Examination audit/history table
        public DbSet<ExaminationStatusLog> ExaminationStatusLogs
            => Set<ExaminationStatusLog>();

        protected override void OnModelCreating(ModelBuilder mb)
        {
            base.OnModelCreating(mb);

            // ============================================
            // ExaminationRecord
            // ============================================

            mb.Entity<ExaminationRecord>(e =>
            {
                e.ToTable("Examinations");

                e.HasKey(x => x.Id);

                // Application generates Guid.NewGuid()
                e.Property(x => x.Id)
                    .ValueGeneratedNever();

                // Optimistic concurrency
                e.Property(x => x.RowVersion)
                    .IsRowVersion();

                // Unique appointment examination
                e.HasIndex(x => x.AppointmentId)
                    .IsUnique();

                // Doctor monthly reports
                e.HasIndex(x => new
                {
                    x.DoctorId,
                    x.StartedAtUtc
                });

                e.HasIndex(x => x.Status);

                e.HasIndex(x => x.PatientId);

                // Unique report number when assigned
                e.HasIndex(x => x.ReportNumber)
                    .IsUnique()
                    .HasFilter("[ReportNumber] IS NOT NULL");

                // Patient and doctor
                e.Property(x => x.PatientName)
                    .HasMaxLength(200)
                    .IsRequired();

                e.Property(x => x.DoctorName)
                    .HasMaxLength(200)
                    .IsRequired();

                // Enums stored as strings
                e.Property(x => x.Mode)
                    .HasConversion<string>()
                    .HasMaxLength(20);

                e.Property(x => x.Status)
                    .HasConversion<string>()
                    .HasMaxLength(30);

                e.Property(x => x.ReportNumber)
                    .HasMaxLength(30);

                // Clinical information
                e.Property(x => x.ChiefComplaint)
                    .HasMaxLength(1000);

                e.Property(x => x.HistoryOfPresentIllness)
                    .HasMaxLength(4000);

                e.Property(x => x.PhysicalFindings)
                    .HasMaxLength(4000);

                e.Property(x => x.Diagnosis)
                    .HasMaxLength(2000);

                e.Property(x => x.TreatmentPlan)
                    .HasMaxLength(4000);

                e.Property(x => x.FinalSuggestion)
                    .HasMaxLength(4000);

                e.Property(x => x.FollowUpNotes)
                    .HasMaxLength(2000);

                // Vitals precision
                e.Property(x => x.TemperatureCelsius)
                    .HasPrecision(4, 1);

                e.Property(x => x.WeightKg)
                    .HasPrecision(6, 2);

                e.Property(x => x.HeightCm)
                    .HasPrecision(5, 1);

                // QA information
                e.Property(x => x.QaReviewerName)
                    .HasMaxLength(200);

                e.Property(x => x.QaComments)
                    .HasMaxLength(2000);

                // Payment information
                e.Property(x => x.AmountDue)
                    .HasPrecision(18, 2);

                e.Property(x => x.AmountPaid)
                    .HasPrecision(18, 2);

                e.Property(x => x.PaymentMethod)
                    .HasMaxLength(20);

                e.Property(x => x.PaymentReference)
                    .HasMaxLength(100);

                e.Property(x => x.PaymentRecordedBy)
                    .HasMaxLength(200);

                // One examination has multiple audit records
                e.HasMany(x => x.History)
                    .WithOne()
                    .HasForeignKey(x => x.ExaminationId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // ============================================
            // ExaminationStatusLog
            // ============================================

            mb.Entity<ExaminationStatusLog>(e =>
            {
                e.ToTable("ExaminationStatusLogs");

                e.HasKey(x => x.Id);

                // Application generates Guid.NewGuid()
                e.Property(x => x.Id)
                    .ValueGeneratedNever();

                e.Property(x => x.FromStatus)
                    .HasConversion<string>()
                    .HasMaxLength(30);

                e.Property(x => x.ToStatus)
                    .HasConversion<string>()
                    .HasMaxLength(30)
                    .IsRequired();

                e.Property(x => x.ActorName)
                    .HasMaxLength(200)
                    .IsRequired();

                e.Property(x => x.ActorRole)
                    .HasMaxLength(20)
                    .IsRequired();

                e.Property(x => x.Note)
                    .HasMaxLength(2200);

                e.HasIndex(x => x.ExaminationId);
            });
        }
    }
}
