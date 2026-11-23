using System.Collections.ObjectModel;

using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.Common.Validation;

/// <summary>
/// Collects human-readable problems. Used both by option validators (→ <see cref="ValidateOptionsResult"/>)
/// and by request validators (→ <see cref="TaqnyatError"/>), so rules are written the same way everywhere.
/// </summary>
internal sealed class ValidationErrors
{
    private readonly List<(string Field, string Message)> _items = [];

    public bool Any => _items.Count > 0;

    public ValidationErrors Add(string field, string message)
    {
        _items.Add((field, message));
        return this;
    }

    /// <summary>Adds the problem when <paramref name="isValid"/> is false.</summary>
    public ValidationErrors Require(bool isValid, string field, string message) =>
        isValid ? this : Add(field, message);

    public ValidateOptionsResult ToOptionsResult() =>
        Any
            ? ValidateOptionsResult.Fail(_items.Select(i => $"{i.Field}: {i.Message}"))
            : ValidateOptionsResult.Success;

    public TaqnyatError ToError(TaqnyatErrorKind kind = TaqnyatErrorKind.Validation)
    {
        var details = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (field, message) in _items)
        {
            details[details.ContainsKey(field) ? $"{field}#{details.Count}" : field] = message;
        }

        return new TaqnyatError(kind, string.Join(" ", _items.Select(i => $"{i.Field}: {i.Message}")))
        {
            Details = new ReadOnlyDictionary<string, string>(details),
        };
    }
}
