using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Identity.Api.Domain;
using Identity.Api.Features;
using Identity.Api.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Identity.Api.Infrastructure;

/// <summary>
/// Builds the signed JWT access token and a random refresh token, and stores only the refresh token's hash.
/// </summary>
public sealed class TokenService : ITokenService
{
    private readonly JwtOptions _options;
    private readonly IdentityDbContext _db;

    public TokenService(IOptions<JwtOptions> options, IdentityDbContext db)
    {
        _options = options.Value;
        _db = db;
    }

    public async Task<Features.AuthResult> IssueAsync(
        User user,
        IEnumerable<string> roles,
        string ipAddress,
        string userAgent,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        // ---- 1. Build claims -------------------------------------------------
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            // A unique token ID allows an individual token to be tracked or revoked later.
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new("name", user.FullName),
            new("role", user.Role.Name)
        };
        // Roles are added in the standard ClaimTypes.Role form so [Authorize(Roles = ...)] works the same in
        // every service.
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        // ---- 2. Sign the JWT -------------------------------------------------
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var jwt = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now,
            // Short-lived access token (15 minutes by default) limits the damage if one leaks; the refresh
            // token is what renews it.
            expires: now.AddMinutes(_options.AccessTokenMinutes),
            signingCredentials: creds);

        var accessToken = new JwtSecurityTokenHandler().WriteToken(jwt);

        // ---- 3. Create + store refresh token ---------------------------------
        // 64 random bytes make the refresh token unguessable. The raw value goes to the client once and is
        // never stored.
        var refreshTokenRaw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        // Store only a SHA-256 hash, the same idea as password hashing, so a database leak does not hand out
        // usable refresh tokens.
        var refreshTokenHash = Convert.ToBase64String(
            SHA256.HashData(Encoding.UTF8.GetBytes(refreshTokenRaw)));

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshTokenHash,
            ExpiresAt = now.AddDays(_options.RefreshTokenDays),
            IpAddress = ipAddress,
            UserAgent = userAgent
        });
        await _db.SaveChangesAsync(ct);

        // ---- 4. Return -------------------------------------------------------
        return new AuthResult(
            AccessToken: accessToken,
            RefreshToken: refreshTokenRaw,
            AccessTokenExpiresAt: now.AddMinutes(_options.AccessTokenMinutes),
            User: new UserDto(user.Id, user.Email, user.FullName, user.Role.Name));
    }
}