using System.Text.RegularExpressions;

using Taqnyat.AspNetCore.TestKit.Documented;

namespace Taqnyat.AspNetCore.UnitTests.Documentation;

/// <summary>Adding or removing a documented code without updating docs/status-and-error-codes.md fails the build.</summary>
public partial class StatusDocumentationTests
{
    private static readonly string Text = File.ReadAllText(RepositoryRoot.File("docs", "status-and-error-codes.md"));

    private static string Section(string heading)
    {
        var start = Text.IndexOf($"## {heading}", StringComparison.Ordinal);
        start.ShouldBeGreaterThanOrEqualTo(0, $"section '{heading}' is missing");
        var next = Text.IndexOf("\n## ", start + 3, StringComparison.Ordinal);
        return next < 0 ? Text[start..] : Text[start..next];
    }

    private static HashSet<int> RowCodes(string section) =>
        [.. FirstColumnNumber().Matches(section).Select(m => int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture))];

    [Fact]
    public void Every_documented_sms_error_code_has_a_row() =>
        RowCodes(Section("SMS error codes")).Order().ShouldBe(DocumentedSmsErrors.Codes.Order());

    [Fact]
    public void Every_documented_otp_result_code_has_a_row() =>
        RowCodes(Section("OTP result codes")).Order().ShouldBe(DocumentedOtpResults.Codes.Order());

    [Theory]
    [InlineData("200")]
    [InlineData("201")]
    [InlineData("400")]
    [InlineData("401")]
    [InlineData("405")]
    [InlineData("422")]
    [InlineData("403")]
    [InlineData("404")]
    [InlineData("408")]
    [InlineData("429")]
    [InlineData("5xx")]
    public void Every_http_status_is_listed(string status) =>
        Section("HTTP statuses").ShouldContain($"| {status} ");

    [GeneratedRegex(@"^\|\s*(\d+)\s*\|", RegexOptions.Multiline)]
    private static partial Regex FirstColumnNumber();
}
