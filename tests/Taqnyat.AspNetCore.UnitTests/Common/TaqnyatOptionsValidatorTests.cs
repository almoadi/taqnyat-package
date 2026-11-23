using Taqnyat.AspNetCore.Common.Configuration;

namespace Taqnyat.AspNetCore.UnitTests.Common;

public class TaqnyatOptionsValidatorTests
{
    private readonly TaqnyatOptionsValidator _validator = new();

    private bool IsValid(Action<TaqnyatOptions>? change = null, string? expectedFailure = null)
    {
        var options = new TaqnyatOptions();
        change?.Invoke(options);
        var result = _validator.Validate(null, options);
        if (expectedFailure is not null)
        {
            result.Failed.ShouldBeTrue();
            result.FailureMessage.ShouldContain(expectedFailure);
        }

        return result.Succeeded;
    }

    [Fact]
    public void Defaults_are_valid() => IsValid().ShouldBeTrue();

    [Theory]
    [InlineData("")]
    [InlineData("not a url")]
    [InlineData("http://api.taqnyat.sa/")]
    [InlineData("ftp://api.taqnyat.sa/")]
    public void Rejects_insecure_or_malformed_base_url(string url) =>
        IsValid(o => o.BaseUrl = url, "BaseUrl").ShouldBeFalse();

    [Theory]
    [InlineData("http://localhost:5099/")]
    [InlineData("http://127.0.0.1:5099/")]
    public void Allows_http_for_loopback_only(string url) => IsValid(o => o.BaseUrl = url).ShouldBeTrue();

    [Theory]
    [InlineData(0)]
    [InlineData(601)]
    public void Rejects_out_of_range_timeout(int seconds) =>
        IsValid(o => o.Http.TimeoutSeconds = seconds, "TimeoutSeconds").ShouldBeFalse();

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void Rejects_out_of_range_retry_attempts(int attempts) =>
        IsValid(o => o.Http.Retry.MaxAttempts = attempts, "MaxAttempts").ShouldBeFalse();

    [Fact]
    public void Rejects_negative_retry_delay() =>
        IsValid(o => o.Http.Retry.BaseDelayMs = -1, "BaseDelayMs").ShouldBeFalse();

    [Theory]
    [InlineData("")]
    [InlineData("+966")]
    [InlineData("0966")]
    [InlineData("9660")]
    public void Rejects_invalid_country_code(string code) =>
        IsValid(o => o.Phone.DefaultCountryCode = code, "DefaultCountryCode").ShouldBeFalse();

    [Fact]
    public void Rejects_non_numeric_trunk_prefix() =>
        IsValid(o => o.Phone.TrunkPrefix = "x", "TrunkPrefix").ShouldBeFalse();

    [Fact]
    public void Rejects_inverted_digit_limits() =>
        IsValid(o => { o.Phone.MinDigits = 12; o.Phone.MaxDigits = 8; }, "MinDigits").ShouldBeFalse();

    [Fact]
    public void Reports_every_problem_at_once()
    {
        var options = new TaqnyatOptions { BaseUrl = "nope" };
        options.Http.TimeoutSeconds = 0;

        var result = _validator.Validate(null, options);

        result.Failures!.Count().ShouldBe(2);
    }

    [Fact]
    public void ToString_never_prints_the_token()
    {
        var text = new TaqnyatOptions { ApiToken = "super-secret" }.ToString();

        text.ShouldNotContain("super-secret");
        text.ShouldContain("<redacted>");
    }
}
