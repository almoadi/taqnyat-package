using Taqnyat.AspNetCore.Webhooks;

namespace Taqnyat.AspNetCore.UnitTests.Webhooks;

public class WebhookOptionsValidatorTests
{
    private static bool IsValid(Action<WebhookOptions>? change = null, string? expectedFailure = null)
    {
        var options = new WebhookOptions();
        change?.Invoke(options);
        var result = new WebhookOptionsValidator().Validate(null, options);
        if (expectedFailure is not null)
        {
            result.Failed.ShouldBeTrue();
            result.FailureMessage.ShouldContain(expectedFailure);
        }

        return result.Succeeded;
    }

    [Fact]
    public void Defaults_are_valid_and_the_endpoint_is_off() =>
        new WebhookOptions().Enabled.ShouldBeFalse();

    [Fact]
    public void The_disabled_defaults_validate() => IsValid().ShouldBeTrue();

    [Fact]
    public void Enabling_without_a_pass_phrase_is_refused() =>
        IsValid(o => o.Enabled = true, "Passphrase").ShouldBeFalse();

    [Fact]
    public void Enabling_with_a_pass_phrase_is_fine() =>
        IsValid(o => { o.Enabled = true; o.Passphrase = "phrase"; }).ShouldBeTrue();

    [Theory]
    [InlineData("")]
    [InlineData("no-leading-slash")]
    public void The_path_must_start_with_a_slash(string path) =>
        IsValid(o => o.Path = path, "Path").ShouldBeFalse();

    [Fact]
    public void The_body_limit_must_be_positive() =>
        IsValid(o => o.MaxBodyBytes = 0, "MaxBodyBytes").ShouldBeFalse();

    [Theory]
    [InlineData("203.0.113.0/24, 198.51.100.7", true)]
    [InlineData("", true)]
    [InlineData("203.0.113.0/99", false)]
    [InlineData("203.0.113.0/24, nope", false)]
    public void Allowed_ranges_must_be_valid_ips_or_cidrs(string ranges, bool valid) =>
        IsValid(o => o.AllowedIpRanges = ranges).ShouldBe(valid);

    [Fact]
    public void Property_name_lists_must_not_be_empty()
    {
        IsValid(o => o.MessageIdProperties = " , ", "MessageIdProperties").ShouldBeFalse();
        IsValid(o => o.StatusProperties = string.Empty, "StatusProperties").ShouldBeFalse();
        IsValid(o => o.RecipientProperties = string.Empty, "RecipientProperties").ShouldBeFalse();
    }

    [Fact]
    public void ToString_never_prints_the_pass_phrase() =>
        new WebhookOptions { Passphrase = "very-secret-phrase" }.ToString().ShouldNotContain("very-secret-phrase");
}
