
using Microsoft.AspNetCore.Builder;

namespace MediCare.Observability;

/// <summary>
/// Lets every service turn on correlation-ID support with one line (app.UseCorrelationId()) in Program.cs, so
/// no service re-implements it.
/// </summary>
public static class CorrelationIdExtensions
{
    public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder app)
    {
        return app.UseMiddleware<CorrelationIdMiddleware>();
    }
}