using System.Text.Json.Serialization;

namespace Taqnyat.AspNetCore.Sms.Transport.Wire;

/// <summary><c>DELETE /v1/messages</c> body.</summary>
internal sealed class CancelWireRequest
{
    [JsonPropertyName("deleteId")]
    public required long DeleteId { get; init; }
}
