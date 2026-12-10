using System.Net;
using System.Net.Http.Json;

namespace Appointment.Api.Infrastructure.Clients;

/// <summary>
/// HTTP client for looking up a doctor in Doctor.Api. A direct call is used because Appointment does not own
/// doctor data.
/// </summary>
public sealed class DoctorClient : IDoctorClient
{
    private readonly HttpClient _http;
    private readonly ILogger<DoctorClient> _log;

    public DoctorClient(HttpClient http, ILogger<DoctorClient> log)
    {
        (_http, _log) = (http, log);
    }

    /// <summary>
    /// Fetches a doctor from Doctor.Api. It returns null both when the doctor does not exist and when the
    /// call fails (the failure is logged), so callers cannot tell an outage from a missing doctor. Currently
    /// no use case calls this client.
    /// </summary>
    public async Task<DoctorInfoDto?> GetDoctorAsync(Guid doctorId, CancellationToken ct = default)
    {
        try
        {
            var resp = await _http.GetAsync($"/api/doctors/{doctorId}", ct);
            if (resp.StatusCode == HttpStatusCode.NotFound) return null;
            resp.EnsureSuccessStatusCode();
            return await resp.Content.ReadFromJsonAsync<DoctorInfoDto>(cancellationToken: ct);
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Doctor lookup failed for {DoctorId}", doctorId);
            return null;
        }
    }
}

/// <summary>
/// Shape of the doctor response this client expects.
/// </summary>
public sealed record DoctorInfoDto(
    Guid Id, Guid UserId, string FirstName, string LastName,
    string LicenseNumber, decimal ConsultationFee, bool IsVerified);