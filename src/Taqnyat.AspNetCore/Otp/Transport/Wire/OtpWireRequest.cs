using System.Text.Json.Serialization;

namespace Taqnyat.AspNetCore.Otp.Transport.Wire;

/// <summary>
/// The body of <c>POST /verify.php</c>. Generating a code and checking one share the shape; checking adds
/// <c>activeKey</c>. The bearer token travels here as <c>apiKey</c> (not in a header like the SMS API).
/// </summary>
internal sealed class OtpWireRequest
{
    [JsonPropertyName("apiKey")]
    public required string ApiKey { get; init; }

    [JsonPropertyName("numbers")]
    public required IReadOnlyList<string> Numbers { get; init; }

    [JsonPropertyName("method")]
    public required string Method { get; init; }

    [JsonPropertyName("sender")]
    public required string Sender { get; init; }

    [JsonPropertyName("lang")]
    public required string Language { get; init; }

    [JsonPropertyName("requestId")]
    public required string RequestId { get; init; }

    [JsonPropertyName("note")]
    public string? Note { get; init; }

    [JsonPropertyName("returnJson")]
    public int? ReturnJson { get; init; }

    [JsonPropertyName("activeKey")]
    public string? ActiveKey { get; init; }
}
