using MediatR;
using Microsoft.EntityFrameworkCore;
using MediCare.Common.Exceptions;
using MediCare.Common.Time;
using Identity.Api.Domain;
using Identity.Api.Infrastructure;

namespace Identity.Api.Features.Register;

/// <summary>
/// Creates the account: rejects duplicate e-mails, resolves the requested role, saves the user and returns
/// tokens so the person is logged in right after signing up.
/// </summary>
public sealed class RegisterHandler : IRequestHandler<RegisterCommand, AuthResult>
{
    private readonly IdentityDbContext _db;
    private readonly ITokenService _tokens;
    private readonly IClock _clock;

    public RegisterHandler(IdentityDbContext db, ITokenService tokens, IClock clock)
    {
        (_db, _tokens, _clock) = (db, tokens, clock);
    }

    public async Task<AuthResult> Handle(RegisterCommand cmd, CancellationToken ct)
    {
        // Reject a duplicate e-mail with a clear conflict error. Two simultaneous sign-ups could still race
        // unless the database also enforces a unique index on e-mail.
        if (await _db.Users.AnyAsync(u => u.Email == cmd.Email.ToLowerInvariant(), ct))
            throw new ConflictException("Email already registered.");

        // Public registration must never allow a caller to assign themselves Doctor or Admin.
        // Staff accounts are provisioned by an administrator workflow.
        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == "Patient", ct)
            ?? throw new DomainException("Patient role has not been seeded.");

        // The factory normalizes the e-mail and hashes the password; the handler never handles the plain
        // password again.
        var user = User.Create(cmd.Email, cmd.Password, cmd.FullName, role.Id, _clock);

        _db.Users.Add(user);
        // Save the account first so the token's subject refers to a real, persisted user.
        await _db.SaveChangesAsync(ct);

        // Sign the new user in immediately so the sign-up screen does not need a second login call.
        return await _tokens.IssueAsync(user, new[] { role.Name }, "0.0.0.0", "unknown", ct);
    }
}
