using Appointment.Api.Domain;
using System.Net;
using System.Net.Http.Json;

namespace Examination.Api.Infrastructure.Clients;

/// <summary>Another MediCare service could not be reached or answered with a failure (HTTP 503).</summary>
public sealed class UpstreamException : Exception
{
    public UpstreamException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>The fields of an appointment this service needs.</summary>
public sealed record AppointmentInfo(
    Guid Id, Guid PatientId, Guid DoctorId, string? DoctorNameSnapshot,
    DateTime ScheduledAtUtc, AppointmentType Type, AppointmentStatus Status, decimal ConsultationFee);

public interface IAppointmentClient 
{
    /// <summary>Null when the appointment does not exist or the caller may not see it.</summary>
    Task<AppointmentInfo?> GetAsync(Guid appointmentId, CancellationToken ct);
    /// <summary>Moves the appointment to InProgress (a Pending one is confirmed implicitly).</summary>
    Task<bool> StartAsync(Guid appointmentId, CancellationToken ct);
    /// <summary>Marks the appointment Completed after the examination is finalised.</summary>
    Task<bool> CompleteAsync(Guid appointmentId, CancellationToken ct);
}

public sealed class AppointmentClient : IAppointmentClient
{
    private readonly HttpClient _http;
    private readonly ILogger<AppointmentClient> _log;

    public AppointmentClient(HttpClient http, ILogger<AppointmentClient> log)
    {
        _http = http;
        _log = log;
    }

    public async Task<AppointmentInfo?> GetAsync(Guid appointmentId, CancellationToken ct)
    {
        try
        {
            using var response = await _http.GetAsync($"api/appointments/{appointmentId}", ct);
            if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden)
                return null;
            if (!response.IsSuccessStatusCode)
                throw new UpstreamException($"Appointment service answered {(int)response.StatusCode}.");
            return await response.Content.ReadFromJsonAsync<AppointmentInfo>(cancellationToken: ct);
        }
        catch (HttpRequestException ex)
        {
            throw new UpstreamException("The appointment service is not reachable. Is Appointment.Api running on its port?", ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new UpstreamException("The appointment service timed out.", ex);
        }
    }

    public Task<bool> StartAsync(Guid appointmentId, CancellationToken ct)
    {
        return PostAsync($"api/appointments/{appointmentId}/start", ct);
    }

    public Task<bool> CompleteAsync(Guid appointmentId, CancellationToken ct)
    {
        return PostAsync($"api/appointments/{appointmentId}/complete", ct);
    }

    private async Task<bool> PostAsync(string url, CancellationToken ct)
    {
        try
        {
            using var response = await _http.PostAsync(url, null, ct);
            if (!response.IsSuccessStatusCode)
                _log.LogWarning("POST {Url} returned {Status}", url, (int)response.StatusCode);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException ex)
        {
            throw new UpstreamException("The appointment service is not reachable. Is Appointment.Api running on its port?", ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new UpstreamException("The appointment service timed out.", ex);
        }
    }
}

public interface IPatientClient
{
    /// <summary>Best-effort patient name; null when the patient has no profile or the service is down.</summary>
    Task<string?> GetNameAsync(Guid patientUserId, CancellationToken ct);
}

public sealed record PatientNameInfo(string FirstName, string LastName);

public sealed class PatientClient : IPatientClient
{
    private readonly HttpClient _http;
    private readonly ILogger<PatientClient> _log;

    public PatientClient(HttpClient http, ILogger<PatientClient> log)
    {
        _http = http;
        _log = log;
    }

    public async Task<string?> GetNameAsync(Guid patientUserId, CancellationToken ct)
    {
        try
        {
            using var response = await _http.GetAsync($"api/patients/by-user/{patientUserId}", ct);
            if (!response.IsSuccessStatusCode) return null;
            var info = await response.Content.ReadFromJsonAsync<PatientNameInfo>(cancellationToken: ct);
            return info is null ? null : (info.FirstName + " " + info.LastName).Trim();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // The name is a convenience snapshot; do not block the examination because the patient service is down.
            _log.LogWarning(ex, "Could not look up the patient name for {PatientId}", patientUserId);
            return null;
        }
    }
}
