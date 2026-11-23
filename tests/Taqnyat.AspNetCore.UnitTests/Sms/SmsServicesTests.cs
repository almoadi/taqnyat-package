using Taqnyat.AspNetCore.Common.Configuration;
using Taqnyat.AspNetCore.Common.Phone;
using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Sms.Configuration;
using Taqnyat.AspNetCore.Sms.Contracts;
using Taqnyat.AspNetCore.Sms.Services;
using Taqnyat.AspNetCore.Sms.Transport;
using Taqnyat.AspNetCore.TestKit.Support;

namespace Taqnyat.AspNetCore.UnitTests.Sms;

public class SmsServicesTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly SendSmsResult Accepted = new(1, 0.026m, "SAR", 1, 1, ["966500000000"], []);

    private readonly SmsOptions _options = new() { DefaultSender = "Taqnyat" };
    private readonly ISmsApiClient _api = Substitute.For<ISmsApiClient>();
    private readonly IDeleteIdGenerator _deleteIds = Substitute.For<IDeleteIdGenerator>();
    private readonly SmsSender _sender;
    private readonly SmsScheduler _scheduler;

    public SmsServicesTests()
    {
        var monitor = new TestOptionsMonitor<SmsOptions>(_options);
        var rules = new SmsRules(monitor);
        var normalizer = new SmsRequestNormalizer(new PhoneNumberNormalizer(new TestOptionsMonitor<TaqnyatOptions>(new TaqnyatOptions())));

        _sender = new SmsSender(
            new SendSmsRequestValidator(rules),
            new SendTemplateSmsRequestValidator(rules),
            normalizer,
            rules,
            _api);
        _scheduler = new SmsScheduler(
            new ScheduleSmsRequestValidator(rules, monitor, new FixedTimeProvider(Now)),
            new CancelScheduledSmsRequestValidator(),
            normalizer,
            rules,
            _deleteIds,
            _api);

        _api.SendAsync(Arg.Any<SendSmsRequest>(), Arg.Any<CancellationToken>())
            .Returns(TaqnyatResult<SendSmsResult>.Success(Accepted));
        _api.SendTemplateAsync(Arg.Any<SendTemplateSmsRequest>(), Arg.Any<CancellationToken>())
            .Returns(TaqnyatResult<SendSmsResult>.Success(Accepted));
        _api.ScheduleAsync(Arg.Any<ScheduleSmsRequest>(), Arg.Any<long>(), Arg.Any<CancellationToken>())
            .Returns(call => TaqnyatResult<ScheduleSmsResult>.Success(new ScheduleSmsResult(Accepted, call.ArgAt<long>(1))));
        _api.CancelScheduledAsync(Arg.Any<CancelScheduledSmsRequest>(), Arg.Any<CancellationToken>())
            .Returns(TaqnyatResult<CancelScheduledSmsResult>.Success(new CancelScheduledSmsResult("Deleted successfully")));
    }

    [Fact]
    public async Task Send_passes_normalised_deduplicated_recipients_and_the_default_sender_to_the_api()
    {
        var result = await _sender.SendAsync(new SendSmsRequest
        {
            Recipients = ["0500000000", "+966 50 000 0000", "966500000001"],
            Body = "hello",
        });

        result.IsSuccess.ShouldBeTrue();
        await _api.Received(1).SendAsync(
            Arg.Is<SendSmsRequest>(r =>
                r.Recipients.SequenceEqual(new[] { "966500000000", "966500000001" }) && r.Sender == "Taqnyat" && r.Body == "hello"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Send_prefers_the_sender_on_the_request()
    {
        await _sender.SendAsync(new SendSmsRequest { Recipients = ["0500000000"], Body = "x", Sender = "Mine" });

        await _api.Received(1).SendAsync(Arg.Is<SendSmsRequest>(r => r.Sender == "Mine"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Send_with_invalid_input_never_calls_the_api()
    {
        var result = await _sender.SendAsync(new SendSmsRequest { Recipients = [], Body = "" });

        result.IsSuccess.ShouldBeFalse();
        result.Error.Kind.ShouldBe(TaqnyatErrorKind.Validation);
        await _api.DidNotReceiveWithAnyArgs().SendAsync(default!, default);
    }

    [Fact]
    public async Task Send_with_an_invalid_phone_number_never_calls_the_api_and_names_the_culprit()
    {
        var result = await _sender.SendAsync(new SendSmsRequest { Recipients = ["0500000000", "not-a-number"], Body = "x" });

        result.Error!.Kind.ShouldBe(TaqnyatErrorKind.InvalidRecipient);
        result.Error.Details.Keys.ShouldBe(["recipients[1]"]);
        await _api.DidNotReceiveWithAnyArgs().SendAsync(default!, default);
    }

    [Fact]
    public async Task Send_surfaces_api_failures_unchanged()
    {
        var failure = new TaqnyatError(TaqnyatErrorKind.InvalidSender, "Sender Name not active") { VendorCode = 14 };
        _api.SendAsync(Arg.Any<SendSmsRequest>(), Arg.Any<CancellationToken>()).Returns(TaqnyatResult<SendSmsResult>.Failure(failure));

        var result = await _sender.SendAsync(new SendSmsRequest { Recipients = ["0500000000"], Body = "x" });

        result.Error.ShouldBeSameAs(failure);
    }

    [Fact]
    public async Task Send_rejects_a_null_request() =>
        await Should.ThrowAsync<ArgumentNullException>(() => _sender.SendAsync(null!));

    [Fact]
    public async Task Template_send_normalises_and_applies_the_default_sender()
    {
        var variables = new Dictionary<string, string> { ["code"] = "1234" };

        var result = await _sender.SendTemplateAsync(new SendTemplateSmsRequest
        {
            Recipients = ["0500000000"],
            TemplateName = "Otp-Code",
            Variables = variables,
        });

        result.IsSuccess.ShouldBeTrue();
        await _api.Received(1).SendTemplateAsync(
            Arg.Is<SendTemplateSmsRequest>(r =>
                r.Recipients.SequenceEqual(new[] { "966500000000" }) && r.Sender == "Taqnyat" && r.TemplateName == "Otp-Code" && r.Variables == variables),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Template_send_without_a_template_name_never_calls_the_api()
    {
        var result = await _sender.SendTemplateAsync(new SendTemplateSmsRequest { Recipients = ["0500000000"], TemplateName = "" });

        result.Error!.Kind.ShouldBe(TaqnyatErrorKind.Validation);
        await _api.DidNotReceiveWithAnyArgs().SendTemplateAsync(default!, default);
    }

    [Fact]
    public async Task Schedule_uses_the_callers_delete_id_when_given()
    {
        var result = await _scheduler.ScheduleAsync(new ScheduleSmsRequest
        {
            Recipients = ["0500000000"],
            Body = "later",
            ScheduledAt = Now.AddDays(1),
            DeleteId = 555,
        });

        result.Value!.DeleteId.ShouldBe(555);
        _deleteIds.DidNotReceive().NextId();
        await _api.Received(1).ScheduleAsync(
            Arg.Is<ScheduleSmsRequest>(r => r.Recipients.SequenceEqual(new[] { "966500000000" }) && r.Sender == "Taqnyat"),
            555,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Schedule_generates_a_delete_id_when_none_is_given_and_returns_it()
    {
        _deleteIds.NextId().Returns(987654L);

        var result = await _scheduler.ScheduleAsync(new ScheduleSmsRequest
        {
            Recipients = ["0500000000"],
            Body = "later",
            ScheduledAt = Now.AddDays(1),
        });

        result.Value!.DeleteId.ShouldBe(987654L);
    }

    [Fact]
    public async Task Schedule_in_the_past_never_calls_the_api()
    {
        var result = await _scheduler.ScheduleAsync(new ScheduleSmsRequest
        {
            Recipients = ["0500000000"],
            Body = "late",
            ScheduledAt = Now.AddMinutes(-5),
        });

        result.Error!.Kind.ShouldBe(TaqnyatErrorKind.Validation);
        result.Error.Details.ShouldContainKey("scheduledAt");
        await _api.DidNotReceiveWithAnyArgs().ScheduleAsync(default!, default, default);
    }

    [Fact]
    public async Task Cancel_validates_then_delegates()
    {
        (await _scheduler.CancelAsync(new CancelScheduledSmsRequest(0))).Error!.Kind.ShouldBe(TaqnyatErrorKind.Validation);
        await _api.DidNotReceiveWithAnyArgs().CancelScheduledAsync(default!, default);

        (await _scheduler.CancelAsync(new CancelScheduledSmsRequest(12))).Value!.Message.ShouldBe("Deleted successfully");
        await _api.Received(1).CancelScheduledAsync(Arg.Is<CancelScheduledSmsRequest>(r => r.DeleteId == 12), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Read_only_providers_just_delegate()
    {
        var senders = TaqnyatResult<IReadOnlyList<SenderInfo>>.Success([new SenderInfo("A", "active", SenderDestination.Ksa, "KSA")]);
        var balance = TaqnyatResult<AccountBalance>.Success(new AccountBalance(1m, "SAR", "active", null));
        var status = TaqnyatResult<ServiceStatus>.Success(new ServiceStatus(true, "none", "ok"));
        _api.GetSendersAsync(Arg.Any<CancellationToken>()).Returns(senders);
        _api.GetBalanceAsync(Arg.Any<CancellationToken>()).Returns(balance);
        _api.GetStatusAsync(Arg.Any<CancellationToken>()).Returns(status);

        (await new SenderNameProvider(_api).GetSendersAsync()).ShouldBeSameAs(senders);
        (await new AccountBalanceProvider(_api).GetBalanceAsync()).ShouldBeSameAs(balance);
        (await new ServiceStatusProvider(_api).GetStatusAsync()).ShouldBeSameAs(status);
    }
}

public class RandomDeleteIdGeneratorTests
{
    [Fact]
    public void Ids_are_positive_and_within_the_configured_ceiling()
    {
        var generator = new RandomDeleteIdGenerator(new TestOptionsMonitor<SmsOptions>(new SmsOptions { GeneratedDeleteIdMaxValue = 5 }));

        var ids = Enumerable.Range(0, 200).Select(_ => generator.NextId()).ToList();

        ids.ShouldAllBe(id => id >= 1 && id <= 5);
        ids.Distinct().Count().ShouldBeGreaterThan(1);
    }

    [Fact]
    public void A_ceiling_of_one_always_yields_one()
    {
        var generator = new RandomDeleteIdGenerator(new TestOptionsMonitor<SmsOptions>(new SmsOptions { GeneratedDeleteIdMaxValue = 1 }));

        generator.NextId().ShouldBe(1);
    }
}

public class SmsRequestNormalizerTests
{
    private static SmsRequestNormalizer Create() =>
        new(new PhoneNumberNormalizer(new TestOptionsMonitor<TaqnyatOptions>(new TaqnyatOptions())));

    [Fact]
    public void Keeps_first_occurrence_order_when_deduplicating()
    {
        var result = Create().NormalizeRecipients(["966500000002", "0500000001", "+966500000002", "966500000001"]);

        result.Value.ShouldBe(["966500000002", "966500000001"]);
    }

    [Fact]
    public void Reports_every_invalid_number_by_index_without_leaking_it()
    {
        var result = Create().NormalizeRecipients(["abc", "966500000000", "123"]);

        result.Error!.Details.Keys.Order().ShouldBe(["recipients[0]", "recipients[2]"]);
        result.Error.Message.ShouldContain("2 recipient(s)");
        result.Error.Details.Values.ShouldAllBe(v => !v.Contains("(abc)") && !v.Contains("(123)"));
    }
}
