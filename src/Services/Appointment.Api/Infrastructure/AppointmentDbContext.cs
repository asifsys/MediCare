
using Appointment.Api.Domain;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Appointment.Api.Infrastructure;

public class AppointmentDbContext : DbContext
{
    public DbSet<AppointmentRecord> Appointments => Set<AppointmentRecord>();

    public DbSet<AppointmentStatusHistory> AppointmentStatusHistory => Set<AppointmentStatusHistory>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public AppointmentDbContext(DbContextOptions<AppointmentDbContext> options): base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppointmentDbContext).Assembly);

        GuidKeyConvention.Apply(modelBuilder);

        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
    }
}
