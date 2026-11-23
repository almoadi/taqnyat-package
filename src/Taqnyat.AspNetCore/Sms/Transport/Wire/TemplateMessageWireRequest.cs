using System.Text.Json.Serialization;

namespace Taqnyat.AspNetCore.Sms.Transport.Wire;

/// <summary><c>POST /v1/messages</c> body for template messages.</summary>
internal sealed class TemplateMessageWireRequest
{
    [JsonPropertyName("recipients")]
    public required IReadOnlyList<string> Recipients { get; init; }

    [JsonPropertyName("templateName")]
    public required string TemplateName { get; init; }

    [JsonPropertyName("sender")]
    public string? Sender { get; init; }

    [JsonPropertyName("campaignName")]
    public string? CampaignName { get; init; }

    [JsonPropertyName("variables")]
    public IReadOnlyDictionary<string, string>? Variables { get; init; }
}
