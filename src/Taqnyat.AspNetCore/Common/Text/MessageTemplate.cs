using System.Collections.ObjectModel;
using System.Text;
using System.Text.RegularExpressions;

namespace Taqnyat.AspNetCore.Common.Text;

/// <summary>
/// A vendor message with <c>{placeholders}</c> (for example <c>"Missing variable: {variableName}"</c>) that can
/// recognise real messages and extract the placeholder values.
/// </summary>
internal sealed partial class MessageTemplate
{
    private readonly Regex _pattern;

    public MessageTemplate(string template)
    {
        Template = template;

        var builder = new StringBuilder("^");
        var last = 0;
        foreach (Match placeholder in Placeholder().Matches(template))
        {
            builder.Append(Regex.Escape(VendorMessage.Collapse(template[last..placeholder.Index])));
            builder.Append("(?<").Append(placeholder.Groups[1].Value).Append(">.+?)");
            last = placeholder.Index + placeholder.Length;
        }

        builder.Append(Regex.Escape(VendorMessage.Collapse(template[last..]))).Append('$');
        _pattern = new Regex(
            builder.ToString(),
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase,
            TimeSpan.FromMilliseconds(250));
    }

    public string Template { get; }

    /// <summary>Whether <paramref name="message"/> is an instance of this template; fills the placeholder values.</summary>
    public bool TryMatch(string? message, out IReadOnlyDictionary<string, string> values)
    {
        var match = _pattern.Match(VendorMessage.Collapse(message));
        if (!match.Success)
        {
            values = ReadOnlyDictionary<string, string>.Empty;
            return false;
        }

        var extracted = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (Group group in match.Groups)
        {
            if (group.Success && !int.TryParse(group.Name, out _))
            {
                extracted[group.Name] = group.Value.Trim();
            }
        }

        values = new ReadOnlyDictionary<string, string>(extracted);
        return true;
    }

    [GeneratedRegex(@"\{(\w+)\}")]
    private static partial Regex Placeholder();
}
