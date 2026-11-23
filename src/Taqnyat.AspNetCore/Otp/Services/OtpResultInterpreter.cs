using System.Collections.ObjectModel;
using System.Globalization;

using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Otp.Configuration;
using Taqnyat.AspNetCore.Otp.Contracts;
using Taqnyat.AspNetCore.Otp.Transport;
using Taqnyat.AspNetCore.Otp.Transport.Errors;

namespace Taqnyat.AspNetCore.Otp.Services;

/// <summary>
/// Decides what a vendor result code means <i>for the operation that produced it</i>: code 13 is a conflict when
/// sending but "already verified" when checking; code 11 is a normal outcome of a check but nonsense after a send.
/// </summary>
internal sealed class OtpResultInterpreter(IOptionsMonitor<OtpOptions> options)
{
    public TaqnyatResult<string> ForSend(OtpApiResponse response)
    {
        if (response.Code == (int)OtpResultCode.CodeSent)
        {
            return TaqnyatResult<string>.Success(MessageFor(response));
        }

        return IsVerifyOnly(response.Code)
            ? TaqnyatResult<string>.Failure(Unexpected(response, "sending"))
            : TaqnyatResult<string>.Failure(ErrorFor(response));
    }

    public TaqnyatResult<VerifyOtpResult> ForVerify(OtpApiResponse response)
    {
        var status = (OtpResultCode)response.Code switch
        {
            OtpResultCode.Verified => OtpVerificationStatus.Verified,
            OtpResultCode.NumberActivated or OtpResultCode.AlreadyVerified => OtpVerificationStatus.AlreadyVerified,
            OtpResultCode.InvalidCode => OtpVerificationStatus.InvalidCode,
            OtpResultCode.AttemptsExhausted or OtpResultCode.TooManyAttempts => OtpVerificationStatus.AttemptsExhausted,
            _ => (OtpVerificationStatus?)null,
        };

        if (status is { } outcome)
        {
            return TaqnyatResult<VerifyOtpResult>.Success(new VerifyOtpResult(outcome, MessageFor(response)));
        }

        return response.Code is (int)OtpResultCode.CodeSent or (int)OtpResultCode.AlreadySent
            ? TaqnyatResult<VerifyOtpResult>.Failure(Unexpected(response, "checking"))
            : TaqnyatResult<VerifyOtpResult>.Failure(ErrorFor(response));
    }

    private static bool IsVerifyOnly(int code) =>
        code is (int)OtpResultCode.Verified or (int)OtpResultCode.InvalidCode or (int)OtpResultCode.AttemptsExhausted;

    private string MessageFor(OtpApiResponse response) =>
        Override(response.Code)
        ?? response.Message
        ?? (OtpResultCatalog.TryGet(response.Code, out var info) ? info.Message : string.Empty);

    private TaqnyatError ErrorFor(OtpApiResponse response)
    {
        var details = response.RetryAfter is { } wait
            ? new ReadOnlyDictionary<string, string>(new Dictionary<string, string>
            {
                ["retryAfterSeconds"] = ((int)Math.Ceiling(wait.TotalSeconds)).ToString(CultureInfo.InvariantCulture),
            })
            : ReadOnlyDictionary<string, string>.Empty;

        if (!OtpResultCatalog.TryGet(response.Code, out var info))
        {
            return new TaqnyatError(
                TaqnyatErrorKind.Unknown,
                Override(response.Code) ?? response.Message ?? string.Create(CultureInfo.InvariantCulture, $"Taqnyat returned an unrecognised OTP result code {response.Code}."))
            {
                VendorCode = response.Code,
                Details = details,
            };
        }

        return new TaqnyatError(info.ErrorKind, MessageFor(response))
        {
            VendorCode = response.Code,
            IsTransient = info.IsTransient,
            Details = details,
        };
    }

    private static TaqnyatError Unexpected(OtpApiResponse response, string operation) =>
        new(
            TaqnyatErrorKind.InvalidResponse,
            string.Create(CultureInfo.InvariantCulture, $"Taqnyat answered {operation} with result code {response.Code}, which does not belong to that operation."))
        {
            VendorCode = response.Code,
        };

    private string? Override(int code) => options.CurrentValue.ErrorMessages.TryGetValue(code, out var text) ? text : null;
}
