using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.Sms.Contracts;

/// <summary>Lists the sender names registered on the account.</summary>
public interface ISenderNameProvider
{
    /// <summary>Gets all sender names with their status and destination.</summary>
    Task<TaqnyatResult<IReadOnlyList<SenderInfo>>> GetSendersAsync(CancellationToken cancellationToken = default);
}
