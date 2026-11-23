namespace Taqnyat.AspNetCore.Otp.Contracts;

/// <summary>Asks Taqnyat to generate a verification code and SMS it to a number.</summary>
public sealed record SendOtpRequest
{
    /// <summary>The number to verify, in any common format (<c>05…</c>, <c>+9665…</c>, <c>9665…</c>).</summary>
    public required string PhoneNumber { get; init; }

    /// <summary>Sender name; falls back to <c>Taqnyat:Otp:DefaultSender</c>.</summary>
    public string? Sender { get; init; }

    /// <summary>Message language; falls back to <c>Taqnyat:Otp:DefaultLanguage</c>.</summary>
    public OtpLanguage? Language { get; init; }

    /// <summary>
    /// Identifies this verification attempt; it must be passed again when checking the code. Generated when omitted
    /// and returned in the result.
    /// </summary>
    public string? RequestId { get; init; }

    /// <summary>Text appended to the message.</summary>
    public string? Note { get; init; }
}
