namespace Taqnyat.AspNetCore.Common.Auth;

/// <summary>
/// Answers one question: "which token should be used right now for this API?".
/// The default implementation reads configuration (with hot reload); replace it to fetch tokens from a vault
/// or to support multiple tenants.
/// </summary>
public interface IApiTokenProvider
{
    /// <summary>Returns the bearer token to use for <paramref name="api"/>.</summary>
    /// <exception cref="InvalidOperationException">No token is available.</exception>
    ValueTask<string> GetTokenAsync(TaqnyatApi api, CancellationToken cancellationToken = default);
}
