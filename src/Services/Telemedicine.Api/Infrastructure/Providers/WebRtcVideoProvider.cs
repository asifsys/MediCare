namespace Telemedicine.Api.Infrastructure.Providers;

/// <summary>
/// Peer-to-peer video using the browser's built-in WebRTC, with the SignalR TelemedHub as the signalling channel.
///
/// WHY: the Twilio provider needs paid credentials (the shipped appsettings contain placeholders), so out of the
/// box a doctor and patient could never actually see each other. This provider needs no account: media flows
/// directly between the two browsers; this server only relays the connection set-up messages (offer / answer /
/// ICE candidates) and enforces that only the two participants of an appointment can join its room.
///
/// LIMITATION: without a TURN server, two users behind strict NATs/firewalls may fail to connect. Add TURN
/// servers to "Telehealth:IceServers" in the web app's appsettings or switch Video:Provider to "Twilio".
/// </summary>
public sealed class WebRtcVideoProvider : IVideoProvider
{
    public string Name
    {
        get
        {
            return "WebRTC";
        }
    }

    /// <summary>
    /// WebRTC needs no provider token; the returned value is an opaque placeholder so the API shape stays the same
    /// for every provider. Authorisation is done by the hub (JWT + participant check), not by this token.
    /// </summary>
    public Task<VideoAccessToken> CreateAccessTokenAsync(
        string roomName, string identity, TimeSpan ttl, CancellationToken ct = default)
    {
        return Task.FromResult(new VideoAccessToken(Guid.NewGuid().ToString("N"), DateTime.UtcNow.Add(ttl)));
    }

    /// <summary>Nothing to close on the provider side: peers simply disconnect.</summary>
    public Task EndRoomAsync(string roomName, CancellationToken ct = default)
    {
        return Task.CompletedTask;
    }
}
