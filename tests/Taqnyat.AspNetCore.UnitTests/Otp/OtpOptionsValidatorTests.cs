using Taqnyat.AspNetCore.Common.Configuration;
using Taqnyat.AspNetCore.Otp.Configuration;
using Taqnyat.AspNetCore.Otp.Contracts;
using Taqnyat.AspNetCore.TestKit.Support;

namespace Taqnyat.AspNetCore.UnitTests.Otp;

public class OtpOptionsValidatorTests
{
    private static bool IsValid(Action<OtpOptions>? change = null, string? sharedToken = "shared", string? expectedFailure = null)
    {
        var validator = new OtpOptionsValidator(new TestOptionsMonitor<TaqnyatOptions>(new TaqnyatOptions { ApiToken = sharedToken }));
        var options = new OtpOptions();
        change?.Invoke(options);
        var result = validator.Validate(null, options);
        if (expectedFailure is not null)
        {
            result.Failed.ShouldBeTrue();
            result.FailureMessage.ShouldContain(expectedFailure);
        }

        return result.Succeeded;
    }

    [Fact]
    public void Defaults_with_a_shared_token_are_valid() => IsValid().ShouldBeTrue();

    [Fact]
    public void A_feature_token_alone_is_enough() => IsValid(o => o.ApiToken = "otp-only", sharedToken: null).ShouldBeTrue();

    [Fact]
    public void Missing_token_fails_with_a_hint() =>
        IsValid(sharedToken: null, expectedFailure: "Taqnyat:Otp:ApiToken").ShouldBeFalse();

    [Theory]
    [InlineData("")]
    [InlineData("https://elsewhere.example/verify.php")]
    public void Rejects_a_non_relative_endpoint(string endpoint) =>
        IsValid(o => o.Endpoint = endpoint, expectedFailure: "Endpoint").ShouldBeFalse();

    [Fact]
    public void Rejects_a_blank_method() => IsValid(o => o.Method = " ", expectedFailure: "Method").ShouldBeFalse();

    [Fact]
    public void Rejects_an_undefined_language() =>
        IsValid(o => o.DefaultLanguage = (OtpLanguage)7, expectedFailure: "DefaultLanguage").ShouldBeFalse();

    [Theory]
    [InlineData("N", true)]
    [InlineData("D", true)]
    [InlineData("X", true)]
    [InlineData("Z", false)]
    [InlineData("", false)]
    public void Request_id_format_must_be_a_guid_format(string format, bool valid) =>
        IsValid(o => o.RequestIdFormat = format).ShouldBe(valid);

    [Theory]
    [InlineData("966", true)]
    [InlineData("", true)]
    [InlineData(null, true)]
    [InlineData("+966", false)]
    [InlineData("9a", false)]
    public void Required_prefix_is_digits_or_empty(string? prefix, bool valid) =>
        IsValid(o => o.RequiredNumberPrefix = prefix).ShouldBe(valid);

    [Fact]
    public void Response_property_lists_must_not_be_empty_or_blank()
    {
        IsValid(o => o.ResponseCodeProperties = string.Empty, expectedFailure: "ResponseCodeProperties").ShouldBeFalse();
        IsValid(o => o.ResponseMessageProperties = " , ", expectedFailure: "ResponseMessageProperties").ShouldBeFalse();
        IsValid(o => o.ResponseRetryAfterProperties = string.Empty, expectedFailure: "ResponseRetryAfterProperties").ShouldBeFalse();
    }

    [Fact]
    public void Rejects_blank_error_message_overrides() =>
        IsValid(o => o.ErrorMessages[11] = "", expectedFailure: "ErrorMessages:11").ShouldBeFalse();

    [Fact]
    public void ToString_never_prints_the_token() =>
        new OtpOptions { ApiToken = "secret-otp-token" }.ToString().ShouldNotContain("secret-otp-token");
}
