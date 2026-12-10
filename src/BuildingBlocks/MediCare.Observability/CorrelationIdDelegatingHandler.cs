using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace MediCare.Observability;

/// <summary>
/// Outgoing-HTTP counterpart of CorrelationIdMiddleware. It copies the current request's correlation ID onto
/// calls made to other services (or creates one), so a single patient action can be traced across gateway and
/// services in the logs.
/// </summary>
public sealed class CorrelationIdDelegatingHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _accessor;
    private readonly ILogger<CorrelationIdDelegatingHandler> _log;

    public CorrelationIdDelegatingHandler(IHttpContextAccessor accessor, ILogger<CorrelationIdDelegatingHandler> log)
    {
        (_accessor, _log) = (accessor, log);
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        // Reuse the ID of the request currently being handled so downstream services log under the same ID.
        var corrId = _accessor.HttpContext?.Items[CorrelationIdMiddleware.HeaderName]?.ToString();

        // No incoming request (for example a background job): create a fresh ID so the outgoing call can
        // still be traced.
        if (string.IsNullOrWhiteSpace(corrId))
        {
            corrId = Guid.NewGuid().ToString("N");
            _log.LogDebug("Generated correlation ID {Id}", corrId);
        }

        if (!request.Headers.Contains(CorrelationIdMiddleware.HeaderName))
            request.Headers.TryAddWithoutValidation(CorrelationIdMiddleware.HeaderName, corrId);

        return base.SendAsync(request, ct);
    }
}