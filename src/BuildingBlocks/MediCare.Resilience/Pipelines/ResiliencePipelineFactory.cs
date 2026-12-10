
using MediCare.Resilience.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using Polly.Timeout;

namespace MediCare.Resilience.Pipelines;

/// <summary>
/// Registry of named Polly pipelines. Used by handlers that need to invoke
/// resilience around non-HTTP work (e.g., a RabbitMQ publish or DB call).
/// </summary>
public sealed class ResiliencePipelineFactory
{
    private readonly ResilienceOptions _opts;
    private readonly ILogger<ResiliencePipelineFactory> _log;

    public ResiliencePipelineFactory(
        IOptions<ResilienceOptions> opts,
        ILogger<ResiliencePipelineFactory> log)
    {
        (_opts, _log) = (opts.Value, log);
    }

    public ResiliencePipeline Get(string name)
    {
        return name switch
        {
            PipelineNames.Standard => BuildStandard(),
            PipelineNames.RetryOnly => BuildRetryOnly(),
            PipelineNames.NoRetry => BuildNoRetry(),
            _ => throw new ArgumentException($"Unknown pipeline name '{name}'.", nameof(name))
        };
    }

    // ----------------------------------------------------------------
    // Standard — retry + circuit breaker + timeouts
    // ----------------------------------------------------------------
    private ResiliencePipeline BuildStandard()
    {
        return new ResiliencePipelineBuilder()
            .AddRetry(BuildRetryOptions())
            .AddCircuitBreaker(BuildCircuitBreakerOptions())
            .AddTimeout(TimeSpan.FromSeconds(_opts.AttemptTimeoutSeconds))
            .Build();
    }

    // ----------------------------------------------------------------
    // Retry-only — no circuit breaker
    // ----------------------------------------------------------------
    private ResiliencePipeline BuildRetryOnly()
    {
        return new ResiliencePipelineBuilder()
            .AddRetry(BuildRetryOptions())
            .AddTimeout(TimeSpan.FromSeconds(_opts.AttemptTimeoutSeconds))
            .Build();
    }

    // ----------------------------------------------------------------
    // NoRetry — single attempt with timeout (for POSTs without idempotency)
    // ----------------------------------------------------------------
    private ResiliencePipeline BuildNoRetry()
    {
        return new ResiliencePipelineBuilder()
            .AddTimeout(TimeSpan.FromSeconds(_opts.AttemptTimeoutSeconds))
            .Build();
    }

    // ----------------------------------------------------------------
    // Shared strategy builders
    // ----------------------------------------------------------------
    private RetryStrategyOptions BuildRetryOptions()
    {
        return new()
        {
            MaxRetryAttempts = _opts.MaxRetryAttempts,
            BackoffType = DelayBackoffType.Exponential,
            UseJitter = true,                                    // prevents thundering herd
            Delay = TimeSpan.FromMilliseconds(_opts.RetryBaseDelayMs),

            // Only retry on transient failures — never retry 4xx client errors
            ShouldHandle = new PredicateBuilder()
                .Handle<HttpRequestException>()
                .Handle<TimeoutRejectedException>()
                .Handle<TaskCanceledException>(ex => ex.InnerException is TimeoutException)
                .Handle<IOException>(),

            OnRetry = args =>
            {
                _log.LogWarning(
                    "Retry attempt {Attempt} after {Delay}ms. Reason: {Reason}",
                    args.AttemptNumber + 1,
                    args.RetryDelay.TotalMilliseconds,
                    args.Outcome.Exception?.Message ?? args.Outcome.Result?.ToString() ?? "unknown");
                return default;
            }
        };
    }

    private CircuitBreakerStrategyOptions BuildCircuitBreakerOptions()
    {
        return new()
        {
            FailureRatio = _opts.CircuitBreakerFailureRatio,
            SamplingDuration = TimeSpan.FromSeconds(_opts.CircuitBreakerSamplingDurationSeconds),
            MinimumThroughput = _opts.CircuitBreakerMinimumThroughput,
            BreakDuration = TimeSpan.FromSeconds(_opts.CircuitBreakerBreakDurationSeconds),

            ShouldHandle = new PredicateBuilder()
                .Handle<HttpRequestException>()
                .Handle<TimeoutRejectedException>(),

            OnOpened = args =>
            {
                _log.LogError(
                    "Circuit OPENED. BreakDuration={Break}s. Reason: {Reason}",
                    args.BreakDuration.TotalSeconds,
                    args.Outcome.Exception?.Message ?? "unknown");
                return default;
            },
            OnClosed = _ =>
            {
                _log.LogInformation("Circuit CLOSED — traffic resumed.");
                return default;
            },
            OnHalfOpened = _ =>
            {
                _log.LogInformation("Circuit HALF-OPEN — probing downstream.");
                return default;
            }
        };
    }
}