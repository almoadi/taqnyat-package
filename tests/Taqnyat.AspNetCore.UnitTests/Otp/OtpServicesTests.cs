using Taqnyat.AspNetCore.Common.Configuration;
using Taqnyat.AspNetCore.Common.Phone;
using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Otp.Configuration;
using Taqnyat.AspNetCore.Otp.Contracts;
using Taqnyat.AspNetCore.Otp.Services;
using Taqnyat.AspNetCore.Otp.Transport;
using Taqnyat.AspNetCore.TestKit.Support;

namespace Taqnyat.AspNetCore.UnitTests.Otp;

public class OtpServicesTests
{
    private readonly OtpOptions _options = new() { DefaultSender = "Taqnyat" };
    private readonly IOtpApiClient _api = Substitute.For<IOtpApiClient>();
    private readonly IOtpRequestIdGenerator _ids = Substitute.For<IOtpRequestIdGenerator>();
    private readonly OtpSender _sender;
    private readonly OtpVerifier _verifier;

    public OtpServicesTests()
    {
        var monitor = new TestOptionsMonitor<OtpOptions>(_options);
        var rules = new OtpRules(monitor);
        var phones = new OtpPhonePreparer(new PhoneNumberNormalizer(new TestOptionsMonitor<TaqnyatOptions>(new TaqnyatOptions())), monitor);
        var interpreter = new OtpResultInterpreter(monitor);

        _sender = new OtpSender(new SendOtpRequestValidator(rules), phones, rules, _ids, _api, interpreter);
        _verifier = new OtpVerifier(new VerifyOtpRequestValidator(rules), phones, rules, _api, interpreter);

        _ids.NextId().Returns("generated-id");
        _api.SendCodeAsync(Arg.Any<OtpSendCommand>(), Arg.Any<CancellationToken>())
            .Returns(TaqnyatResult<OtpApiResponse>.Success(new OtpApiResponse(5, "sent", null)));
        _api.CheckCodeAsync(Arg.Any<OtpCheckCommand>(), Arg.Any<CancellationToken>())
            .Returns(TaqnyatResult<OtpApiResponse>.Success(new OtpApiResponse(10, "ok", null)));
    }

    [Fact]
    public async Task Send_normalises_the_number_applies_defaults_and_returns_the_generated_request_id()
    {
        var result = await _sender.SendAsync(new SendOtpRequest { PhoneNumber = "0500000000", Note = "note" });

        result.IsSuccess.ShouldBeTrue();
        result.Value.RequestId.ShouldBe("generated-id");
        result.Value.Message.ShouldBe("sent");
        await _api.Received(1).SendCodeAsync(
            Arg.Is<OtpSendCommand>(c =>
                c.PhoneNumber == "966500000000" && c.Sender == "Taqnyat" && c.Language == OtpLanguage.Arabic
                && c.RequestId == "generated-id" && c.Note == "note"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Send_keeps_the_callers_request_id_language_and_sender()
    {
        var result = await _sender.SendAsync(new SendOtpRequest
        {
            PhoneNumber = "+966500000000",
            RequestId = "login-42",
            Language = OtpLanguage.English,
            Sender = "Mine",
        });

        result.Value!.RequestId.ShouldBe("login-42");
        _ids.DidNotReceive().NextId();
        await _api.Received(1).SendCodeAsync(
            Arg.Is<OtpSendCommand>(c => c.RequestId == "login-42" && c.Language == OtpLanguage.English && c.Sender == "Mine"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Default_language_comes_from_settings()
    {
        _options.DefaultLanguage = OtpLanguage.English;

        await _sender.SendAsync(new SendOtpRequest { PhoneNumber = "0500000000" });

        await _api.Received(1).SendCodeAsync(Arg.Is<OtpSendCommand>(c => c.Language == OtpLanguage.English), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Send_translates_vendor_error_codes()
    {
        _api.SendCodeAsync(Arg.Any<OtpSendCommand>(), Arg.Any<CancellationToken>())
            .Returns(TaqnyatResult<OtpApiResponse>.Success(new OtpApiResponse(7, null, TimeSpan.FromSeconds(30))));

        var result = await _sender.SendAsync(new SendOtpRequest { PhoneNumber = "0500000000" });

        result.Error!.Kind.ShouldBe(TaqnyatErrorKind.RateLimited);
        result.Error.Details["retryAfterSeconds"].ShouldBe("30");
    }

    [Fact]
    public async Task Send_passes_transport_failures_through()
    {
        var failure = new TaqnyatError(TaqnyatErrorKind.Timeout, "timed out") { IsTransient = true };
        _api.SendCodeAsync(Arg.Any<OtpSendCommand>(), Arg.Any<CancellationToken>()).Returns(TaqnyatResult<OtpApiResponse>.Failure(failure));

        (await _sender.SendAsync(new SendOtpRequest { PhoneNumber = "0500000000" })).Error.ShouldBeSameAs(failure);
    }

    [Fact]
    public async Task Send_rejects_invalid_input_without_calling_the_api()
    {
        _options.DefaultSender = null;

        var blank = await _sender.SendAsync(new SendOtpRequest { PhoneNumber = " ", RequestId = "has space" });

        blank.Error!.Kind.ShouldBe(TaqnyatErrorKind.Validation);
        blank.Error.Details.Keys.Order().ShouldBe(["phoneNumber", "requestId", "sender"]);
        await _api.DidNotReceiveWithAnyArgs().SendCodeAsync(default!, default);
    }

    [Fact]
    public async Task Numbers_outside_the_required_prefix_are_rejected_locally_by_default()
    {
        var result = await _sender.SendAsync(new SendOtpRequest { PhoneNumber = "447700900123" });

        result.Error!.Kind.ShouldBe(TaqnyatErrorKind.InvalidRecipient);
        result.Error.Message.ShouldContain("966");
        await _api.DidNotReceiveWithAnyArgs().SendCodeAsync(default!, default);
    }

    [Fact]
    public async Task The_prefix_rule_can_be_switched_off()
    {
        _options.RequiredNumberPrefix = null;

        (await _sender.SendAsync(new SendOtpRequest { PhoneNumber = "447700900123" })).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task Verify_normalises_and_trims_and_reports_the_outcome()
    {
        var result = await _verifier.VerifyAsync(new VerifyOtpRequest { PhoneNumber = "0500000000", RequestId = " req ", Code = " 1234 " });

        result.Value!.Status.ShouldBe(OtpVerificationStatus.Verified);
        await _api.Received(1).CheckCodeAsync(
            Arg.Is<OtpCheckCommand>(c => c.PhoneNumber == "966500000000" && c.RequestId == "req" && c.Code == "1234" && c.Sender == "Taqnyat"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_wrong_code_is_a_successful_call_with_an_invalid_code_status()
    {
        _api.CheckCodeAsync(Arg.Any<OtpCheckCommand>(), Arg.Any<CancellationToken>())
            .Returns(TaqnyatResult<OtpApiResponse>.Success(new OtpApiResponse(11, null, null)));

        var result = await _verifier.VerifyAsync(new VerifyOtpRequest { PhoneNumber = "0500000000", RequestId = "r", Code = "0000" });

        result.IsSuccess.ShouldBeTrue();
        result.Value.Status.ShouldBe(OtpVerificationStatus.InvalidCode);
        result.Value.IsVerified.ShouldBeFalse();
    }

    [Fact]
    public async Task Verify_validates_request_id_and_code()
    {
        var result = await _verifier.VerifyAsync(new VerifyOtpRequest { PhoneNumber = "0500000000", RequestId = " ", Code = "12 34" });

        result.Error!.Details.Keys.Order().ShouldBe(["code", "requestId"]);
        await _api.DidNotReceiveWithAnyArgs().CheckCodeAsync(default!, default);
    }

    [Fact]
    public async Task Null_requests_are_programmer_errors()
    {
        await Should.ThrowAsync<ArgumentNullException>(() => _sender.SendAsync(null!));
        await Should.ThrowAsync<ArgumentNullException>(() => _verifier.VerifyAsync(null!));
    }
}

public class GuidOtpRequestIdGeneratorTests
{
    [Theory]
    [InlineData("N", 32)]
    [InlineData("D", 36)]
    [InlineData("B", 38)]
    public void Honours_the_configured_format(string format, int length)
    {
        var generator = new GuidOtpRequestIdGenerator(new TestOptionsMonitor<OtpOptions>(new OtpOptions { RequestIdFormat = format }));

        generator.NextId().Length.ShouldBe(length);
        generator.NextId().ShouldNotBe(generator.NextId());
    }
}
