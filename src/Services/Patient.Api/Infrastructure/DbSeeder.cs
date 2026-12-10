using Microsoft.EntityFrameworkCore;
using MediCare.Common.Time;
using Patient.Api.Domain;

namespace Patient.Api.Infrastructure;

/// <summary>
/// Placeholder seeder. Patients are created through the API, so there is nothing to seed; it can hold
/// development-only demo data later.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(PatientDbContext db, IClock clock)
    {
        // Intentionally empty for now — patients are created via the API.
        // Add dev-only demo data here if useful.
        await Task.CompletedTask;
    }
}