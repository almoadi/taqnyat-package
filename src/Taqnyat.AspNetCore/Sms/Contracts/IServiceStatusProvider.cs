using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.Sms.Contracts;

/// <summary>Reads Taqnyat's published platform status (no credentials required).</summary>
public interface IServiceStatusProvider
{
    /// <summary>
    /// Gets the platform status. A maintenance notice is a <i>successful</i> result with
    /// <see cref="ServiceStatus.IsOperational"/> set to <see langword="false"/>.
    /// </summary>
    Task<TaqnyatResult<ServiceStatus>> GetStatusAsync(CancellationToken cancellationToken = default);
}
