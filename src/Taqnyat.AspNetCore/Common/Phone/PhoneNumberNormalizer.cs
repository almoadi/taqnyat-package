using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;

using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Configuration;
using Taqnyat.AspNetCore.Common.Http;
using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.Common.Phone;

/// <summary>Default <see cref="IPhoneNumberNormalizer"/>, driven entirely by <see cref="PhoneOptions"/>.</summary>
internal sealed class PhoneNumberNormalizer(IOptionsMonitor<TaqnyatOptions> options) : IPhoneNumberNormalizer
{
    private const string InternationalDialPrefix = "00";

    public TaqnyatResult<string> Normalize(string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            return Reject("The phone number is empty.", phoneNumber);
        }

        var rules = options.CurrentValue.Phone;
        var digits = new StringBuilder(phoneNumber.Length);
        var hasPlus = false;

        foreach (var c in phoneNumber.Trim())
        {
            if (char.IsDigit(c))
            {
                // Accepts Arabic-Indic digits too, which are common in Saudi user input.
                digits.Append((char)('0' + (int)char.GetNumericValue(c)));
            }
            else if (c == '+' && digits.Length == 0 && !hasPlus)
            {
                hasPlus = true;
            }
            else if (c is ' ' or '-' or '(' or ')' or '.')
            {
                // visual separators are ignored
            }
            else
            {
                return Reject($"The phone number contains an unsupported character '{c}'.", phoneNumber);
            }
        }

        var number = digits.ToString();
        var isInternational = hasPlus;

        if (!isInternational && number.StartsWith(InternationalDialPrefix, StringComparison.Ordinal))
        {
            number = number[InternationalDialPrefix.Length..];
            isInternational = true;
        }

        if (!isInternational
            && rules.TrunkPrefix.Length > 0
            && number.StartsWith(rules.TrunkPrefix, StringComparison.Ordinal))
        {
            number = string.Concat(rules.DefaultCountryCode, number.AsSpan(rules.TrunkPrefix.Length));
        }

        if (number.Length < rules.MinDigits || number.Length > rules.MaxDigits)
        {
            return Reject(
                string.Create(CultureInfo.InvariantCulture, $"The phone number must have between {rules.MinDigits} and {rules.MaxDigits} digits."),
                phoneNumber);
        }

        return number[0] == '0'
            ? Reject("The phone number must start with a country code, not 0.", phoneNumber)
            : TaqnyatResult<string>.Success(number);
    }

    private static TaqnyatResult<string> Reject(string message, string? original) =>
        TaqnyatResult<string>.Failure(new TaqnyatError(TaqnyatErrorKind.InvalidRecipient, message)
        {
            Details = new ReadOnlyDictionary<string, string>(
                new Dictionary<string, string> { ["value"] = PhoneMasker.Mask(original) }),
        });
}
