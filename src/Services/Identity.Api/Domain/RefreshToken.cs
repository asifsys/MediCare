
using MediCare.SharedKernel;

namespace Identity.Api.Domain;

/// <summary>
/// Long-lived credential that lets a user obtain a new access token without logging in again. Only a hash is
/// stored, so a database leak does not expose usable tokens. IP address and user agent are kept so suspicious
/// sessions can be audited and revoked individually.
/// </summary>
public class RefreshToken : Entity
{
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = default!;
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }

    /// <summary>
    /// A refresh token may be used only while it has not been revoked and has not expired.
    /// </summary>
    public bool IsActive
    {
        get
        {
            return RevokedAt is null && ExpiresAt > DateTime.UtcNow;
        }
    }
}