using System.Globalization;

using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.DependencyInjection;
using Taqnyat.AspNetCore.Sms.Contracts;
using Taqnyat.AspNetCore.TestKit;
using Taqnyat.AspNetCore.TestKit.Scenarios;
using Taqnyat.AspNetCore.TestKit.Server;

namespace Taqnyat.AspNetCore.IntegrationTests.Sms;

/// <summary>Happy paths and request shapes, through real DI, options binding and HTTP.</summary>
public class SmsFlowTests
{
    private static Task<TaqnyatHarness> Start(Dictionary<string, string?>? settings = null) =>
        TaqnyatHarness.StartAsync(b => b.AddSms(), settings);

    [Fact]
    public async Task Send_calls_the_documented_endpoint_with_a_bearer_header_and_json_body()
    {
        await using var h = await Start();

        var result = await h.Get<ISmsSender>().SendAsync(new SendSmsRequest { Recipients = ["0500000000"], Body = "Hello" });

        result.IsSuccess.ShouldBeTrue(result.Error?.Message);
        result.Value.MessageId.ShouldBeGreaterThan(0);
        result.Value.Cost.ShouldBe(0.026m);
        result.Value.Currency.ShouldBe("SAR");
        result.Value.Accepted.ShouldBe(["966500000000"]);
        result.Value.Rejected.ShouldBeEmpty();

        var request = h.Fake.Requests.Single();
        request.Method.ShouldBe("POST");
        request.Path.ShouldBe("/v1/messages");
        request.Authorization.ShouldBe("Bearer test-token");
        request.Query.ShouldBeEmpty("the token must never travel in the query string");
        request.Json!["recipients"]!.AsArray().Select(n => n!.GetValue<string>()).ShouldBe(["966500000000"]);
        request.Json["body"]!.GetValue<string>().ShouldBe("Hello");
        request.Json["sender"]!.GetValue<string>().ShouldBe("Taqnyat");
        request.Json.AsObject().ContainsKey("scheduledDatetime").ShouldBeFalse();
    }

    [Fact]
    public async Task Send_to_many_recipients_reports_each_accepted_number()
    {
        await using var h = await Start();

        var result = await h.Get<ISmsSender>().SendAsync(new SendSmsRequest
        {
            Recipients = ["0500000001", "0500000002", "0500000001"],
            Body = "Hi",
        });

        result.Value!.TotalCount.ShouldBe(2);
        result.Value.Accepted.ShouldBe(["966500000001", "966500000002"]);
    }

    [Fact]
    public async Task Template_send_posts_template_fields()
    {
        await using var h = await Start();

        var result = await h.Get<ISmsSender>().SendTemplateAsync(new SendTemplateSmsRequest
        {
            Recipients = ["0500000000"],
            TemplateName = "Otp-Code",
            CampaignName = "Login",
            Variables = new Dictionary<string, string> { ["code"] = "1234" },
        });

        result.IsSuccess.ShouldBeTrue(result.Error?.Message);
        var json = h.Fake.Requests.Single().Json!;
        json["templateName"]!.GetValue<string>().ShouldBe("Otp-Code");
        json["campaignName"]!.GetValue<string>().ShouldBe("Login");
        json["variables"]!["code"]!.GetValue<string>().ShouldBe("1234");
        json.AsObject().ContainsKey("body").ShouldBeFalse();
    }

    [Fact]
    public async Task Unknown_template_is_reported_as_a_template_error()
    {
        await using var h = await Start();

        var result = await h.Get<ISmsSender>().SendTemplateAsync(new SendTemplateSmsRequest { Recipients = ["0500000000"], TemplateName = "Nope" });

        result.Error!.Kind.ShouldBe(TaqnyatErrorKind.Template);
        result.Error.VendorCode.ShouldBe(131);
    }

    [Fact]
    public async Task A_sender_the_account_does_not_have_is_reported_by_the_server()
    {
        await using var h = await Start();

        var result = await h.Get<ISmsSender>().SendAsync(new SendSmsRequest { Recipients = ["0500000000"], Body = "x", Sender = "Stranger" });

        result.Error!.Kind.ShouldBe(TaqnyatErrorKind.InvalidSender);
        result.Error.VendorCode.ShouldBe(14);
        result.Error.Message.ShouldBe("Sender Name not active");
    }

    [Fact]
    public async Task Schedule_sends_a_zone_converted_time_and_delete_id_then_cancel_removes_it()
    {
        await using var h = await Start();
        var at = DateTimeOffset.UtcNow.AddDays(2);
        var riyadh = TimeZoneInfo.ConvertTime(at, TimeZoneInfo.FindSystemTimeZoneById("Asia/Riyadh"));

        var scheduled = await h.Get<ISmsScheduler>().ScheduleAsync(new ScheduleSmsRequest
        {
            Recipients = ["0500000000"],
            Body = "Later",
            ScheduledAt = at,
            DeleteId = 4242,
        });

        scheduled.IsSuccess.ShouldBeTrue(scheduled.Error?.Message);
        scheduled.Value.DeleteId.ShouldBe(4242);
        scheduled.Value.Message.Cost.ShouldBe(0.026m, "scheduled responses report the charge as 'balance'");
        var json = h.Fake.Requests.Single().Json!;
        json["scheduledDatetime"]!.GetValue<string>().ShouldBe(riyadh.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture));
        json["deleteId"]!.GetValue<long>().ShouldBe(4242);

        var cancelled = await h.Get<ISmsScheduler>().CancelAsync(new CancelScheduledSmsRequest(4242));

        cancelled.IsSuccess.ShouldBeTrue(cancelled.Error?.Message);
        cancelled.Value.Message.ShouldBe("Deleted successfully");
        var cancel = h.Fake.Requests[^1];
        cancel.Method.ShouldBe("DELETE");
        cancel.Path.ShouldBe("/v1/messages");
        cancel.Json!["deleteId"]!.GetValue<long>().ShouldBe(4242);
    }

    [Fact]
    public async Task Schedule_generates_a_delete_id_that_can_be_used_to_cancel()
    {
        await using var h = await Start();

        var scheduled = await h.Get<ISmsScheduler>().ScheduleAsync(new ScheduleSmsRequest
        {
            Recipients = ["0500000000"],
            Body = "Later",
            ScheduledAt = DateTimeOffset.UtcNow.AddDays(1),
        });
        var cancelled = await h.Get<ISmsScheduler>().CancelAsync(new CancelScheduledSmsRequest(scheduled.Value!.DeleteId));

        scheduled.Value.DeleteId.ShouldBeGreaterThan(0);
        cancelled.IsSuccess.ShouldBeTrue(cancelled.Error?.Message);
    }

    [Fact]
    public async Task Cancelling_an_unknown_id_is_not_found()
    {
        await using var h = await Start();

        var result = await h.Get<ISmsScheduler>().CancelAsync(new CancelScheduledSmsRequest(999));

        result.Error!.Kind.ShouldBe(TaqnyatErrorKind.NotFound);
        result.Error.HttpStatusCode.ShouldBe(422);
        result.Error.Message.ShouldBe("Invalid deleteKey");
    }

    [Fact]
    public async Task Cancel_can_use_the_query_string_form_when_configured()
    {
        await using var h = await Start(new() { ["Taqnyat:Sms:CancelScheduledMode"] = "QueryString" });
        await h.Get<ISmsScheduler>().ScheduleAsync(new ScheduleSmsRequest
        {
            Recipients = ["0500000000"],
            Body = "Later",
            ScheduledAt = DateTimeOffset.UtcNow.AddDays(1),
            DeleteId = 77,
        });

        var result = await h.Get<ISmsScheduler>().CancelAsync(new CancelScheduledSmsRequest(77));

        result.IsSuccess.ShouldBeTrue(result.Error?.Message);
        var cancel = h.Fake.Requests[^1];
        cancel.Method.ShouldBe("DELETE");
        cancel.Path.ShouldBe("/v1/messages/delete");
        cancel.Query.ShouldBe("?deleteId=77");
        cancel.Body.ShouldBeNull();
    }

    [Fact]
    public async Task Lists_senders()
    {
        await using var h = await Start();

        var result = await h.Get<ISenderNameProvider>().GetSendersAsync();

        result.IsSuccess.ShouldBeTrue(result.Error?.Message);
        result.Value.Select(s => s.Name).ShouldBe(["Taqnyat", "Taqnyat-Intl"]);
        result.Value[0].Destination.ShouldBe(SenderDestination.Ksa);
        result.Value[1].Destination.ShouldBe(SenderDestination.International);
        result.Value.ShouldAllBe(s => s.IsActive);
        h.Fake.Requests.Single().Authorization.ShouldBe("Bearer test-token");
    }

    [Fact]
    public async Task Reads_the_balance()
    {
        await using var h = await Start();
        h.State.Balance = 12.5m;

        var result = await h.Get<IAccountBalanceProvider>().GetBalanceAsync();

        result.Value!.Balance.ShouldBe(12.5m);
        result.Value.Currency.ShouldBe("SAR");
        result.Value.IsActive.ShouldBeTrue();
        result.Value.ExpiryDate.ShouldBe(new DateOnly(2031, 8, 23));
    }

    [Fact]
    public async Task Reads_the_platform_status_without_needing_credentials_to_be_valid()
    {
        await using var h = await Start(new() { ["Taqnyat:ApiToken"] = "whatever" });
        h.State.ExpectedToken = "something-else";

        var result = await h.Get<IServiceStatusProvider>().GetStatusAsync();

        result.IsSuccess.ShouldBeTrue(result.Error?.Message);
        result.Value.IsOperational.ShouldBeTrue();
        result.Value.Service.ShouldBe("none");
    }

    [Fact]
    public async Task Maintenance_is_a_successful_status_that_is_not_operational()
    {
        await using var h = await Start();
        h.State.Enqueue(FakeRoute.SystemStatus, SmsScenarios.Maintenance());

        var result = await h.Get<IServiceStatusProvider>().GetStatusAsync();

        result.IsSuccess.ShouldBeTrue(result.Error?.Message);
        result.Value.IsOperational.ShouldBeFalse();
        result.Value.Service.ShouldBe("SMS");
        result.Value.Description.ShouldBe("Service is down for maintenance");
    }

    [Fact]
    public async Task A_wrong_token_is_an_authentication_error()
    {
        await using var h = await Start(new() { ["Taqnyat:ApiToken"] = "wrong" });

        var result = await h.Get<IAccountBalanceProvider>().GetBalanceAsync();

        result.Error!.Kind.ShouldBe(TaqnyatErrorKind.Authentication);
        result.Error.HttpStatusCode.ShouldBe(401);
        result.Error.Message.ShouldBe("invalid credentials information");
    }

    [Fact]
    public async Task Validation_failures_never_reach_the_network()
    {
        await using var h = await Start();

        var result = await h.Get<ISmsSender>().SendAsync(new SendSmsRequest { Recipients = ["12"], Body = "x" });

        result.Error!.Kind.ShouldBe(TaqnyatErrorKind.InvalidRecipient);
        h.Fake.Requests.ShouldBeEmpty();
    }
}
