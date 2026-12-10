using System.Net;
using System.Net.Http.Json;

namespace Telemedicine.Api.Infrastructure.Clients;

/// <summary>
/// HTTP client for fetching an appointment from Appointment.Api. A direct call is used because Telemedicine
/// does not own appointment data. NOTE: it does not forward the caller's token, so it is rejected by
/// Appointment.Api, which requires a login.
/// </summary>
public sealed class AppointmentClient : IAppointmentClient
{
    private readonly HttpClient _http;
    private readonly ILogger<AppointmentClient> _log;

    public AppointmentClient(HttpClient http, ILogger<AppointmentClient> log)
    {
        (_http, _log) = (http, log);
    }

    /// <summary>
    /// Fetches an appointment. It returns null both when the appointment does not exist and when the call
    /// fails (the failure is logged), so callers cannot tell an outage or a rejected call from a missing
    /// appointment.
    /// </summary>
    public async Task<AppointmentInfoDto?> GetAsync(Guid id, CancellationToken ct = default)
    {
        try
        {
            var resp = await _http.GetAsync($"/api/appointments/{id}", ct);
            if (resp.StatusCode == HttpStatusCode.NotFound) return null;
            resp.EnsureSuccessStatusCode();
            return await resp.Content.ReadFromJsonAsync<AppointmentInfoDto>(
                cancellationToken: ct);
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Appointment lookup failed for {Id}", id);
            return null;
        }
    }
}