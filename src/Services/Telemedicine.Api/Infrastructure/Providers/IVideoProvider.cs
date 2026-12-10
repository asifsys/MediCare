namespace Telemedicine.Api.Infrastructure.Providers;

/// <summary>
/// Contract for a video provider. Handlers use it instead of Twilio directly, so the provider can be replaced
/// or faked in tests.
/// </summary>
public interface IVideoProvider
{
    string Name { get; }
    Task<VideoAccessToken> CreateAccessTokenAsync(
        string roomName, string identity, TimeSpan ttl, CancellationToken ct = default);
    Task EndRoomAsync(string roomName, CancellationToken ct = default);
}

/// <summary>
/// A signed token that lets one person join one room, with its expiry time.
/// </summary>
public sealed record VideoAccessToken(string Token, DateTime ExpiresAt);