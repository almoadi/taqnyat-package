using System.Text.Json;
using System.Text.Json.Serialization;

namespace Taqnyat.AspNetCore.Sms.Transport.Wire;

/// <summary>
/// The 201 body of <c>POST /v1/messages</c>. Tolerant by design: <c>accepted</c>/<c>rejected</c> are documented as
/// strings like <c>"[966500000000,]"</c>, and scheduled responses report the cost as <c>balance</c>.
/// </summary>
internal sealed class SendMessageWireResponse
{
    [JsonPropertyName("statusCode")]
    public int? StatusCode { get; init; }

    [JsonPropertyName("messageId")]
    public long? MessageId { get; init; }

    [JsonPropertyName("cost")]
    public decimal? Cost { get; init; }

    [JsonPropertyName("balance")]
    public decimal? Balance { get; init; }

    [JsonPropertyName("currency")]
    public string? Currency { get; init; }

    [JsonPropertyName("totalCount")]
    public int? TotalCount { get; init; }

    [JsonPropertyName("msgLength")]
    public int? MessageLength { get; init; }

    [JsonPropertyName("accepted")]
    public JsonElement? Accepted { get; init; }

    [JsonPropertyName("rejected")]
    public JsonElement? Rejected { get; init; }
}
