using System;
using System.Collections.Generic;
using System.Text;


namespace MediCare.Resilience.Pipelines;

/// <summary>
/// Names of the registered resilience pipelines. Constants avoid typos in string keys when a pipeline is
/// looked up.
/// </summary>
public static class PipelineNames
{
    /// <summary>Full retry + circuit breaker + timeout + concurrency pipeline.</summary>
    public const string Standard = "medicare-standard";

    /// <summary>Retry only — for operations that should never circuit break.</summary>
    public const string RetryOnly = "medicare-retry-only";

    /// <summary>No retries, single attempt with timeout — for non-idempotent POSTs.</summary>
    public const string NoRetry = "medicare-no-retry";
}
