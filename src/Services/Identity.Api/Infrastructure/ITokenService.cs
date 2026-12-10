

using Identity.Api.Domain;
using Identity.Api.Features;

namespace Identity.Api.Infrastructure;

/// <summary>
/// Contract for issuing tokens. Handlers depend on this interface instead of the JWT code, so signing and
/// storage can change or be faked in tests without touching the use cases.
/// </summary>
public interface ITokenService
{
    Task<Features.AuthResult> IssueAsync(User user, IEnumerable<string> roles, string ipAddress, string userAgent, CancellationToken ct = default);
}