using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Sms.Contracts;
using Taqnyat.AspNetCore.Sms.Transport;

namespace Taqnyat.AspNetCore.Sms.Services;

internal sealed class ServiceStatusProvider(ISmsApiClient api) : IServiceStatusProvider
{
    public Task<TaqnyatResult<ServiceStatus>> GetStatusAsync(CancellationToken cancellationToken = default) =>
        api.GetStatusAsync(cancellationToken);
}
