namespace Taqnyat.AspNetCore.Sms.Contracts;

/// <summary>An SMS rendered from a pre-approved Taqnyat template.</summary>
public sealed record SendTemplateSmsRequest
{
    /// <summary>Destination numbers in any common format; they are normalised for you.</summary>
    public required IReadOnlyList<string> Recipients { get; init; }

    /// <summary>The name of the template defined in your Taqnyat account.</summary>
    public required string TemplateName { get; init; }

    /// <summary>A sender name registered on your Taqnyat account. Falls back to <c>Taqnyat:Sms:DefaultSender</c>.</summary>
    public string? Sender { get; init; }

    /// <summary>Optional campaign label.</summary>
    public string? CampaignName { get; init; }

    /// <summary>Template variable values, for example <c>{ ["code"] = "1234" }</c>.</summary>
    public IReadOnlyDictionary<string, string>? Variables { get; init; }
}
