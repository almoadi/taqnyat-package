using System.Text.Json.Serialization;

namespace Taqnyat.AspNetCore.Sms.Transport.Wire;

/// <summary>The body of <c>GET /system/status</c>.</summary>
internal sealed class StatusWireResponse
{
    [JsonPropertyName("status")]
    public StatusWireBody? Status { get; init; }
}

/// <summary>The nested <c>status</c> object.</summary>
internal sealed class StatusWireBody
{
    [JsonPropertyName("service")]
    public string? Service { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }
}
