namespace Taqnyat.AspNetCore.Sms.Contracts;

/// <summary>The outcome of scheduling an SMS.</summary>
/// <param name="Message">Taqnyat's acceptance details.</param>
/// <param name="DeleteId">The id to pass to <see cref="ISmsScheduler.CancelAsync"/> to cancel the message.</param>
public sealed record ScheduleSmsResult(SendSmsResult Message, long DeleteId);
