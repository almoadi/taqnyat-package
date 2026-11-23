using System.Text.Json.Serialization;

namespace Taqnyat.AspNetCore.Sms.Transport.Wire;

/// <summary>The 200 body of <c>GET /account/balance</c> (<c>balance</c> arrives as a string such as <c>"2044.000"</c>).</summary>
internal sealed class BalanceWireResponse
{
    [JsonPropertyName("accountStatus")]
    public string? AccountStatus { get; init; }

    [JsonPropertyName("accountExpiryDate")]
    public string? AccountExpiryDate { get; init; }

    [JsonPropertyName("balance")]
    public decimal? Balance { get; init; }

    [JsonPropertyName("currency")]
    public string? Currency { get; init; }
}
