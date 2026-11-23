using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Otp.Contracts;

namespace Taqnyat.AspNetCore.TestKit.Documented;

/// <summary>What a documented OTP result code must mean for an operation: a success, a business outcome or an error.</summary>
/// <param name="IsSuccess">The operation call succeeds.</param>
/// <param name="ErrorKind">The error kind when it does not.</param>
/// <param name="Transient">Whether the error is transient.</param>
/// <param name="Status">The verification status when it is a verify outcome.</param>
public sealed record OtpExpectation(bool IsSuccess, TaqnyatErrorKind? ErrorKind = null, bool Transient = false, OtpVerificationStatus? Status = null);

/// <summary>
/// The specification of how every documented OTP result code is interpreted by "send" and by "verify", kept in the
/// test kit so the library is compared against an independent statement of intent.
/// </summary>
public static class ExpectedOtpClassification
{
    private static readonly Dictionary<int, OtpExpectation> Send = new()
    {
        [0] = new(false, TaqnyatErrorKind.Network, true),
        [1] = new(false, TaqnyatErrorKind.Authentication),
        [3] = new(false, TaqnyatErrorKind.InvalidRecipient),
        [4] = new(false, TaqnyatErrorKind.InsufficientBalance),
        [5] = new(true),
        [6] = new(false, TaqnyatErrorKind.Unknown),
        [7] = new(false, TaqnyatErrorKind.RateLimited, true),
        [8] = new(false, TaqnyatErrorKind.RateLimited),
        [10] = new(false, TaqnyatErrorKind.InvalidResponse),
        [11] = new(false, TaqnyatErrorKind.InvalidResponse),
        [12] = new(false, TaqnyatErrorKind.InvalidResponse),
        [13] = new(false, TaqnyatErrorKind.Conflict),
        [19] = new(false, TaqnyatErrorKind.Conflict),
    };

    private static readonly Dictionary<int, OtpExpectation> Verify = new()
    {
        [0] = new(false, TaqnyatErrorKind.Network, true),
        [1] = new(false, TaqnyatErrorKind.Authentication),
        [3] = new(false, TaqnyatErrorKind.InvalidRecipient),
        [4] = new(false, TaqnyatErrorKind.InsufficientBalance),
        [5] = new(false, TaqnyatErrorKind.InvalidResponse),
        [6] = new(false, TaqnyatErrorKind.Unknown),
        [7] = new(false, TaqnyatErrorKind.InvalidResponse),
        [8] = new(true, Status: OtpVerificationStatus.AttemptsExhausted),
        [10] = new(true, Status: OtpVerificationStatus.Verified),
        [11] = new(true, Status: OtpVerificationStatus.InvalidCode),
        [12] = new(true, Status: OtpVerificationStatus.AttemptsExhausted),
        [13] = new(true, Status: OtpVerificationStatus.AlreadyVerified),
        [19] = new(true, Status: OtpVerificationStatus.AlreadyVerified),
    };

    public static OtpExpectation ForSend(int code) => Send[code];

    public static OtpExpectation ForVerify(int code) => Verify[code];

    public static IReadOnlyCollection<int> SendCodes => Send.Keys;

    public static IReadOnlyCollection<int> VerifyCodes => Verify.Keys;
}
