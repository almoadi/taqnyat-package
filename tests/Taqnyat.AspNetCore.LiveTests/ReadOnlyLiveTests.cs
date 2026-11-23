using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.DependencyInjection;
using Taqnyat.AspNetCore.Otp.Contracts;
using Taqnyat.AspNetCore.Sms.Contracts;

using Xunit.Abstractions;

namespace Taqnyat.AspNetCore.LiveTests;

/// <summary>
/// Free calls: reads, and requests the API must reject <i>before</i> sending anything. Run with
/// <c>TAQNYAT_LIVE=1 TAQNYAT_TOKEN=...</c>. Exchanges are recorded (sanitised) to <c>live-recordings/</c>.
/// </summary>
public class ReadOnlyLiveTests(ITestOutputHelper output)
{
    // The documented sample number; never a real subscriber. Used only for requests that are rejected before sending.
    private const string SampleNumber = "966500000000";

    [LiveFact]
    public async Task Platform_status_is_readable()
    {
        await using var live = LiveHarness.Create(b => b.AddSms());

        var result = await live.Get<IServiceStatusProvider>().GetStatusAsync();

        output.WriteLine($"{result} (recorded to {live.Sink.File})");
        result.IsSuccess.ShouldBeTrue(result.Error?.Message);
        result.Value.Description.ShouldNotBeNullOrWhiteSpace();
    }

    [LiveFact]
    public async Task Platform_status_needs_no_valid_credentials()
    {
        await using var live = LiveHarness.Create(b => b.AddSms(), tokenOverride: "invalid-token-for-testing");

        var result = await live.Get<IServiceStatusProvider>().GetStatusAsync();

        result.IsSuccess.ShouldBeTrue(result.Error?.Message);
    }

    [LiveFact]
    public async Task Balance_is_readable()
    {
        await using var live = LiveHarness.Create(b => b.AddSms());

        var result = await live.Get<IAccountBalanceProvider>().GetBalanceAsync();

        output.WriteLine(result.IsSuccess ? $"balance {result.Value.Balance} {result.Value.Currency}, status {result.Value.AccountStatus}, expires {result.Value.ExpiryDate}" : result.ToString());
        result.IsSuccess.ShouldBeTrue(result.Error?.Message);
        result.Value.Currency.ShouldNotBeNullOrWhiteSpace();
    }

    [LiveFact]
    public async Task Senders_are_listed()
    {
        await using var live = LiveHarness.Create(b => b.AddSms());

        var result = await live.Get<ISenderNameProvider>().GetSendersAsync();

        output.WriteLine(result.IsSuccess ? string.Join(", ", result.Value.Select(s => $"{s.Name} ({s.Status}, {s.DestinationName})")) : result.ToString());
        result.IsSuccess.ShouldBeTrue(result.Error?.Message);
    }

    [LiveFact]
    public async Task An_invalid_token_is_an_authentication_error()
    {
        await using var live = LiveHarness.Create(b => b.AddSms(), tokenOverride: "invalid-token-for-testing");

        var result = await live.Get<IAccountBalanceProvider>().GetBalanceAsync();

        output.WriteLine(result.ToString());
        result.IsSuccess.ShouldBeFalse();
        result.Error.Kind.ShouldBe(TaqnyatErrorKind.Authentication);
        result.Error.HttpStatusCode.ShouldBe(401);
    }

    [LiveFact]
    public async Task An_unknown_sender_is_rejected_before_anything_is_sent()
    {
        await using var live = LiveHarness.Create(b => b.AddSms());

        var result = await live.Get<ISmsSender>().SendAsync(new SendSmsRequest
        {
            Recipients = [SampleNumber],
            Body = "live test - must be rejected",
            Sender = $"NoSuch-{Guid.NewGuid():N}"[..14],
        });

        output.WriteLine(result.ToString());
        result.IsSuccess.ShouldBeFalse("an unregistered sender must never be accepted");
        result.Error.Kind.ShouldBe(TaqnyatErrorKind.InvalidSender);
        result.Error.VendorCode.ShouldBeOneOf(13, 14);
    }

    [LiveFact]
    public async Task An_unknown_delete_id_is_not_found()
    {
        await using var live = LiveHarness.Create(b => b.AddSms());

        var result = await live.Get<ISmsScheduler>().CancelAsync(new CancelScheduledSmsRequest(2_000_000_000 + Random.Shared.Next(1, 100_000_000)));

        output.WriteLine(result.ToString());
        result.IsSuccess.ShouldBeFalse();
        result.Error.Kind.ShouldBe(TaqnyatErrorKind.NotFound);
    }

    [LiveFact]
    public async Task An_invalid_api_key_is_code_1_on_the_otp_api()
    {
        await using var live = LiveHarness.Create(b => b.AddOtp(), new() { ["Taqnyat:Otp:DefaultSender"] = "Taqnyat" }, tokenOverride: "invalid-token-for-testing");

        var result = await live.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = SampleNumber, RequestId = $"live-{Guid.NewGuid():N}" });

        output.WriteLine($"{result} (recorded to {live.Sink.File})");
        result.IsSuccess.ShouldBeFalse();
        result.Error.Kind.ShouldBe(TaqnyatErrorKind.Authentication);
        result.Error.VendorCode.ShouldBe(1);
    }

    [LiveFact]
    public async Task Both_otp_body_shapes_are_probed_and_recorded()
    {
        // Documentation ambiguity: samples wrap the body in an array. Record how the API answers each shape.
        foreach (var wrap in new[] { "true", "false" })
        {
            await using var live = LiveHarness.Create(
                b => b.AddOtp(),
                new() { ["Taqnyat:Otp:WrapBodyInArray"] = wrap, ["Taqnyat:Otp:DefaultSender"] = "Taqnyat" },
                tokenOverride: "invalid-token-for-testing");

            var result = await live.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = SampleNumber, RequestId = $"probe-{wrap}" });

            output.WriteLine($"WrapBodyInArray={wrap}: {result} (recorded to {live.Sink.File})");
        }

        // The default (array, as documented) must be understood by the API.
        await using var documented = LiveHarness.Create(b => b.AddOtp(), new() { ["Taqnyat:Otp:DefaultSender"] = "Taqnyat" }, tokenOverride: "invalid-token-for-testing");
        var documentedResult = await documented.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = SampleNumber, RequestId = "probe-default" });
        documentedResult.Error!.VendorCode.ShouldBe(1);
    }
}
