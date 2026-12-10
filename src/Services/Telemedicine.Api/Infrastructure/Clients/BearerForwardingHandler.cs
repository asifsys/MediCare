using System.Net.Http.Headers;

namespace Telemedicine.Api.Infrastructure.Clients;

/// <summary>
/// Copies the incoming request's "Authorization: Bearer ..." header onto outgoing service-to-service calls.
///
/// WHY: Appointment.Api requires a signed-in user. AppointmentClient used to call it anonymously, got HTTP 401,
/// logged a warning and returned null, so Telemedicine reported "Appointment not found" for EVERY call and
/// no video session could ever be started. Forwarding the caller's own token keeps the original user's
/// identity and permissions end-to-end (a patient can only read their own appointment, and so on).
/// </summary>
public sealed class BearerForwardingHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _accessor;

    public BearerForwardingHandler(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var header = _accessor.HttpContext?.Request.Headers.Authorization.ToString();
        if (request.Headers.Authorization is null
            && !string.IsNullOrWhiteSpace(header)
            && AuthenticationHeaderValue.TryParse(header, out var value))
        {
            request.Headers.Authorization = value;
        }
        return base.SendAsync(request, cancellationToken);
    }
}
