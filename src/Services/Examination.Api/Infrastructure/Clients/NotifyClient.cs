using System.Net.Http.Json;

namespace Examination.Api.Infrastructure.Clients;

/// <summary>Sends a notification to a user through Notification.Api. Best effort: a notification must never
/// make the business action (booking, QA approval ...) fail, so every error is logged and swallowed.</summary>
public interface INotifyClient
{
    Task SendAsync(Guid userId, string title, string body, string category, string? deepLink, CancellationToken ct = default);
}

public sealed class NotifyClient : INotifyClient
{
    private readonly HttpClient _http;
    private readonly string? _key;
    private readonly ILogger<NotifyClient> _log;

    public NotifyClient(HttpClient http, IConfiguration config, ILogger<NotifyClient> log)
    {
        _http = http;
        _key = config["Internal:ApiKey"];
        _log = log;
    }

    public async Task SendAsync(Guid userId, string title, string body, string category, string? deepLink, CancellationToken ct = default)
    {
        if (userId == Guid.Empty || string.IsNullOrWhiteSpace(_key)) return;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/notifications/internal")
            {
                Content = JsonContent.Create(new { userId, title, body, category, deepLink })
            };
            request.Headers.Add("X-Internal-Key", _key);
            using var response = await _http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
                _log.LogWarning("Notification service answered {Status} for '{Title}'", (int)response.StatusCode, title);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _log.LogWarning(ex, "Could not send notification '{Title}' (is Notification.Api running?)", title);
        }
    }
}
