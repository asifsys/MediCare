using Identity.Api.Infrastructure;
using MediatR;
using MediCare.Common.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Identity.Api.Features.Login;

/// <summary>
/// Checks the credentials and issues tokens. An unknown e-mail and a wrong password produce the same error,
/// so attackers cannot discover which e-mails have accounts.
/// </summary>
public sealed class LoginHandler : IRequestHandler<LoginCommand, AuthResult>
{
    private readonly IdentityDbContext _db;
    private readonly ITokenService _tokens;

    public LoginHandler(IdentityDbContext db, ITokenService tokens)
    {
        (_db, _tokens) = (db, tokens);
    }

    public async Task<AuthResult> Handle(LoginCommand cmd, CancellationToken ct)
    {
        var user = await _db.Users
            .Include(u => u.Role)
            // E-mails are stored in lower case, so normalize before comparing to make sign-in case-
            // insensitive.
            .FirstOrDefaultAsync(u => u.Email == cmd.Email.ToLowerInvariant(), ct);

        // One message for both cases so the response does not reveal whether the e-mail exists.
        if (user is null || !user.VerifyPassword(cmd.Password))
            throw new UnauthorizedException("Invalid email or password.");

        // The IP address and user agent are placeholders. Passing the real values from the HTTP request would
        // make the refresh-token audit data meaningful.
        return await _tokens.IssueAsync(user, new[] { user.Role.Name }, "0.0.0.0", "unknown", ct);
    }
}