using System.Text.Json.Serialization;

namespace Taqnyat.AspNetCore.Sms.Transport.Wire;

/// <summary>The body of <c>GET /v1/messages/senders</c>.</summary>
internal sealed class SendersWireResponse
{
    [JsonPropertyName("senders")]
    public IReadOnlyList<SenderWire>? Senders { get; init; }
}

/// <summary>One sender entry.</summary>
internal sealed class SenderWire
{
    [JsonPropertyName("senderName")]
    public string? SenderName { get; init; }

    [JsonPropertyName("status")]
    public string? Status { get; init; }

    [JsonPropertyName("destination")]
    public string? Destination { get; init; }
}
