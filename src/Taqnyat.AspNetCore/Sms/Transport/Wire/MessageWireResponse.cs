using System.Text.Json.Serialization;

namespace Taqnyat.AspNetCore.Sms.Transport.Wire;

/// <summary>Bodies that only carry a confirmation message (for example <c>"Deleted successfully"</c>).</summary>
internal sealed class MessageWireResponse
{
    [JsonPropertyName("message")]
    public string? Message { get; init; }
}
