using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace MediCare.Observability;

/// <summary>
/// Guarantees every request carries an X-Correlation-Id. It reuses the caller's ID when present, otherwise
/// creates one, echoes it in the response and attaches it to every log line of the request. One booking can
/// touch several microservices, and this single ID is what lets support follow it end to end.
/// </summary>
public sealed class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-Id";
    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdMiddleware> _log;

    public CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> log)
    {
        (_next, _log) = (next, log);
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        // Trust an ID that the gateway or another service already sent so the whole call chain shares one ID;
        // otherwise start a new one.
        var corrId = ctx.Request.Headers.TryGetValue(HeaderName, out var h)
            && !string.IsNullOrWhiteSpace(h)
            ? h.ToString()
            : Guid.NewGuid().ToString("N");

        // Keep the ID for the rest of this request (the outgoing-HTTP handler reads it from here) and echo it
        // to the caller so a user or support agent can quote it when reporting a problem.
        ctx.Items[HeaderName] = corrId;
        ctx.Response.Headers[HeaderName] = corrId;

        // Attach the ID to every log entry written while this request runs, so all log lines of one request
        // can be found with a single search.
        using (_log.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = corrId }))
        {
            await _next(ctx);
        }
    }
}