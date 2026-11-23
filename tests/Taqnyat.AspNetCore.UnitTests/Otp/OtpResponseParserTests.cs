using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Otp.Configuration;
using Taqnyat.AspNetCore.Otp.Transport;
using Taqnyat.AspNetCore.TestKit.Support;

namespace Taqnyat.AspNetCore.UnitTests.Otp;

public class OtpResponseParserTests
{
    private static OtpResponseParser Create(Action<OtpOptions>? configure = null)
    {
        var options = new OtpOptions();
        configure?.Invoke(options);
        return new OtpResponseParser(new TestOptionsMonitor<OtpOptions>(options));
    }

    [Theory]
    [InlineData("5", 5)]
    [InlineData("  10  ", 10)]
    [InlineData("11\n", 11)]
    [InlineData("0", 0)]
    [InlineData("19", 19)]
    public void Parses_a_bare_result_code(string body, int code) =>
        Create().Parse(body).Value!.Code.ShouldBe(code);

    [Fact]
    public void Parses_a_code_followed_by_text()
    {
        var result = Create().Parse("5 - Activation code sent successfully.").Value!;

        result.Code.ShouldBe(5);
        result.Message.ShouldBe("Activation code sent successfully.");
    }

    [Theory]
    [InlineData("""{"code":5}""")]
    [InlineData("""{"Code":"5"}""")]
    [InlineData("""{"status":5}""")]
    [InlineData("""{"statusCode":5}""")]
    [InlineData("""{"result":5}""")]
    [InlineData("""{"resultCode":5.0}""")]
    [InlineData("""[{"code":5}]""")]
    [InlineData("""{"data":{"code":5}}""")]
    [InlineData("""{"status":"ok","code":5}""")]
    public void Finds_the_code_in_the_plausible_json_shapes(string body) =>
        Create().Parse(body).Value!.Code.ShouldBe(5);

    [Fact]
    public void Extracts_message_and_retry_delay_from_json()
    {
        var result = Create().Parse("""{"code":7,"message":"already sent","retryAfter":45}""").Value!;

        result.Code.ShouldBe(7);
        result.Message.ShouldBe("already sent");
        result.RetryAfter.ShouldBe(TimeSpan.FromSeconds(45));
    }

    [Fact]
    public void A_non_positive_retry_delay_is_ignored() =>
        Create().Parse("""{"code":7,"retryAfter":0}""").Value!.RetryAfter.ShouldBeNull();

    [Fact]
    public void Property_names_come_from_settings()
    {
        var parser = Create(o =>
        {
            o.ResponseCodeProperties = "responseCode";
            o.ResponseMessageProperties = "text";
            o.ResponseRetryAfterProperties = "wait";
        });

        var result = parser.Parse("""{"responseCode":7,"text":"hold on","wait":12,"code":999}""").Value!;

        result.Code.ShouldBe(7);
        result.Message.ShouldBe("hold on");
        result.RetryAfter.ShouldBe(TimeSpan.FromSeconds(12));
    }

    [Fact]
    public void Property_priority_follows_the_configured_order()
    {
        var parser = Create(o => o.ResponseCodeProperties = " status , code ");

        parser.Parse("""{"code":5,"status":10}""").Value!.Code.ShouldBe(10);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("<html>oops</html>")]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("""{"status":"success"}""")]
    [InlineData("""{"message":"no code here"}""")]
    [InlineData("{ not json")]
    [InlineData("12345")]
    public void Rejects_answers_without_a_result_code(string? body)
    {
        var result = Create().Parse(body);

        result.IsSuccess.ShouldBeFalse();
        result.Error!.Kind.ShouldBe(TaqnyatErrorKind.InvalidResponse);
    }
}

public class NameListTests
{
    [Theory]
    [InlineData("code,status", new[] { "code", "status" })]
    [InlineData(" code , status ,, ", new[] { "code", "status" })]
    [InlineData("single", new[] { "single" })]
    [InlineData("", new string[0])]
    [InlineData(" , ", new string[0])]
    [InlineData(null, new string[0])]
    public void Parses_comma_separated_names(string? input, string[] expected) =>
        Taqnyat.AspNetCore.Otp.Configuration.NameList.Parse(input).ShouldBe(expected);
}
