using System.Text.RegularExpressions;

namespace Taqnyat.AspNetCore.Common.Text;

/// <summary>Tolerant comparison of vendor messages, whose spacing and capitalisation are inconsistent.</summary>
internal static partial class VendorMessage
{
    /// <summary>Trims, collapses whitespace and removes the space before commas (<c>"a , b"</c> → <c>"a, b"</c>).</summary>
    public static string Collapse(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return string.Empty;
        }

        var collapsed = WhitespaceRun().Replace(message.Trim(), " ");
        return SpaceBeforeComma().Replace(collapsed, ",");
    }

    public static bool AreEquivalent(string? left, string? right) =>
        string.Equals(Collapse(left), Collapse(right), StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRun();

    [GeneratedRegex(@"\s+,")]
    private static partial Regex SpaceBeforeComma();
}
