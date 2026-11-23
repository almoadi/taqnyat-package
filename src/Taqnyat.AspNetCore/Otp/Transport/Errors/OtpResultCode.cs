namespace Taqnyat.AspNetCore.Otp.Transport.Errors;

/// <summary>
/// Every code in the "Results values" table of the Taqnyat Verify documentation.
/// The numeric value is the code Taqnyat returns.
/// </summary>
public enum OtpResultCode
{
    /// <summary>0 — Connection failed to Taqnyat server.</summary>
    ConnectionFailed = 0,

    /// <summary>1 — Invalid apiKey.</summary>
    InvalidApiKey = 1,

    /// <summary>3 — Mobile number is not specified or incorrect.</summary>
    InvalidNumber = 3,

    /// <summary>4 — Your balance is not enough.</summary>
    InsufficientBalance = 4,

    /// <summary>5 — Activation code sent successfully.</summary>
    CodeSent = 5,

    /// <summary>6 — Unknown error (for example: sender name not authorised, or balance is 0).</summary>
    UnknownError = 6,

    /// <summary>7 — The activation code has already been sent; it can be re-sent after some seconds.</summary>
    AlreadySent = 7,

    /// <summary>8 — Allowed number of attempts exceeded; use a new request id.</summary>
    TooManyAttempts = 8,

    /// <summary>10 — Activation process completed successfully.</summary>
    Verified = 10,

    /// <summary>11 — Activation code is incorrect.</summary>
    InvalidCode = 11,

    /// <summary>12 — Attempts to enter the activation code have been exhausted.</summary>
    AttemptsExhausted = 12,

    /// <summary>13 — This number is activated.</summary>
    NumberActivated = 13,

    /// <summary>19 — Mobile number is already verified.</summary>
    AlreadyVerified = 19,
}
