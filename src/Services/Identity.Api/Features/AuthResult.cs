
namespace Identity.Api.Features;

/// <summary>
/// What the client receives after signing in or registering: a short-lived access token, a refresh token and
/// a user summary, so the UI can log the user in and show their name from a single call.
/// </summary>
public sealed record AuthResult(string AccessToken,string RefreshToken,DateTime AccessTokenExpiresAt, UserDto User);

/// <summary>
/// The part of a user that is safe to send to clients. It deliberately leaves out the password hash.
/// </summary>
public sealed record UserDto(Guid Id, string Email, string FullName, string Role);