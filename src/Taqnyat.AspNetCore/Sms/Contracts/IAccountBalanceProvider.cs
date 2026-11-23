using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.Sms.Contracts;

/// <summary>Reads the account status and balance.</summary>
public interface IAccountBalanceProvider
{
    /// <summary>Gets the current balance.</summary>
    Task<TaqnyatResult<AccountBalance>> GetBalanceAsync(CancellationToken cancellationToken = default);
}
