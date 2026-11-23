using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Sms.Contracts;
using Taqnyat.AspNetCore.Sms.Transport;

namespace Taqnyat.AspNetCore.Sms.Services;

internal sealed class AccountBalanceProvider(ISmsApiClient api) : IAccountBalanceProvider
{
    public Task<TaqnyatResult<AccountBalance>> GetBalanceAsync(CancellationToken cancellationToken = default) =>
        api.GetBalanceAsync(cancellationToken);
}
