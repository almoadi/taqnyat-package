using Taqnyat.AspNetCore.Common.Text;

namespace Taqnyat.AspNetCore.UnitTests.Common;

public class VendorMessageTests
{
    [Theory]
    [InlineData("SMS-API not responding , please try again", "SMS-API not responding, please try again")]
    [InlineData("  Sender   Name  not active ", "sender name not active")]
    [InlineData("Your balance is 0", "YOUR BALANCE IS 0")]
    public void Treats_cosmetic_differences_as_equivalent(string left, string right) =>
        VendorMessage.AreEquivalent(left, right).ShouldBeTrue();

    [Fact]
    public void Different_messages_are_not_equivalent() =>
        VendorMessage.AreEquivalent("Your balance is 0", "Your balance is not enough").ShouldBeFalse();

    [Fact]
    public void Null_collapses_to_empty() => VendorMessage.Collapse(null).ShouldBeEmpty();
}

public class MessageTemplateTests
{
    [Fact]
    public void Extracts_placeholder_values()
    {
        var template = new MessageTemplate("Variable {variableName} exceeds maximum length: {maxLength}");

        template.TryMatch("Variable code exceeds maximum length: 8", out var values).ShouldBeTrue();

        values["variableName"].ShouldBe("code");
        values["maxLength"].ShouldBe("8");
    }

    [Fact]
    public void Matches_a_template_without_placeholders()
    {
        new MessageTemplate("Invalid variables format").TryMatch("invalid  variables format", out var values).ShouldBeTrue();
        values.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Missing variable code")]
    [InlineData("Something else entirely")]
    [InlineData("")]
    [InlineData(null)]
    public void Does_not_match_other_messages(string? message) =>
        new MessageTemplate("Missing variable: {variableName}").TryMatch(message, out _).ShouldBeFalse();

    [Fact]
    public void Is_not_fooled_by_regex_metacharacters_in_the_template()
    {
        var template = new MessageTemplate("Variables count does not match template. Expected: {count}");

        template.TryMatch("Variables count does not match template. Expected: 3", out var values).ShouldBeTrue();
        values["count"].ShouldBe("3");
        template.TryMatch("Variables count does not match templateX Expected: 3", out _).ShouldBeFalse();
    }
}
