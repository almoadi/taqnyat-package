namespace Taqnyat.AspNetCore.Otp.Configuration;

/// <summary>Reads a comma-separated list of names from a setting.</summary>
internal static class NameList
{
    public static IReadOnlyList<string> Parse(string? commaSeparated) =>
        string.IsNullOrWhiteSpace(commaSeparated)
            ? []
            : [.. commaSeparated.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
}
