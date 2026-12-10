
using MediCare.Resilience.Options;
using MediCare.Resilience.Pipelines;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MediCare.Resilience;

/// <summary>
/// Registration entry point for MediCare.Resilience. One call per service wires up the validated options and
/// the pipeline factory, so all services share the same failure-handling policy.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers all MediCare resilience services:
    ///   - ResilienceOptions bound from configuration section "Resilience"
    ///   - ResiliencePipelineFactory (named pipelines)
    ///   - Health checks for circuit breaker states
    /// Call this once per service in Program.cs.
    /// </summary>
    public static IServiceCollection AddMediCareResilience(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // ---- Options -----------------------------------------------------
        services
            .AddOptions<ResilienceOptions>()
            .Bind(configuration.GetSection(ResilienceOptions.SectionName))
            .Validate(o => o.MaxRetryAttempts >= 0 && o.MaxRetryAttempts <= 10,
                      "MaxRetryAttempts must be between 0 and 10.")
            .Validate(o => o.AttemptTimeoutSeconds > 0,
                      "AttemptTimeoutSeconds must be positive.")
            .Validate(o => o.TotalTimeoutSeconds >= o.AttemptTimeoutSeconds,
                      "TotalTimeoutSeconds must be >= AttemptTimeoutSeconds.")
            .ValidateOnStart();

        // ---- Pipelines ---------------------------------------------------
        services.AddSingleton<ResiliencePipelineFactory>();

        return services;
    }
}