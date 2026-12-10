using System;
using System.Collections.Generic;
using System.Text;

namespace MediCare.Resilience.Options
{

    /// <summary>
    /// Tunable knobs for the standard resilience pipeline.
    /// Bind from configuration section "Resilience" or override per service.
    /// </summary>
    public sealed class ResilienceOptions
    {
        public const string SectionName = "Resilience";

        /// <summary>Maximum number of retry attempts after the initial call fails.</summary>
        public int MaxRetryAttempts { get; set; } = 3;

        /// <summary>Base delay between retries (exponential backoff multiplies this).</summary>
        public int RetryBaseDelayMs { get; set; } = 300;

        /// <summary>Percentage of failures within the sampling window before the circuit opens.</summary>
        public double CircuitBreakerFailureRatio { get; set; } = 0.5;

        /// <summary>Minimum number of calls required before the circuit can trip.</summary>
        public int CircuitBreakerMinimumThroughput { get; set; } = 10;

        /// <summary>How long to sample failures (opens the window).</summary>
        public int CircuitBreakerSamplingDurationSeconds { get; set; } = 30;

        /// <summary>How long the circuit stays open before allowing a half-open probe.</summary>
        public int CircuitBreakerBreakDurationSeconds { get; set; } = 30;

        /// <summary>Per-attempt timeout (each individual HTTP call).</summary>
        public int AttemptTimeoutSeconds { get; set; } = 10;

        /// <summary>Total timeout across all retries.</summary>
        public int TotalTimeoutSeconds { get; set; } = 30;

        /// <summary>Maximum concurrent HTTP requests through the pipeline.</summary>
        public int ConcurrencyLimit { get; set; } = 100;
    }
}
