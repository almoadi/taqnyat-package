using Microsoft.Extensions.Diagnostics.HealthChecks;

using Taqnyat.AspNetCore.Sms.Contracts;

namespace Taqnyat.AspNetCore.Diagnostics;

/// <summary>
/// Reports Taqnyat's published platform status (<c>/system/status</c>, no credentials needed).
/// Healthy when Taqnyat says all services are operational, Degraded during announced maintenance, and the registration's
/// failure status (Unhealthy by default) when the status cannot be read at all. Requires <c>AddSms()</c>.
/// </summary>
internal sealed class TaqnyatHealthCheck(IServiceStatusProvider status) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var result = await status.GetStatusAsync(cancellationToken).ConfigureAwait(false);

        if (!result.IsSuccess)
        {
            return new HealthCheckResult(
                context.Registration.FailureStatus,
                $"Taqnyat status could not be read: {result.Error.Kind}.",
                data: new Dictionary<string, object> { ["errorKind"] = result.Error.Kind.ToString() });
        }

        var current = result.Value;
        return current.IsOperational
            ? HealthCheckResult.Healthy(current.Description)
            : HealthCheckResult.Degraded(
                current.Description,
                data: new Dictionary<string, object> { ["service"] = current.Service ?? string.Empty });
    }
}
