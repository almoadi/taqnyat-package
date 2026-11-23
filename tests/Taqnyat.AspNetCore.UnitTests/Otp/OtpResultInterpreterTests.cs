using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Otp.Configuration;
using Taqnyat.AspNetCore.Otp.Services;
using Taqnyat.AspNetCore.Otp.Transport;
using Taqnyat.AspNetCore.TestKit.Documented;
using Taqnyat.AspNetCore.TestKit.Support;

namespace Taqnyat.AspNetCore.UnitTests.Otp;

public class OtpResultInterpreterTests
{
    private static OtpResultInterpreter Create(Action<OtpOptions>? configure = null)
    {
        var options = new OtpOptions();
        configure?.Invoke(options);
        return new OtpResultInterpreter(new TestOptionsMonitor<OtpOptions>(options));
    }

    public static TheoryData<int> Codes() => [.. DocumentedOtpResults.Codes];

    [Theory]
    [MemberData(nameof(Codes))]
    public void Send_interprets_every_documented_code_as_specified(int code)
    {
        var expected = ExpectedOtpClassification.ForSend(code);

        var result = Create().ForSend(new OtpApiResponse(code, "text from vendor", null));

        result.IsSuccess.ShouldBe(expected.IsSuccess);
        if (!expected.IsSuccess)
        {
            result.Error!.Kind.ShouldBe(expected.ErrorKind!.Value);
            result.Error.IsTransient.ShouldBe(expected.Transient);
            result.Error.VendorCode.ShouldBe(code);
            if (expected.ErrorKind != TaqnyatErrorKind.InvalidResponse)
            {
                result.Error.Message.ShouldBe("text from vendor");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Codes))]
    public void Verify_interprets_every_documented_code_as_specified(int code)
    {
        var expected = ExpectedOtpClassification.ForVerify(code);

        var result = Create().ForVerify(new OtpApiResponse(code, "text from vendor", null));

        result.IsSuccess.ShouldBe(expected.IsSuccess);
        if (expected.IsSuccess)
        {
            result.Value!.Status.ShouldBe(expected.Status!.Value);
            result.Value.Message.ShouldBe("text from vendor");
        }
        else
        {
            result.Error!.Kind.ShouldBe(expected.ErrorKind!.Value);
            result.Error.IsTransient.ShouldBe(expected.Transient);
            result.Error.VendorCode.ShouldBe(code);
        }
    }

    [Fact]
    public void Falls_back_to_the_documented_text_when_the_vendor_sends_none()
    {
        Create().ForSend(new OtpApiResponse(5, null, null)).Value.ShouldBe("Activation code sent successfully.");
        Create().ForVerify(new OtpApiResponse(11, null, null)).Value!.Message.ShouldBe("Activation code is incorrect.");
        Create().ForSend(new OtpApiResponse(1, null, null)).Error!.Message.ShouldBe("invalid apiKey");
    }

    [Fact]
    public void Verified_and_already_verified_both_count_as_verified()
    {
        Create().ForVerify(new OtpApiResponse(10, null, null)).Value!.IsVerified.ShouldBeTrue();
        Create().ForVerify(new OtpApiResponse(19, null, null)).Value!.IsVerified.ShouldBeTrue();
        Create().ForVerify(new OtpApiResponse(13, null, null)).Value!.IsVerified.ShouldBeTrue();
        Create().ForVerify(new OtpApiResponse(11, null, null)).Value!.IsVerified.ShouldBeFalse();
        Create().ForVerify(new OtpApiResponse(12, null, null)).Value!.IsVerified.ShouldBeFalse();
    }

    [Fact]
    public void Already_sent_carries_the_wait_time_in_the_details()
    {
        var error = Create().ForSend(new OtpApiResponse(7, null, TimeSpan.FromSeconds(44.2))).Error!;

        error.Kind.ShouldBe(TaqnyatErrorKind.RateLimited);
        error.IsTransient.ShouldBeTrue();
        error.Details["retryAfterSeconds"].ShouldBe("45");
    }

    [Fact]
    public void Unknown_codes_are_preserved_in_both_directions()
    {
        var send = Create().ForSend(new OtpApiResponse(42, "brand new", null)).Error!;
        var verify = Create().ForVerify(new OtpApiResponse(42, null, null)).Error!;

        send.Kind.ShouldBe(TaqnyatErrorKind.Unknown);
        send.VendorCode.ShouldBe(42);
        send.Message.ShouldBe("brand new");
        verify.Kind.ShouldBe(TaqnyatErrorKind.Unknown);
        verify.Message.ShouldContain("42");
    }

    [Fact]
    public void Configured_messages_override_the_vendor_text_for_outcomes_and_errors()
    {
        var interpreter = Create(o =>
        {
            o.ErrorMessages[11] = "الرمز غير صحيح";
            o.ErrorMessages[1] = "bad key";
        });

        interpreter.ForVerify(new OtpApiResponse(11, "Activation code is incorrect.", null)).Value!.Message.ShouldBe("الرمز غير صحيح");
        interpreter.ForSend(new OtpApiResponse(1, "invalid apiKey", null)).Error!.Message.ShouldBe("bad key");
    }
}
