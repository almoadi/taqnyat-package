using System.Collections.ObjectModel;
using System.Globalization;

using Taqnyat.AspNetCore.Common.Phone;
using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.Sms.Services;

/// <summary>Turns user-entered recipients into Taqnyat's format: normalised, de-duplicated, order preserved.</summary>
internal sealed class SmsRequestNormalizer(IPhoneNumberNormalizer phones)
{
    public TaqnyatResult<IReadOnlyList<string>> NormalizeRecipients(IReadOnlyList<string> recipients)
    {
        var normalized = new List<string>(recipients.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var problems = new Dictionary<string, string>(StringComparer.Ordinal);

        for (var i = 0; i < recipients.Count; i++)
        {
            var result = phones.Normalize(recipients[i]);
            if (!result.IsSuccess)
            {
                problems[string.Create(CultureInfo.InvariantCulture, $"recipients[{i}]")] =
                    $"{result.Error.Message} ({result.Error.Details.GetValueOrDefault("value", string.Empty)})";
            }
            else if (seen.Add(result.Value))
            {
                normalized.Add(result.Value);
            }
        }

        return problems.Count == 0
            ? TaqnyatResult<IReadOnlyList<string>>.Success(normalized)
            : TaqnyatResult<IReadOnlyList<string>>.Failure(new TaqnyatError(
                TaqnyatErrorKind.InvalidRecipient,
                string.Create(CultureInfo.InvariantCulture, $"{problems.Count} recipient(s) are not valid phone numbers."))
            {
                Details = new ReadOnlyDictionary<string, string>(problems),
            });
    }
}
