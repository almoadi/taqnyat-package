using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;

using Microsoft.Extensions.Options;

namespace Taqnyat.AspNetCore.Webhooks;

/// <summary>
/// Turns a callback body into <see cref="DeliveryStatusUpdate"/>s. The payload is not documented, so JSON objects, JSON
/// arrays of objects and form-encoded bodies are all accepted, and every field is kept.
/// </summary>
internal sealed class DeliveryStatusParser(IOptionsMonitor<WebhookOptions> options, TimeProvider clock)
{
    public IReadOnlyList<DeliveryStatusUpdate> Parse(string body, string? contentType)
    {
        var receivedAt = clock.GetUtcNow();
        var fieldSets = IsJson(contentType, body) ? FromJson(body) : FromForm(body);

        if (fieldSets.Count == 0)
        {
            fieldSets = [new Dictionary<string, string>()];
        }

        var settings = options.CurrentValue;
        var idNames = PropertyNames.Parse(settings.MessageIdProperties);
        var statusNames = PropertyNames.Parse(settings.StatusProperties);
        var recipientNames = PropertyNames.Parse(settings.RecipientProperties);

        return
        [
            .. fieldSets.Select(fields => new DeliveryStatusUpdate(
                Find(fields, idNames),
                Find(fields, statusNames),
                Find(fields, recipientNames),
                new ReadOnlyDictionary<string, string>(fields),
                body,
                receivedAt)),
        ];
    }

    private static bool IsJson(string? contentType, string body) =>
        (contentType?.Contains("json", StringComparison.OrdinalIgnoreCase) ?? false)
        || body.AsSpan().TrimStart() is ['{', ..] or ['[', ..];

    private static string? Find(Dictionary<string, string> fields, IReadOnlyList<string> names)
    {
        foreach (var name in names)
        {
            var hit = fields.FirstOrDefault(f => string.Equals(f.Key, name, StringComparison.OrdinalIgnoreCase));
            if (hit.Key is not null && !string.IsNullOrWhiteSpace(hit.Value))
            {
                return hit.Value;
            }
        }

        return null;
    }

    private static List<Dictionary<string, string>> FromJson(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            return root.ValueKind switch
            {
                JsonValueKind.Object => [Flatten(root)],
                JsonValueKind.Array => [.. root.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Object).Select(Flatten)],
                _ => [],
            };
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static List<Dictionary<string, string>> FromForm(string body)
    {
        if (string.IsNullOrWhiteSpace(body) || !body.Contains('=', StringComparison.Ordinal))
        {
            return [];
        }

        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in body.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            fields[Uri.UnescapeDataString(parts[0].Replace('+', ' '))] =
                parts.Length > 1 ? Uri.UnescapeDataString(parts[1].Replace('+', ' ')) : string.Empty;
        }

        return [fields];
    }

    private static Dictionary<string, string> Flatten(JsonElement element)
    {
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var property in element.EnumerateObject())
        {
            fields[property.Name] = property.Value.ValueKind switch
            {
                JsonValueKind.String => property.Value.GetString() ?? string.Empty,
                JsonValueKind.Number => property.Value.GetRawText(),
                JsonValueKind.True => bool.TrueString.ToLower(CultureInfo.InvariantCulture),
                JsonValueKind.False => bool.FalseString.ToLower(CultureInfo.InvariantCulture),
                JsonValueKind.Null => string.Empty,
                _ => property.Value.GetRawText(),
            };
        }

        return fields;
    }
}
