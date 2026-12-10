using Identity.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Identity.Api.Infrastructure
{

    /// <summary>
    /// EF Core context for the Identity database. Each microservice owns its own database, so account data is
    /// isolated from patient and clinical data and can be secured and scaled separately.
    /// </summary>
    public class IdentityDbContext : DbContext
    {
        public DbSet<User> Users
        {
            get
            {
                return Set<User>();
            }
        }
        public DbSet<Role> Roles
        {
            get
            {
                return Set<Role>();
            }
        }
        public DbSet<RefreshToken> RefreshTokens
        {
            get
            {
                return Set<RefreshToken>();
            }
        }

        public IdentityDbContext(DbContextOptions<IdentityDbContext> opts) : base(opts) { }

        protected override void OnModelCreating(ModelBuilder mb)
        {
            mb.ApplyConfigurationsFromAssembly(typeof(IdentityDbContext).Assembly);
        }

    }
}
