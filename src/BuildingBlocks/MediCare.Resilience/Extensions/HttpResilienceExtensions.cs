
using MediCare.Resilience.Pipelines;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using Polly.Timeout;

namespace MediCare.Resilience.Extensions;

/// <summary>
/// Attaches the shared failure policies to an HttpClient: Standard (retry + circuit breaker + timeouts) for
/// idempotent calls, RetryOnly, and NoRetry for non-idempotent POSTs such as payments. Centralizing this
/// means every service-to-service call fails in the same predictable way instead of each author choosing ad
/// hoc settings.
/// </summary>
public static class HttpResilienceExtensions
{
    /// <summary>
    /// Applies the standard MediCare resilience pipeline to an HttpClient:
    /// retry → circuit breaker → per-attempt timeout → total timeout.
    /// </summary>
    public static IHttpClientBuilder AddMediCareResilience(this IHttpClientBuilder builder)
    {
        builder.AddResilienceHandler(PipelineNames.Standard, (pipeline, context) =>
        {
            var opts = context.ServiceProvider
                .GetRequiredService<Microsoft.Extensions.Options.IOptions<
                    MediCare.Resilience.Options.ResilienceOptions>>().Value;

            pipeline
                .AddRetry(new HttpRetryStrategyOptions
                {
                    MaxRetryAttempts = opts.MaxRetryAttempts,
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = true,
                    Delay = TimeSpan.FromMilliseconds(opts.RetryBaseDelayMs),
                    // Retry only transient failures: network errors, timeouts, 408, 429 and 5xx. Other 4xx
                    // responses are never retried because repeating a bad request cannot succeed.
                    ShouldHandle = args => ValueTask.FromResult(
                        args.Outcome.Exception is HttpRequestException
                        or TimeoutRejectedException
                        || (args.Outcome.Result?.StatusCode is
                            System.Net.HttpStatusCode.RequestTimeout
                            or System.Net.HttpStatusCode.TooManyRequests
                            or >= System.Net.HttpStatusCode.InternalServerError))
                })
                .AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
                {
                    // Open the circuit when too large a share of calls fail, so a struggling service gets
                    // breathing room instead of a flood of retries.
                    FailureRatio = opts.CircuitBreakerFailureRatio,
                    SamplingDuration = TimeSpan.FromSeconds(opts.CircuitBreakerSamplingDurationSeconds),
                    MinimumThroughput = opts.CircuitBreakerMinimumThroughput,
                    BreakDuration = TimeSpan.FromSeconds(opts.CircuitBreakerBreakDurationSeconds)
                })
                .AddTimeout(TimeSpan.FromSeconds(opts.AttemptTimeoutSeconds));
        });

        // Outer total timeout wraps everything (retry + circuit breaker)
        builder.AddStandardResilienceHandler(o =>
        {
            o.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(30);
            o.AttemptTimeout.Timeout = TimeSpan.FromSeconds(10);
        });

        return builder;
    }

    /// <summary>
    /// Retry-only pipeline. Use for calls that should never trip a circuit —
    /// for example, health-check probes to a service that's known to restart often.
    /// </summary>
    public static IHttpClientBuilder AddMediCareRetryOnly(this IHttpClientBuilder builder)
    {
        builder.AddResilienceHandler(PipelineNames.RetryOnly, (pipeline, context) =>
        {
            pipeline.AddRetry(new HttpRetryStrategyOptions
            {
                MaxRetryAttempts = 3,
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                Delay = TimeSpan.FromMilliseconds(300)
            });
        });
        return builder;
    }

    /// <summary>
    /// No-retry pipeline. Use for non-idempotent POSTs where a retry would
    /// duplicate side effects (e.g., payment intents). Caller must supply an
    /// Idempotency-Key header instead.
    /// </summary>
    public static IHttpClientBuilder AddMediCareNoRetry(this IHttpClientBuilder builder)
    {
        builder.AddResilienceHandler(PipelineNames.NoRetry, (pipeline, context) =>
        {
            pipeline.AddTimeout(TimeSpan.FromSeconds(10));
        });
        return builder;
    }
}