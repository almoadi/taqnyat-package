using System.Text.Json.Serialization;

namespace Taqnyat.AspNetCore.Sms.Transport.Wire;

/// <summary><c>POST /v1/messages</c> body for plain and scheduled messages.</summary>
internal sealed class SendMessageWireRequest
{
    [JsonPropertyName("recipients")]
    public required IReadOnlyList<string> Recipients { get; init; }

    [JsonPropertyName("body")]
    public string? Body { get; init; }

    [JsonPropertyName("sender")]
    public string? Sender { get; init; }

    [JsonPropertyName("scheduledDatetime")]
    public string? ScheduledDatetime { get; init; }

    [JsonPropertyName("deleteId")]
    public long? DeleteId { get; init; }
}
