using MediCare.Common.Time;
using MediCare.SharedKernel;

namespace Identity.Api.Domain
{
    /// <summary>
    /// Account for anyone who signs in. Setters are private and creation goes through Create, so the e-mail
    /// is always normalized and the password is always hashed before it can be stored.
    /// </summary>
    public class User : Entity
    {
        public string Email { get; private set; } = default!;
        public string PasswordHash { get; private set; } = default!;
        public string FullName { get; private set; } = default!;
        public Guid RoleId { get; private set; }
        public Role Role { get; private set; } = default!;
        public DateTime CreatedAt { get; private set; }

        private User() { }

        /// <summary>
        /// Single way to build a user. It lower-cases the e-mail and hashes the password so neither rule can
        /// be forgotten by a caller.
        /// </summary>
        public static User Create(string email, string password, string fullName, Guid roleId, IClock clock)
        {
            return new User
            {
                // Normalize the e-mail so 'A@x.com' and 'a@x.com' are one account.
                Email = email.ToLowerInvariant(),
                // BCrypt is salted and deliberately slow, which makes stolen hashes expensive to crack. The
                // plain password is never stored.
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                FullName = fullName,
                RoleId = roleId,
                CreatedAt = clock.UtcNow
            };
        }

        /// <summary>Updates the safe profile fields and role assignment from the administrator workflow.</summary>
        public void UpdateProfile(string email, string fullName, Guid roleId)
        {
            Email = email.Trim().ToLowerInvariant();
            FullName = fullName.Trim();
            RoleId = roleId;
        }

        /// <summary>
        /// Compares a plain password with the stored BCrypt hash without ever exposing the hash.
        /// </summary>
        public bool VerifyPassword(string password)
        {
            return BCrypt.Net.BCrypt.Verify(password, PasswordHash);
        }
    }
}
