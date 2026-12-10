using Microsoft.EntityFrameworkCore;
using Doctor.Api.Domain;

namespace Doctor.Api.Infrastructure;

/// <summary>
/// Inserts a starter list of specialties on first start so the directory filter works on an empty database.
/// It does nothing when specialties already exist.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(DoctorDbContext db)
    {
        // Seed only an empty table so restarts never create duplicates.
        if (await db.Specialties.AnyAsync()) return;

        db.Specialties.AddRange(
            Specialty.Create("Cardiology", "CARD"),
            Specialty.Create("Dermatology", "DERM"),
            Specialty.Create("General Medicine", "GEN"),
            Specialty.Create("Neurology", "NEUR"),
            Specialty.Create("Orthopedics", "ORTH"),
            Specialty.Create("Pediatrics", "PED"),
            Specialty.Create("Psychiatry", "PSY"),
            Specialty.Create("Radiology", "RAD"));

        await db.SaveChangesAsync();
    }
}