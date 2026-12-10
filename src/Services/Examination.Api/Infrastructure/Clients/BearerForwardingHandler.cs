using System.Net.Http.Headers;

namespace Examination.Api.Infrastructure.Clients;

/// <summary>
/// Copies the caller's "Authorization: Bearer ..." header onto calls this service makes to other services, so
/// Appointment.Api and Patient.Api see (and authorise) the real signed-in user.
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
