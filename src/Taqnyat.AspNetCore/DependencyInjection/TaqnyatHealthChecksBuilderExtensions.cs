using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

using Taqnyat.AspNetCore.Diagnostics;

namespace Taqnyat.AspNetCore.DependencyInjection;

/// <summary>Health-check registration.</summary>
public static class TaqnyatHealthChecksBuilderExtensions
{
    /// <summary>
    /// Adds a health check that reflects Taqnyat's published platform status. Requires <c>AddTaqnyat(...).AddSms()</c>.
    /// </summary>
    public static IHealthChecksBuilder AddTaqnyatCheck(
        this IHealthChecksBuilder builder,
        string name = "taqnyat",
        HealthStatus? failureStatus = null,
        IEnumerable<string>? tags = null,
        TimeSpan? timeout = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.AddCheck<TaqnyatHealthCheck>(name, failureStatus, tags, timeout);
    }
}
