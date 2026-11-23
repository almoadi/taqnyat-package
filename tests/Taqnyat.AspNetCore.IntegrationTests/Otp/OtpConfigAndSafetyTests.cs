using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.DependencyInjection;
using Taqnyat.AspNetCore.Otp.Contracts;
using Taqnyat.AspNetCore.TestKit;
using Taqnyat.AspNetCore.TestKit.Scenarios;
using Taqnyat.AspNetCore.TestKit.Server;
using Taqnyat.AspNetCore.TestKit.Support;

namespace Taqnyat.AspNetCore.IntegrationTests.Otp;

public class OtpConfigAndSafetyTests
{
    [Fact]
    public async Task Endpoint_and_method_come_from_settings()
    {
        await using var h = await TaqnyatHarness.StartAsync(
            b => b.AddOtp(),
            new() { ["Taqnyat:Otp:Endpoint"] = "v2/verify", ["Taqnyat:Otp:Method"] = "voice", ["Taqnyat:Otp:DefaultLanguage"] = "English" });

        await h.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = "0500000000" });

        var request = h.Fake.Requests.Single();
        request.Path.ShouldBe("/v2/verify");
        var body = request.Json!.AsArray().Single()!;
        body["method"]!.GetValue<string>().ShouldBe("voice");
        body["lang"]!.GetValue<string>().ShouldBe("en");
    }

    [Fact]
    public async Task The_otp_token_can_differ_from_the_sms_token()
    {
        await using var h = await TaqnyatHarness.StartAsync(
            b => b.AddOtp(),
            new() { ["Taqnyat:ApiToken"] = "sms-token", ["Taqnyat:Otp:ApiToken"] = "test-token" });

        var result = await h.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = "0500000000" });

        result.IsSuccess.ShouldBeTrue(result.Error?.Message);
    }

    [Fact]
    public async Task Response_property_names_come_from_settings()
    {
        await using var h = await TaqnyatHarness.StartAsync(
            b => b.AddOtp(),
            new() { ["Taqnyat:Otp:ResponseCodeProperties"] = "outcome" });
        h.State.Enqueue(FakeRoute.Otp, new FakeResponse(200, """{"outcome":5,"code":1}"""));

        var result = await h.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = "0500000000" });

        result.IsSuccess.ShouldBeTrue(result.Error?.Message);
    }

    [Fact]
    public async Task Localised_result_messages_come_from_settings()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddOtp(), new() { ["Taqnyat:Otp:ErrorMessages:11"] = "الرمز غير صحيح" });
        await h.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = "0500000000", RequestId = "r" });

        var result = await h.Get<IOtpVerifier>().VerifyAsync(new VerifyOtpRequest { PhoneNumber = "0500000000", RequestId = "r", Code = "0" });

        result.Value!.Message.ShouldBe("الرمز غير صحيح");
    }

    [Fact]
    public async Task Configuration_changes_apply_without_a_restart()
    {
        await using var fake = await FakeTaqnyatServer.StartAsync();
        var source = new ReloadableConfiguration(TaqnyatTestServices.DefaultSettings());
        await using var services = TaqnyatTestServices.Build(fake.CreateHandler, b => b.AddOtp(), new ConfigurationBuilder().Add(source).Build());
        var sender = services.GetRequiredService<IOtpSender>();

        await sender.SendAsync(new SendOtpRequest { PhoneNumber = "0500000000", RequestId = "a" });
        source.Update("Taqnyat:Otp:DefaultLanguage", "English");
        await sender.SendAsync(new SendOtpRequest { PhoneNumber = "0500000000", RequestId = "b" });

        fake.Requests[0].Json!.AsArray().Single()!["lang"]!.GetValue<string>().ShouldBe("ar");
        fake.Requests[1].Json!.AsArray().Single()!["lang"]!.GetValue<string>().ShouldBe("en");
    }

    [Fact]
    public async Task A_missing_token_stops_the_application_at_start_up()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddOtp(), new() { ["Taqnyat:ApiToken"] = string.Empty });

        Should.Throw<OptionsValidationException>(() => h.Get<IStartupValidator>().Validate()).Message.ShouldContain("Taqnyat:Otp:ApiToken");
    }

    [Fact]
    public async Task Sms_and_otp_can_be_registered_together_and_each_validates_its_own_settings()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms().AddOtp(), new() { ["Taqnyat:Otp:Endpoint"] = "https://other.example/x" });

        var ex = Should.Throw<OptionsValidationException>(() => h.Get<IStartupValidator>().Validate());

        ex.Message.ShouldContain("Taqnyat:Otp:Endpoint");
        ex.Message.ShouldNotContain("Taqnyat:Sms");
    }

    [Fact]
    public async Task Logs_never_contain_the_api_key_the_code_the_request_id_or_the_number()
    {
        var logs = new CollectingLoggerProvider();
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddOtp(), loggerProvider: logs);

        await h.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = "0500000000", RequestId = "super-secret-request-id" });
        await h.Get<IOtpVerifier>().VerifyAsync(new VerifyOtpRequest { PhoneNumber = "0500000000", RequestId = "super-secret-request-id", Code = "424242" });
        h.State.Always(FakeRoute.Otp, SmsScenarios.ServerError(503));
        await h.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = "0500000000" });

        logs.Messages.ShouldNotBeEmpty();
        logs.Messages.ShouldAllBe(m =>
            !m.Contains("test-token") && !m.Contains("424242") && !m.Contains("super-secret-request-id")
            && !m.Contains("966500000000") && !m.Contains("0500000000"));
    }

    [Fact]
    public async Task Sms_and_otp_work_side_by_side_against_the_same_server()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms().AddOtp());

        var balance = await h.Get<Taqnyat.AspNetCore.Sms.Contracts.IAccountBalanceProvider>().GetBalanceAsync();
        var otp = await h.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = "0500000000" });

        balance.IsSuccess.ShouldBeTrue(balance.Error?.Message);
        otp.IsSuccess.ShouldBeTrue(otp.Error?.Message);
        h.Fake.Requests[0].Authorization.ShouldBe("Bearer test-token");
        h.Fake.Requests[1].Authorization.ShouldBeNull();
    }
}
