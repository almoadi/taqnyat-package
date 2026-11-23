using System.Text.Json.Serialization;

namespace Taqnyat.AspNetCore.Sms.Transport.Wire;

/// <summary>
/// An error body such as <c>{"statusCode":400,"message":"…","errorCode":14}</c>. The documented samples show
/// <c>errorCode</c> only for template errors, so it is optional and the message is also used for classification.
/// </summary>
internal sealed class ErrorWireResponse
{
    [JsonPropertyName("statusCode")]
    public int? StatusCode { get; init; }

    [JsonPropertyName("message")]
    public string? Message { get; init; }

    [JsonPropertyName("errorCode")]
    public int? ErrorCode { get; init; }
}
