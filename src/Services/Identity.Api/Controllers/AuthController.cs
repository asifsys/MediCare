using System.Security.Cryptography;
using System.Text;
using Identity.Api.Features.Login;
using Identity.Api.Features.Register;
using Identity.Api.Infrastructure;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Identity.Api.Controllers;

/// <summary>
/// HTTP entry point for sign-up and sign-in. It only forwards each request to MediatR; the rules live in the
/// handlers so they can be tested without HTTP. Both endpoints are anonymous because the caller has no token
/// yet.
/// </summary>
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IdentityDbContext _db;
    private readonly ITokenService _tokens;
    public AuthController(IMediator m, IdentityDbContext db, ITokenService tokens)
    {
        _mediator = m;
        _db = db;
        _tokens = tokens;
    }

    /// <summary>
    /// Public sign-up. Creates the account and signs the user in.
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(RegisterCommand cmd, CancellationToken ct)
    {
                return Ok(await _mediator.Send(cmd, ct));

    }

    /// <summary>
    /// Public sign-in. Returns tokens when the credentials are correct.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginCommand cmd, CancellationToken ct)
    {
        return Ok(await _mediator.Send(cmd, ct));
    }

    /// <summary>
    /// Exchanges a valid refresh token for a new access token (and a new refresh token). The web client calls
    /// this when an access token expires (15 minutes by default); before this endpoint existed every user was
    /// signed out after 15 minutes. The old refresh token is revoked (rotation), so a stolen one stops working
    /// as soon as the real user refreshes.
    /// </summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return BadRequest(new { error = new { message = "Refresh token is required." } });

        // Only the SHA-256 hash of a refresh token is stored (see TokenService), so hash the input to look it up.
        var hash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(request.RefreshToken)));
        var stored = await _db.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == hash, ct);
        if (stored is null || !stored.IsActive)
            return Unauthorized(new { error = new { message = "Refresh token is invalid or has expired." } });

        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == stored.UserId, ct);
        if (user is null)
            return Unauthorized(new { error = new { message = "Account no longer exists." } });

        stored.RevokedAt = DateTime.UtcNow;   // rotation: each refresh token can be used once
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var agent = Request.Headers.UserAgent.ToString();
        // IssueAsync saves changes, which also persists the revocation above.
        return Ok(await _tokens.IssueAsync(user, new[] { user.Role.Name }, ip, agent, ct));
    }

    /// <summary>
    /// Revokes a refresh token so it cannot be used again. Always answers 204: it does not reveal whether the
    /// token existed.
    /// </summary>
    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout([FromBody] RefreshRequest request, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            var hash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(request.RefreshToken)));
            var stored = await _db.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == hash, ct);
            if (stored is not null && stored.RevokedAt is null)
            {
                stored.RevokedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync(ct);
            }
        }
        return NoContent();
    }
}

/// <summary>Body for refresh and logout: the raw refresh token issued at sign-in.</summary>
public sealed record RefreshRequest(string RefreshToken);
