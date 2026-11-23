using System.Text.Json;

namespace Taqnyat.AspNetCore.Sms.Transport;

/// <summary>
/// Reads the <c>accepted</c>/<c>rejected</c> fields, which the docs show as a string (<c>"[9665…,]"</c>) but which
/// could equally be a JSON array.
/// </summary>
internal static class RecipientListParser
{
    private static readonly char[] ListDelimiters = [',', ';', ' '];
    private static readonly char[] ListDecoration = ['[', ']', '"', '\''];

    public static IReadOnlyList<string> Parse(JsonElement? element)
    {
        if (element is not { } value)
        {
            return [];
        }

        return value.ValueKind switch
        {
            JsonValueKind.String => ParseDelimited(value.GetString()),
            JsonValueKind.Array => [.. value.EnumerateArray().Select(ItemText).Where(t => t.Length > 0)],
            _ => [],
        };
    }

    private static string ItemText(JsonElement item) =>
        (item.ValueKind == JsonValueKind.String ? item.GetString() : item.GetRawText())?.Trim() ?? string.Empty;

    private static List<string> ParseDelimited(string? text) =>
        string.IsNullOrWhiteSpace(text)
            ? []
            : [.. text
                .Split(ListDelimiters, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(part => part.Trim(ListDecoration))
                .Where(part => part.Length > 0)];
}
