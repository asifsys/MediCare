using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Telemedicine.Api.Options;
using Twilio.Jwt.AccessToken;
using Twilio.Rest.Video.V1;

namespace Telemedicine.Api.Infrastructure.Providers;

/// <summary>
/// Twilio implementation of the video provider: it issues room access tokens and closes rooms. Media never
/// passes through this server; participants connect to Twilio directly with the token.
/// </summary>
public sealed class TwilioVideoProvider : IVideoProvider
{
    private readonly VideoOptions _opts;
    private readonly ILogger<TwilioVideoProvider> _log;

    public TwilioVideoProvider(IOptions<VideoOptions> opts, ILogger<TwilioVideoProvider> log)
    {
        (_opts, _log) = (opts.Value, log);
    }

    public string Name
    {
        get
        {
            return "Twilio";
        }
    }

    /// <summary>
    /// Builds a Twilio token that allows one identity to join one room. The requested lifetime is not
    /// applied: the SDK's default of one hour is used.
    /// </summary>
    public Task<VideoAccessToken> CreateAccessTokenAsync(
    string roomName, string identity, TimeSpan ttl, CancellationToken ct = default)
    {
        // Fail with a clear message when Twilio credentials are not configured.
        if (string.IsNullOrWhiteSpace(_opts.ApiKey) ||
            string.IsNullOrWhiteSpace(_opts.ApiSecret) ||
            string.IsNullOrWhiteSpace(_opts.AccountSid))
        {
            throw new InvalidOperationException(
                "Twilio credentials are not configured. Set Video:AccountSid, Video:ApiKey, Video:ApiSecret.");
        }

        // VideoGrant has ONLY a Room property in the C# SDK.
        // The token allows joining only this one room, so a leaked token cannot be used for other
        // consultations.
        var grant = new VideoGrant { Room = roomName };
        var grants = new HashSet<IGrant> { grant };

        // C# SDK Token constructor: 4 positional args + grants named.
        // There is NO expires parameter and NO Ttl property.
        var token = new Token(
            _opts.AccountSid,
            _opts.ApiKey,
            _opts.ApiSecret,
            identity,
            grants: grants);

        var jwt = token.ToJwt();

        // The C# SDK token defaults to 1 hour. Do not attempt to set Ttl.
        var defaultTtl = TimeSpan.FromHours(1);

        _log.LogInformation(
            "Issued Twilio token for identity {Identity} room {Room} (default TTL 1h)",
            identity, roomName);

        return Task.FromResult(new VideoAccessToken(
            jwt,
            DateTime.UtcNow.Add(defaultTtl)));
    }

    //public Task<VideoAccessToken> CreateAccessTokenAsync(
    //   string roomName, string identity, TimeSpan ttl, CancellationToken ct = default)
    //{
    //    if (string.IsNullOrWhiteSpace(_opts.ApiKey) ||
    //        string.IsNullOrWhiteSpace(_opts.ApiSecret) ||
    //        string.IsNullOrWhiteSpace(_opts.AccountSid))
    //    {
    //        throw new InvalidOperationException(
    //            "Twilio credentials are not configured. " +
    //            "Set Video:AccountSid, Video:ApiKey, Video:ApiSecret.");
    //    }

    //    // Clamp TTL to Twilio's maximum (24 hours)
    //    var effectiveTtl = ttl > TimeSpan.FromHours(24)
    //        ? TimeSpan.FromHours(24)
    //        : ttl;

    //    var now = DateTimeOffset.UtcNow;
    //    var expires = now.Add(effectiveTtl);

    //    // ---- 1. Build the JWT header ----------------------------------------
    //    // Twilio requires typ=JWT, alg=HS256, cty=twilio-fpa;v=1
    //    var header = new JwtHeader(
    //        new SigningCredentials(
    //            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opts.ApiSecret)),
    //            SecurityAlgorithms.HmacSha256));

    //    header["typ"] = "JWT";
    //    header["alg"] = "HS256";
    //    header["cty"] = "twilio-fpa;v=1";    // ← critical; SDK sets this automatically

    //    // ---- 2. Build the payload -------------------------------------------
    //    // The `grants` claim is a nested object. Build it as a JObject so the
    //    // JSON serialization matches what Twilio expects.
    //    var grants = new Dictionary<string, object>
    //    {
    //        ["identity"] = identity,
    //        ["video"] = new Dictionary<string, object>
    //        {
    //            ["room"] = roomName
    //        }
    //    };

    //    var nowUnix = now.ToUnixTimeSeconds();
    //    var expUnix = expires.ToUnixTimeSeconds();

    //    var payload = new JwtPayload
    //    {
    //        ["jti"] = $"{_opts.ApiKey}-{nowUnix}",
    //        ["iss"] = _opts.ApiKey,           // API Key SID (SK...)
    //        ["sub"] = _opts.AccountSid,       // Account SID (AC...)
    //        ["iat"] = nowUnix,
    //        ["nbf"] = nowUnix,
    //        ["exp"] = expUnix,
    //        ["grants"] = grants
    //    };

    //    // ---- 3. Sign and serialize ------------------------------------------
    //    var token = new JwtSecurityToken(header, payload);
    //    var handler = new JwtSecurityTokenHandler();
    //    var jwt = handler.WriteToken(token);

    //    _log.LogInformation(
    //        "Issued Twilio token. Identity={Identity} Room={Room} TTL={Ttl}s ExpiresAt={Exp}",
    //        identity, roomName, (int)effectiveTtl.TotalSeconds, expires);

    //    return Task.FromResult(new VideoAccessToken(jwt, expires.UtcDateTime));
    //}

    /// <summary>
    /// Best effort: closes any in-progress Twilio room for the session. Failures are logged and swallowed so
    /// ending the session locally still succeeds.
    /// </summary>
    public async Task EndRoomAsync(string roomName, CancellationToken ct = default)
    {
        try
        {
            // Find the room by its unique name while it is still in progress.
            var rooms = await RoomResource.ReadAsync(
                uniqueName: roomName,
                status: RoomResource.RoomStatusEnum.InProgress);

            foreach (var room in rooms)
            {
                await RoomResource.UpdateAsync(room.Sid, RoomResource.RoomStatusEnum.Completed);
                _log.LogInformation("Ended Twilio room {RoomSid} ({UniqueName})",
                    room.Sid, roomName);
            }
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Failed to end Twilio room {Room}", roomName);
        }
    }
}