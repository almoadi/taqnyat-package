using System.Text.Json;

using Taqnyat.AspNetCore.Sms.Transport;

namespace Taqnyat.AspNetCore.UnitTests.Sms;

public class RecipientListParserTests
{
    private static IReadOnlyList<string> Parse(string json) =>
        RecipientListParser.Parse(JsonDocument.Parse(json).RootElement.Clone());

    [Theory]
    [InlineData("\"[966500000000,]\"", new[] { "966500000000" })]
    [InlineData("\"[966500000000,966500000001,]\"", new[] { "966500000000", "966500000001" })]
    [InlineData("\"[966500000000, 966500000001]\"", new[] { "966500000000", "966500000001" })]
    [InlineData("\"966500000000,966500000001\"", new[] { "966500000000", "966500000001" })]
    [InlineData("\"[]\"", new string[0])]
    [InlineData("\"\"", new string[0])]
    [InlineData("[\"966500000000\",\"966500000001\"]", new[] { "966500000000", "966500000001" })]
    [InlineData("[966500000000]", new[] { "966500000000" })]
    [InlineData("[]", new string[0])]
    [InlineData("null", new string[0])]
    [InlineData("123", new string[0])]
    public void Parses_every_shape(string json, string[] expected) => Parse(json).ShouldBe(expected);

    [Fact]
    public void Missing_field_is_an_empty_list() => RecipientListParser.Parse(null).ShouldBeEmpty();
}
