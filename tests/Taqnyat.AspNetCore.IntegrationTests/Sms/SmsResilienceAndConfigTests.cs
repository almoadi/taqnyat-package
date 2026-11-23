using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.DependencyInjection;
using Taqnyat.AspNetCore.Sms.Configuration;
using Taqnyat.AspNetCore.Sms.Contracts;
using Taqnyat.AspNetCore.TestKit;
using Taqnyat.AspNetCore.TestKit.Scenarios;
using Taqnyat.AspNetCore.TestKit.Server;
using Taqnyat.AspNetCore.TestKit.Support;

namespace Taqnyat.AspNetCore.IntegrationTests.Sms;

public class SmsResilienceAndConfigTests
{
    // ---- retries: safe for reads, never for sends --------------------------------------------------------

    [Fact]
    public async Task Idempotent_reads_are_retried_and_recover()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms());
        h.State.Enqueue(FakeRoute.AccountBalance, SmsScenarios.ServerError(503));

        var result = await h.Get<IAccountBalanceProvider>().GetBalanceAsync();

        result.IsSuccess.ShouldBeTrue(result.Error?.Message);
        h.Fake.Requests.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Reads_give_up_after_the_configured_attempts()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms(), new() { ["Taqnyat:Http:Retry:MaxAttempts"] = "2" });
        h.State.Always(FakeRoute.Senders, SmsScenarios.ServerError(503));

        var result = await h.Get<ISenderNameProvider>().GetSendersAsync();

        result.Error!.Kind.ShouldBe(TaqnyatErrorKind.ServiceUnavailable);
        h.Fake.Requests.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Retries_can_be_switched_off_by_configuration()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms(), new() { ["Taqnyat:Http:Retry:Enabled"] = "false" });
        h.State.Always(FakeRoute.AccountBalance, SmsScenarios.ServerError(503));

        await h.Get<IAccountBalanceProvider>().GetBalanceAsync();

        h.Fake.Requests.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Sending_is_never_retried_even_on_a_transient_failure()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms());
        h.State.Always(FakeRoute.SendMessages, SmsScenarios.ServerError(503));

        var result = await h.Get<ISmsSender>().SendAsync(new SendSmsRequest { Recipients = ["0500000000"], Body = "x" });

        result.Error!.Kind.ShouldBe(TaqnyatErrorKind.ServiceUnavailable);
        h.Fake.Requests.Count.ShouldBe(1, "retrying could double-send and double-bill");
    }

    [Fact]
    public async Task Scheduling_and_cancelling_are_never_retried_either()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms());
        h.State.Always(FakeRoute.SendMessages, SmsScenarios.ServerError(502));
        h.State.Always(FakeRoute.CancelScheduled, SmsScenarios.ServerError(502));

        await h.Get<ISmsScheduler>().ScheduleAsync(new ScheduleSmsRequest { Recipients = ["0500000000"], Body = "x", ScheduledAt = DateTimeOffset.UtcNow.AddDays(1) });
        await h.Get<ISmsScheduler>().CancelAsync(new CancelScheduledSmsRequest(5));

        h.Fake.Requests.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Reads_are_retried_after_network_errors_but_sends_are_not()
    {
        var dead = StubHttpHandler.Throwing(new HttpRequestException("reset"));
        await using var services = TaqnyatTestServices.Build(() => dead, b => b.AddSms());

        await services.GetRequiredService<IAccountBalanceProvider>().GetBalanceAsync();
        dead.Requests.Count.ShouldBe(3);

        await services.GetRequiredService<ISmsSender>().SendAsync(new SendSmsRequest { Recipients = ["0500000000"], Body = "x" });
        dead.Requests.Count.ShouldBe(4);
    }

    // ---- everything comes from settings ------------------------------------------------------------------

    [Fact]
    public async Task Endpoint_paths_come_from_settings()
    {
        await using var h = await TaqnyatHarness.StartAsync(
            b => b.AddSms(),
            new() { ["Taqnyat:Sms:Endpoints:Send"] = "custom/send", ["Taqnyat:Sms:Endpoints:Balance"] = "custom/balance" });

        await h.Get<ISmsSender>().SendAsync(new SendSmsRequest { Recipients = ["0500000000"], Body = "x" });
        await h.Get<IAccountBalanceProvider>().GetBalanceAsync();

        h.Fake.Requests.Select(r => r.Path).ShouldBe(["/custom/send", "/custom/balance"]);
    }

    [Fact]
    public async Task Base_url_with_a_path_prefix_is_honoured()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms(), new() { ["Taqnyat:BaseUrl"] = "https://gateway.example.test/taqnyat" });

        await h.Get<IAccountBalanceProvider>().GetBalanceAsync();

        h.Fake.Requests.Select(r => r.Path).ShouldContain("/taqnyat/account/balance");
    }

    [Fact]
    public async Task Code_configuration_can_override_settings()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms(o => o.DefaultSender = "Taqnyat-Intl"));

        await h.Get<ISmsSender>().SendAsync(new SendSmsRequest { Recipients = ["0500000000"], Body = "x" });

        // appsettings says "Taqnyat"; the callback registered in code wins.
        h.Fake.Requests.Single().Json!["sender"]!.GetValue<string>().ShouldBe("Taqnyat-Intl");
    }

    [Fact]
    public async Task Max_recipients_limit_comes_from_settings()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms(), new() { ["Taqnyat:Sms:MaxRecipientsPerRequest"] = "1" });

        var result = await h.Get<ISmsSender>().SendAsync(new SendSmsRequest { Recipients = ["0500000001", "0500000002"], Body = "x" });

        result.Error!.Kind.ShouldBe(TaqnyatErrorKind.Validation);
        h.Fake.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task Localised_error_messages_come_from_settings()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms(), new() { ["Taqnyat:Sms:ErrorMessages:14"] = "اسم المرسل غير مفعل" });

        var result = await h.Get<ISmsSender>().SendAsync(new SendSmsRequest { Recipients = ["0500000000"], Body = "x", Sender = "Nobody" });

        result.Error!.Message.ShouldBe("اسم المرسل غير مفعل");
        result.Error.VendorCode.ShouldBe(14);
    }

    [Fact]
    public async Task Feature_token_overrides_the_shared_token()
    {
        await using var h = await TaqnyatHarness.StartAsync(
            b => b.AddSms(),
            new() { ["Taqnyat:ApiToken"] = "shared", ["Taqnyat:Sms:ApiToken"] = "test-token" });

        var result = await h.Get<IAccountBalanceProvider>().GetBalanceAsync();

        result.IsSuccess.ShouldBeTrue(result.Error?.Message);
        h.Fake.Requests.Single().Authorization.ShouldBe("Bearer test-token");
    }

    [Fact]
    public async Task Configuration_changes_apply_without_a_restart()
    {
        await using var fake = await FakeTaqnyatServer.StartAsync();
        fake.State.ActiveSenders.Add("Other");
        var source = new ReloadableConfiguration(TaqnyatTestServices.DefaultSettings("test-token"));
        await using var services = TaqnyatTestServices.Build(fake.CreateHandler, b => b.AddSms(), new ConfigurationBuilder().Add(source).Build());
        var sender = services.GetRequiredService<ISmsSender>();
        var balance = services.GetRequiredService<IAccountBalanceProvider>();

        // before: default sender and token
        (await sender.SendAsync(new SendSmsRequest { Recipients = ["0500000000"], Body = "x" })).IsSuccess.ShouldBeTrue();
        fake.Requests[0].Json!["sender"]!.GetValue<string>().ShouldBe("Taqnyat");

        // the default sender changes
        source.Update("Taqnyat:Sms:DefaultSender", "Other");
        (await sender.SendAsync(new SendSmsRequest { Recipients = ["0500000000"], Body = "x" })).IsSuccess.ShouldBeTrue();
        fake.Requests[1].Json!["sender"]!.GetValue<string>().ShouldBe("Other");

        // the token is rotated
        fake.State.ExpectedToken = "rotated-token";
        (await balance.GetBalanceAsync()).Error!.Kind.ShouldBe(TaqnyatErrorKind.Authentication);
        source.Update("Taqnyat:ApiToken", "rotated-token");
        (await balance.GetBalanceAsync()).IsSuccess.ShouldBeTrue();
        fake.Requests[^1].Authorization.ShouldBe("Bearer rotated-token");
    }

    // ---- fail fast ------------------------------------------------------------------------------------

    [Fact]
    public async Task A_missing_token_stops_the_application_at_start_up()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms(), new() { ["Taqnyat:ApiToken"] = string.Empty });

        var ex = Should.Throw<OptionsValidationException>(() => h.Get<IStartupValidator>().Validate());

        ex.Message.ShouldContain("Taqnyat:ApiToken");
    }

    [Fact]
    public async Task Invalid_sms_settings_stop_the_application_at_start_up()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms(), new() { ["Taqnyat:Sms:ScheduleTimeZone"] = "Mars/Base" });

        var ex = Should.Throw<OptionsValidationException>(() => h.Get<IStartupValidator>().Validate());

        ex.Message.ShouldContain("Taqnyat:Sms:ScheduleTimeZone");
    }

    [Fact]
    public async Task Valid_settings_pass_start_up_validation()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms());

        Should.NotThrow(() => h.Get<IStartupValidator>().Validate());
    }

    // ---- logging hygiene -------------------------------------------------------------------------------

    [Fact]
    public async Task Logs_never_contain_the_token_phone_numbers_or_message_text()
    {
        var logs = new CollectingLoggerProvider();
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms(), loggerProvider: logs);

        await h.Get<ISmsSender>().SendAsync(new SendSmsRequest { Recipients = ["0500000000"], Body = "very secret message text" });
        await h.Get<ISmsSender>().SendAsync(new SendSmsRequest { Recipients = ["0500000000"], Body = "x", Sender = "Nobody" });
        await h.Get<IAccountBalanceProvider>().GetBalanceAsync();

        logs.Messages.ShouldNotBeEmpty();
        logs.Messages.ShouldAllBe(m =>
            !m.Contains("test-token") && !m.Contains("966500000000") && !m.Contains("0500000000") && !m.Contains("very secret message text"));
    }
}
