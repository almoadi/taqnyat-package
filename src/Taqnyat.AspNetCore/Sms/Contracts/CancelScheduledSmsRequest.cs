namespace Taqnyat.AspNetCore.Sms.Contracts;

/// <summary>Removes a scheduled SMS from Taqnyat's queue.</summary>
/// <param name="DeleteId">The id given (or returned) when the message was scheduled.</param>
public sealed record CancelScheduledSmsRequest(long DeleteId);
