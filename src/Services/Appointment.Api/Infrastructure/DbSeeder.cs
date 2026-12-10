using Microsoft.EntityFrameworkCore;

namespace Appointment.Api.Infrastructure;

/// <summary>
/// Placeholder seeder: appointments are created through the API, so there is nothing to seed. It is not
/// called from Program.cs.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppointmentDbContext db)
    {
        // no seed data — appointments are created via the API
        await db.Database.MigrateAsync();
    }
}