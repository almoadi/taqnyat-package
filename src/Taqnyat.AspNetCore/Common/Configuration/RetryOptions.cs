namespace Taqnyat.AspNetCore.Common.Configuration;

/// <summary>
/// Retry policy for <b>idempotent</b> calls only (balance, senders, status). Sending an SMS or an OTP is never
/// retried automatically because Taqnyat offers no idempotency key and a retry could double-send and double-bill.
/// </summary>
public sealed class RetryOptions
{
    /// <summary>Turns the retry policy on or off.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Total attempts including the first one.</summary>
    public int MaxAttempts { get; set; } = 3;

    /// <summary>Base delay of the exponential back-off, in milliseconds.</summary>
    public int BaseDelayMs { get; set; } = 500;
}
