using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.Otp.Transport.Errors;

/// <summary>One row of the OTP result table.</summary>
/// <param name="Code">The vendor code.</param>
/// <param name="ErrorKind">How the code is classified when it makes an operation fail.</param>
/// <param name="IsTransient">Whether repeating the call later may help.</param>
/// <param name="Message">The documented text.</param>
internal sealed record OtpResultInfo(OtpResultCode Code, TaqnyatErrorKind ErrorKind, bool IsTransient, string Message);

/// <summary>
/// The single source of truth for OTP result codes (transcribed from the "Results values" table of the Taqnyat docs).
/// Whether a code is a success, a business outcome or an error depends on the operation; that is decided by
/// <c>OtpResultInterpreter</c>, this table only holds the classification used when it is an error.
/// </summary>
internal static class OtpResultCatalog
{
    private static readonly OtpResultInfo[] Entries =
    [
        new(OtpResultCode.ConnectionFailed, TaqnyatErrorKind.Network, true, "Connection failed to Taqnyat server"),
        new(OtpResultCode.InvalidApiKey, TaqnyatErrorKind.Authentication, false, "invalid apiKey"),
        new(OtpResultCode.InvalidNumber, TaqnyatErrorKind.InvalidRecipient, false, "Mobile number is not specified or incorrect."),
        new(OtpResultCode.InsufficientBalance, TaqnyatErrorKind.InsufficientBalance, false, "Your balance is not enough."),
        new(OtpResultCode.CodeSent, TaqnyatErrorKind.Unknown, false, "Activation code sent successfully."),
        new(OtpResultCode.UnknownError, TaqnyatErrorKind.Unknown, false, "Unknown error Please contact technical support, this case holds more than one error such as: Sender name is not authorized or Your balance is 0."),
        new(OtpResultCode.AlreadySent, TaqnyatErrorKind.RateLimited, true, "The activation code has already been sent, you can re-send it in second, Get JSON result form more details"),
        new(OtpResultCode.TooManyAttempts, TaqnyatErrorKind.RateLimited, false, "You have exceeded the allowed number of attempts, change requestId to verify mobile number."),
        new(OtpResultCode.Verified, TaqnyatErrorKind.Unknown, false, "Activation process completed successfully."),
        new(OtpResultCode.InvalidCode, TaqnyatErrorKind.Validation, false, "Activation code is incorrect."),
        new(OtpResultCode.AttemptsExhausted, TaqnyatErrorKind.RateLimited, false, "Attempts to enter activation code have been exhausted."),
        new(OtpResultCode.NumberActivated, TaqnyatErrorKind.Conflict, false, "This number is activated."),
        new(OtpResultCode.AlreadyVerified, TaqnyatErrorKind.Conflict, false, "Mobile number is already verified"),
    ];

    private static readonly Dictionary<int, OtpResultInfo> ByCode = Entries.ToDictionary(e => (int)e.Code);

    public static IReadOnlyList<OtpResultInfo> All => Entries;

    public static bool TryGet(int code, out OtpResultInfo info) => ByCode.TryGetValue(code, out info!);
}
