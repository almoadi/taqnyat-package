using Taqnyat.AspNetCore.Sms.Configuration;
using Taqnyat.AspNetCore.Sms.Contracts;
using Taqnyat.AspNetCore.Sms.Services;
using Taqnyat.AspNetCore.TestKit.Support;

namespace Taqnyat.AspNetCore.UnitTests.Sms;

public class SmsValidatorTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly SmsOptions _options = new() { DefaultSender = "Taqnyat" };
    private readonly FixedTimeProvider _clock = new(Now);

    private SmsRules Rules => new(new TestOptionsMonitor<SmsOptions>(_options));

    private static string[] Fields(Taqnyat.AspNetCore.Common.Validation.ValidationErrors errors) =>
        [.. errors.ToError().Details.Keys.Select(k => k.Split('#')[0])];

    [Fact]
    public void A_complete_send_request_is_valid()
    {
        var errors = new SendSmsRequestValidator(Rules).Validate(new SendSmsRequest { Recipients = ["0500000000"], Body = "hi" });

        errors.Any.ShouldBeFalse();
    }

    [Fact]
    public void Reports_every_problem_of_a_send_request_at_once()
    {
        _options.DefaultSender = null;

        var errors = new SendSmsRequestValidator(Rules).Validate(new SendSmsRequest { Recipients = [], Body = "  " });

        Fields(errors).Order().ShouldBe(["body", "recipients", "sender"]);
    }

    [Fact]
    public void Null_recipients_are_a_validation_problem_not_a_crash()
    {
        var request = new SendSmsRequest { Recipients = null!, Body = "x" };

        Fields(new SendSmsRequestValidator(Rules).Validate(request)).ShouldContain("recipients");
    }

    [Fact]
    public void Enforces_the_configured_recipient_limit()
    {
        _options.MaxRecipientsPerRequest = 2;

        var errors = new SendSmsRequestValidator(Rules).Validate(new SendSmsRequest { Recipients = ["1", "2", "3"], Body = "x" });

        errors.ToError().Details["recipients"].ShouldContain("at most 2");
    }

    [Fact]
    public void A_request_sender_satisfies_the_sender_rule_without_a_default()
    {
        _options.DefaultSender = null;

        new SendSmsRequestValidator(Rules)
            .Validate(new SendSmsRequest { Recipients = ["0500000000"], Body = "x", Sender = "Mine" })
            .Any.ShouldBeFalse();
    }

    [Fact]
    public void Resolve_sender_prefers_the_request_and_trims()
    {
        Rules.ResolveSender("  Mine ").ShouldBe("Mine");
        Rules.ResolveSender(null).ShouldBe("Taqnyat");
        Rules.ResolveSender("   ").ShouldBe("Taqnyat");
        _options.DefaultSender = " ";
        Rules.ResolveSender(null).ShouldBeNull();
    }

    [Fact]
    public void Template_requests_need_a_template_name_and_clean_variables()
    {
        var errors = new SendTemplateSmsRequestValidator(Rules).Validate(new SendTemplateSmsRequest
        {
            Recipients = ["0500000000"],
            TemplateName = " ",
            Variables = new Dictionary<string, string> { [" "] = "x", ["code"] = null! },
        });

        var fields = Fields(errors);
        fields.ShouldContain("templateName");
        fields.ShouldContain("variables");
        fields.ShouldContain("variables.code");
    }

    [Fact]
    public void A_complete_template_request_is_valid() =>
        new SendTemplateSmsRequestValidator(Rules)
            .Validate(new SendTemplateSmsRequest { Recipients = ["0500000000"], TemplateName = "Welcome" })
            .Any.ShouldBeFalse();

    [Fact]
    public void Schedules_must_be_far_enough_in_the_future()
    {
        _options.MinScheduleLeadMinutes = 5;
        var validator = new ScheduleSmsRequestValidator(Rules, new TestOptionsMonitor<SmsOptions>(_options), _clock);
        static ScheduleSmsRequest At(TimeSpan offset) =>
            new() { Recipients = ["0500000000"], Body = "x", ScheduledAt = Now + offset };

        validator.Validate(At(TimeSpan.FromMinutes(4))).Any.ShouldBeTrue();
        validator.Validate(At(TimeSpan.FromMinutes(-1))).Any.ShouldBeTrue();
        validator.Validate(At(TimeSpan.FromMinutes(5))).Any.ShouldBeFalse();
        validator.Validate(At(TimeSpan.FromDays(2))).Any.ShouldBeFalse();
    }

    [Fact]
    public void A_provided_delete_id_must_be_positive()
    {
        var validator = new ScheduleSmsRequestValidator(Rules, new TestOptionsMonitor<SmsOptions>(_options), _clock);
        static ScheduleSmsRequest With(long? id) =>
            new() { Recipients = ["0500000000"], Body = "x", ScheduledAt = Now.AddDays(1), DeleteId = id };

        validator.Validate(With(null)).Any.ShouldBeFalse();
        validator.Validate(With(7)).Any.ShouldBeFalse();
        Fields(validator.Validate(With(0))).ShouldContain("deleteId");
        Fields(validator.Validate(With(-3))).ShouldContain("deleteId");
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(0, true)]
    [InlineData(-1, true)]
    public void Cancel_needs_a_positive_id(long id, bool hasProblems) =>
        new CancelScheduledSmsRequestValidator().Validate(new CancelScheduledSmsRequest(id)).Any.ShouldBe(hasProblems);
}
