using System.Globalization;

namespace Taqnyat.AspNetCore.Common.Validation;

/// <summary>Reusable rules for option validators, so each validator only states <i>what</i> must hold.</summary>
internal static class OptionRules
{
    /// <summary>Absolute https URL, or http when it targets the loopback interface (local fakes and tests).</summary>
    public static bool IsSecureOrLoopbackUrl(string? value, out Uri? uri)
    {
        uri = null;
        if (!Uri.TryCreate(value, UriKind.Absolute, out var parsed))
        {
            return false;
        }

        var allowed = parsed.Scheme == Uri.UriSchemeHttps
            || (parsed.Scheme == Uri.UriSchemeHttp && parsed.IsLoopback);
        if (allowed)
        {
            uri = parsed;
        }

        return allowed;
    }

    /// <summary>A relative request path such as <c>v1/messages</c> (no scheme, not rooted at a host).</summary>
    public static bool IsRelativePath(string? value) =>
        !string.IsNullOrWhiteSpace(value) && !Uri.TryCreate(value, UriKind.Absolute, out _);

    /// <summary>Digits only (no sign, no separators).</summary>
    public static bool IsDigitsOnly(string? value) =>
        !string.IsNullOrEmpty(value) && value.All(char.IsAsciiDigit);

    /// <summary>Whether <paramref name="format"/> is a usable custom date/time format.</summary>
    public static bool IsValidDateTimeFormat(string? format)
    {
        if (string.IsNullOrWhiteSpace(format))
        {
            return false;
        }

        try
        {
            var sample = new DateTime(2024, 12, 31, 23, 59, 58, DateTimeKind.Unspecified);
            return sample.ToString(format, CultureInfo.InvariantCulture).Length > 0;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
