using Identity.Api.Domain;
using Microsoft.EntityFrameworkCore;
using MediCare.Common.Time;

namespace Identity.Api.Infrastructure;

public static class DbSeeder
{
    public static async Task SeedAsync(IdentityDbContext db, IConfiguration configuration, bool isDevelopment)
    {
        var roleDefinitions = new[]
        {
            Role.Create("Patient", "End user who books appointments"),
            Role.Create("Doctor", "Medical professional who provides consultations"),
            // QA reviewers cross-check a doctor's examination before it can go to payment and final submission.
            Role.Create("QA", "Quality-assurance reviewer who verifies examinations"),
            Role.Create("Admin", "Platform administrator")
        };
        foreach (var definition in roleDefinitions)
        {
            if (!await db.Roles.AnyAsync(r => r.Name == definition.Name))
                db.Roles.Add(definition);
        }
        await db.SaveChangesAsync();

        // Only seed a predictable local administrator in Development. Production must provision
        // an administrator through a controlled deployment/identity process.
        if (!isDevelopment) return;

        await SeedUserAsync(db, configuration["AdminSeed:Email"], configuration["AdminSeed:Password"],
            "MediCare Administrator", "Admin");
        // Optional development QA reviewer (configure QaSeed:Email / QaSeed:Password).
        await SeedUserAsync(db, configuration["QaSeed:Email"], configuration["QaSeed:Password"],
            "MediCare QA Reviewer", "QA");
    }

    private static async Task SeedUserAsync(
        IdentityDbContext db, string? email, string? password, string fullName, string roleName)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return;

        var normalizedEmail = email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == normalizedEmail)) return;

        var role = await db.Roles.SingleAsync(r => r.Name == roleName);
        db.Users.Add(User.Create(normalizedEmail, password, fullName, role.Id, new SystemClock()));
        await db.SaveChangesAsync();
    }
}
