using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Http;
using Taqnyat.AspNetCore.Common.Phone;
using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Otp.Configuration;

namespace Taqnyat.AspNetCore.Otp.Services;

/// <summary>Normalises the number and enforces the OTP API's own requirement (numbers start with 966 by default).</summary>
internal sealed class OtpPhonePreparer(IPhoneNumberNormalizer phones, IOptionsMonitor<OtpOptions> options)
{
    public TaqnyatResult<string> Prepare(string phoneNumber)
    {
        var normalized = phones.Normalize(phoneNumber);
        if (!normalized.IsSuccess)
        {
            return normalized;
        }

        var prefix = options.CurrentValue.RequiredNumberPrefix;
        return string.IsNullOrEmpty(prefix) || normalized.Value.StartsWith(prefix, StringComparison.Ordinal)
            ? normalized
            : TaqnyatResult<string>.Failure(new TaqnyatError(
                TaqnyatErrorKind.InvalidRecipient,
                $"The OTP service only accepts numbers that start with {prefix}.")
            {
                Details = new System.Collections.ObjectModel.ReadOnlyDictionary<string, string>(
                    new Dictionary<string, string> { ["value"] = PhoneMasker.Mask(normalized.Value) }),
            });
    }
}
