using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Sms.Contracts;
using Taqnyat.AspNetCore.Sms.Transport;

namespace Taqnyat.AspNetCore.Sms.Services;

internal sealed class SenderNameProvider(ISmsApiClient api) : ISenderNameProvider
{
    public Task<TaqnyatResult<IReadOnlyList<SenderInfo>>> GetSendersAsync(CancellationToken cancellationToken = default) =>
        api.GetSendersAsync(cancellationToken);
}
