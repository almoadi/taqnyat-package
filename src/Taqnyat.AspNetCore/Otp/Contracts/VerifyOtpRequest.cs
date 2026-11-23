namespace Taqnyat.AspNetCore.Otp.Contracts;

/// <summary>Checks the code a user typed against the one Taqnyat sent.</summary>
public sealed record VerifyOtpRequest
{
    /// <summary>The number the code was sent to (same number as when sending).</summary>
    public required string PhoneNumber { get; init; }

    /// <summary>The <see cref="SendOtpResult.RequestId"/> returned when the code was sent.</summary>
    public required string RequestId { get; init; }

    /// <summary>The code entered by the user.</summary>
    public required string Code { get; init; }

    /// <summary>Sender name; falls back to <c>Taqnyat:Otp:DefaultSender</c>.</summary>
    public string? Sender { get; init; }

    /// <summary>Message language; falls back to <c>Taqnyat:Otp:DefaultLanguage</c>.</summary>
    public OtpLanguage? Language { get; init; }
}
