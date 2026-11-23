using Taqnyat.AspNetCore.Common.Configuration;
using Taqnyat.AspNetCore.Sms.Configuration;
using Taqnyat.AspNetCore.TestKit.Support;

namespace Taqnyat.AspNetCore.UnitTests.Sms;

public class SmsOptionsValidatorTests
{
    private static bool IsValid(Action<SmsOptions>? change = null, string? sharedToken = "shared", string? expectedFailure = null)
    {
        var validator = new SmsOptionsValidator(new TestOptionsMonitor<TaqnyatOptions>(new TaqnyatOptions { ApiToken = sharedToken }));
        var options = new SmsOptions();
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
    public void A_feature_token_alone_is_enough() =>
        IsValid(o => o.ApiToken = "sms-only", sharedToken: null).ShouldBeTrue();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Missing_token_fails_with_a_hint(string? shared) =>
        IsValid(sharedToken: shared, expectedFailure: "Taqnyat:ApiToken").ShouldBeFalse();

    [Fact]
    public void Rejects_a_zero_recipient_limit() =>
        IsValid(o => o.MaxRecipientsPerRequest = 0, expectedFailure: "MaxRecipientsPerRequest").ShouldBeFalse();

    [Fact]
    public void Rejects_negative_schedule_lead() =>
        IsValid(o => o.MinScheduleLeadMinutes = -1, expectedFailure: "MinScheduleLeadMinutes").ShouldBeFalse();

    [Fact]
    public void Rejects_a_zero_delete_id_ceiling() =>
        IsValid(o => o.GeneratedDeleteIdMaxValue = 0, expectedFailure: "GeneratedDeleteIdMaxValue").ShouldBeFalse();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Rejects_blank_formats(string format)
    {
        IsValid(o => o.ScheduleDateTimeFormat = format, expectedFailure: "ScheduleDateTimeFormat").ShouldBeFalse();
        IsValid(o => o.ExpiryDateFormat = format, expectedFailure: "ExpiryDateFormat").ShouldBeFalse();
    }

    [Fact]
    public void Rejects_unknown_time_zones() =>
        IsValid(o => o.ScheduleTimeZone = "Mars/Olympus_Mons", expectedFailure: "ScheduleTimeZone").ShouldBeFalse();

    [Fact]
    public void Accepts_utc_as_a_time_zone() => IsValid(o => o.ScheduleTimeZone = "UTC").ShouldBeTrue();

    [Fact]
    public void Rejects_undefined_cancel_modes() =>
        IsValid(o => o.CancelScheduledMode = (CancelScheduledMode)99, expectedFailure: "CancelScheduledMode").ShouldBeFalse();

    [Theory]
    [InlineData("")]
    [InlineData("https://elsewhere.example/v1/messages")]
    public void Rejects_endpoints_that_are_not_relative_paths(string path)
    {
        IsValid(o => o.Endpoints.Send = path, expectedFailure: "Endpoints:Send").ShouldBeFalse();
        IsValid(o => o.Endpoints.CancelScheduled = path, expectedFailure: "Endpoints:CancelScheduled").ShouldBeFalse();
        IsValid(o => o.Endpoints.CancelScheduledQuery = path, expectedFailure: "Endpoints:CancelScheduledQuery").ShouldBeFalse();
        IsValid(o => o.Endpoints.Senders = path, expectedFailure: "Endpoints:Senders").ShouldBeFalse();
        IsValid(o => o.Endpoints.Balance = path, expectedFailure: "Endpoints:Balance").ShouldBeFalse();
        IsValid(o => o.Endpoints.Status = path, expectedFailure: "Endpoints:Status").ShouldBeFalse();
    }

    [Fact]
    public void Rejects_blank_error_message_overrides() =>
        IsValid(o => o.ErrorMessages[14] = " ", expectedFailure: "ErrorMessages:14").ShouldBeFalse();

    [Fact]
    public void ToString_never_prints_the_token() =>
        new SmsOptions { ApiToken = "secret-sms-token" }.ToString().ShouldNotContain("secret-sms-token");
}
