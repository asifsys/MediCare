
namespace Identity.Api.Options;

/// <summary>
/// Strongly typed settings from the Jwt configuration section (issuer, audience, signing key, token
/// lifetimes). They are validated on startup in Program.cs so a missing or weak key stops the service instead
/// of failing later.
/// </summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "medicare.identity";
    public string Audience { get; set; } = "medicare.clients";

    // ↓ this is the missing one
    public string SigningKey { get; set; } = default!;

    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
}