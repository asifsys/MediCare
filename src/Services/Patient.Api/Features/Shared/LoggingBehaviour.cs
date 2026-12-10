using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Patient.Api.Features.Shared;

/// <summary>
/// MediatR pipeline step wrapping every command and query: logs start, duration and failures in one place
/// instead of in each handler.
/// </summary>
public sealed class LoggingBehaviour<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<LoggingBehaviour<TRequest, TResponse>> _log;

    public LoggingBehaviour(ILogger<LoggingBehaviour<TRequest, TResponse>> log)
    {
        _log = log;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        var name = typeof(TRequest).Name;
        // Time every request so slow use cases are easy to spot.
        var sw = Stopwatch.StartNew();

        _log.LogInformation("Handling {RequestName}", name);

        try
        {
            var response = await next();
            sw.Stop();
            _log.LogInformation("Handled {RequestName} in {ElapsedMs}ms",
                name, sw.ElapsedMilliseconds);
            return response;
        }
        catch (Exception ex)
        {
            sw.Stop();
            _log.LogError(ex, "Error handling {RequestName} after {ElapsedMs}ms",
                name, sw.ElapsedMilliseconds);
            // Log the failure and rethrow so normal error handling still happens.
            throw;
        }
    }
}