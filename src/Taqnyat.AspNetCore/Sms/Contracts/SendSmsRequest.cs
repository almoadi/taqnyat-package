namespace Taqnyat.AspNetCore.Sms.Contracts;

/// <summary>A plain-text SMS to one or more recipients.</summary>
public sealed record SendSmsRequest
{
    /// <summary>Destination numbers in any common format (<c>+9665…</c>, <c>05…</c>, <c>9665…</c>); they are normalised for you.</summary>
    public required IReadOnlyList<string> Recipients { get; init; }

    /// <summary>The message text.</summary>
    public required string Body { get; init; }

    /// <summary>A sender name registered on your Taqnyat account. Falls back to <c>Taqnyat:Sms:DefaultSender</c>.</summary>
    public string? Sender { get; init; }
}
