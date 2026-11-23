namespace Taqnyat.AspNetCore.Sms.Contracts;

/// <summary>Confirmation that a scheduled SMS was removed.</summary>
/// <param name="Message">Taqnyat's confirmation text (for example "Deleted successfully").</param>
public sealed record CancelScheduledSmsResult(string Message);
