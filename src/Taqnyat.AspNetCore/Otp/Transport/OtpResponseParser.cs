using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Otp.Configuration;

namespace Taqnyat.AspNetCore.Otp.Transport;

/// <summary>
/// Reads Taqnyat's answer. Without <c>returnJson</c> it is a bare result code ("5"); with it, a JSON document whose
/// shape the documentation does not describe - so the property names to look at come from <see cref="OtpOptions"/>.
/// </summary>
internal sealed partial class OtpResponseParser(IOptionsMonitor<OtpOptions> options)
{
    private const int MaxNesting = 2;

    public TaqnyatResult<OtpApiResponse> Parse(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return Invalid("the response body was empty.");
        }

        var text = body.Trim();
        return text[0] is '{' or '[' ? ParseJson(text) : ParsePlain(text);
    }

    private static TaqnyatResult<OtpApiResponse> ParsePlain(string text)
    {
        var match = LeadingNumber().Match(text);
        if (!match.Success)
        {
            return Invalid("the response did not start with a result code.");
        }

        var code = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        var rest = text[match.Length..].Trim(' ', '-', ':', '\t', '\r', '\n');
        return TaqnyatResult<OtpApiResponse>.Success(new OtpApiResponse(code, rest.Length == 0 ? null : rest, RetryAfter: null));
    }

    private TaqnyatResult<OtpApiResponse> ParseJson(string text)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(text);
        }
        catch (JsonException)
        {
            return Invalid("the response was not valid JSON.");
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() > 0)
            {
                root = root[0];
            }

            if (root.ValueKind != JsonValueKind.Object)
            {
                return Invalid("the JSON response was not an object.");
            }

            var settings = options.CurrentValue;
            var codeNames = NameList.Parse(settings.ResponseCodeProperties);
            if (!TryFindNumber(root, codeNames, MaxNesting, out var code))
            {
                return Invalid($"no result code found in properties [{string.Join(", ", codeNames)}].");
            }

            var message = FindString(root, NameList.Parse(settings.ResponseMessageProperties), MaxNesting);
            TimeSpan? retryAfter = TryFindNumber(root, NameList.Parse(settings.ResponseRetryAfterProperties), MaxNesting, out var seconds) && seconds > 0
                ? TimeSpan.FromSeconds(seconds)
                : null;
            return TaqnyatResult<OtpApiResponse>.Success(new OtpApiResponse(code, message, retryAfter));
        }
    }

    private static bool TryFindNumber(JsonElement element, IReadOnlyList<string> names, int depth, out int value)
    {
        // This level first, in the configured priority order ...
        foreach (var name in names)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase) && AsInteger(property.Value, out value))
                {
                    return true;
                }
            }
        }

        // ... then inside nested objects (for example {"data":{"code":5}}).
        if (depth > 0)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.Object && TryFindNumber(property.Value, names, depth - 1, out value))
                {
                    return true;
                }
            }
        }

        value = 0;
        return false;
    }

    private static string? FindString(JsonElement element, IReadOnlyList<string> names, int depth)
    {
        foreach (var name in names)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)
                    && property.Value.ValueKind == JsonValueKind.String
                    && !string.IsNullOrWhiteSpace(property.Value.GetString()))
                {
                    return property.Value.GetString();
                }
            }
        }

        if (depth > 0)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.Object && FindString(property.Value, names, depth - 1) is { } nested)
                {
                    return nested;
                }
            }
        }

        return null;
    }

    private static bool AsInteger(JsonElement element, out int value)
    {
        value = 0;
        switch (element.ValueKind)
        {
            case JsonValueKind.Number when element.TryGetInt32(out value):
                return true;
            case JsonValueKind.Number when element.TryGetDouble(out var number) && number == Math.Floor(number) && Math.Abs(number) < int.MaxValue:
                value = (int)number;
                return true;
            case JsonValueKind.String:
                return int.TryParse(element.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
            default:
                return false;
        }
    }

    private static TaqnyatResult<OtpApiResponse> Invalid(string reason) =>
        TaqnyatResult<OtpApiResponse>.Failure(new TaqnyatError(TaqnyatErrorKind.InvalidResponse, $"Unexpected Taqnyat OTP response: {reason}"));

    [GeneratedRegex(@"^\s*(\d{1,4})(?!\d)")]
    private static partial Regex LeadingNumber();
}
