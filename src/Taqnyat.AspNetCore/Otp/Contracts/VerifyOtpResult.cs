namespace Taqnyat.AspNetCore.Otp.Contracts;

/// <summary>What happened to a code check. These are normal outcomes, not errors.</summary>
public enum OtpVerificationStatus
{
    /// <summary>The code is correct; the number is now verified.</summary>
    Verified,

    /// <summary>The number had already been verified (result codes 13 and 19).</summary>
    AlreadyVerified,

    /// <summary>The code is wrong; the user may try again.</summary>
    InvalidCode,

    /// <summary>No attempts are left; start again with a new request id (result codes 12 and 8).</summary>
    AttemptsExhausted,
}

/// <summary>The outcome of checking a code.</summary>
/// <param name="Status">What happened.</param>
/// <param name="Message">Taqnyat's description.</param>
public sealed record VerifyOtpResult(OtpVerificationStatus Status, string Message)
{
    /// <summary><see langword="true"/> when the number is verified (now or previously).</summary>
    public bool IsVerified => Status is OtpVerificationStatus.Verified or OtpVerificationStatus.AlreadyVerified;
}
