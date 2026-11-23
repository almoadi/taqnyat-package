namespace Taqnyat.AspNetCore.Sms.Contracts;

/// <summary>An SMS that Taqnyat should deliver at a later time.</summary>
public sealed record ScheduleSmsRequest
{
    /// <summary>Destination numbers in any common format; they are normalised for you.</summary>
    public required IReadOnlyList<string> Recipients { get; init; }

    /// <summary>The message text.</summary>
    public required string Body { get; init; }

    /// <summary>When to deliver. Converted to <c>Taqnyat:Sms:ScheduleTimeZone</c> before it is sent.</summary>
    public required DateTimeOffset ScheduledAt { get; init; }

    /// <summary>A sender name registered on your Taqnyat account. Falls back to <c>Taqnyat:Sms:DefaultSender</c>.</summary>
    public string? Sender { get; init; }

    /// <summary>The id used to cancel the message later. Generated when omitted; it is returned in the result.</summary>
    public long? DeleteId { get; init; }
}
