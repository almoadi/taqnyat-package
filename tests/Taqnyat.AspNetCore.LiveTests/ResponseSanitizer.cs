using System.Text.RegularExpressions;

using Taqnyat.AspNetCore.Common.Http;

namespace Taqnyat.AspNetCore.LiveTests;

/// <summary>Removes secrets and phone numbers from recorded exchanges so they can be committed as fixtures.</summary>
internal static partial class ResponseSanitizer
{
    private const int MinSecretLength = 4;

    public static string Sanitize(string? text, IEnumerable<string?> secrets, IEnumerable<string?> phoneNumbers)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var result = text;
        foreach (var secret in secrets.Where(s => s is { Length: >= MinSecretLength }))
        {
            result = result.Replace(secret!, "<redacted>", StringComparison.Ordinal);
        }

        foreach (var number in phoneNumbers.Where(n => !string.IsNullOrWhiteSpace(n)))
        {
            result = result.Replace(number!, PhoneMasker.Mask(number), StringComparison.Ordinal);
        }

        return SaudiNumber().Replace(result, match => PhoneMasker.Mask(match.Value));
    }

    [GeneratedRegex(@"(?<!\d)966\d{9}(?!\d)")]
    private static partial Regex SaudiNumber();
}
