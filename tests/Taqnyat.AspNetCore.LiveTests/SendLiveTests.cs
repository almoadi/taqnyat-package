using Taqnyat.AspNetCore.DependencyInjection;
using Taqnyat.AspNetCore.Otp.Contracts;
using Taqnyat.AspNetCore.Sms.Contracts;

using Xunit.Abstractions;

namespace Taqnyat.AspNetCore.LiveTests;

/// <summary>
/// Sends real messages (they cost money). Run with <c>TAQNYAT_LIVE=1 TAQNYAT_LIVE_SEND=1 TAQNYAT_SENDER=...
/// TAQNYAT_TEST_RECIPIENT=...</c> using a number you own.
/// </summary>
public class SendLiveTests(ITestOutputHelper output)
{
    [LiveSendFact]
    public async Task A_real_sms_is_accepted()
    {
        await using var live = LiveHarness.Create(b => b.AddSms());

        var result = await live.Get<ISmsSender>().SendAsync(new SendSmsRequest
        {
            Recipients = [LiveSettings.Recipient!],
            Body = "Taqnyat.AspNetCore live test message",
        });

        output.WriteLine($"{result} (recorded to {live.Sink.File})");
        result.IsSuccess.ShouldBeTrue(result.Error?.Message);
        result.Value.Accepted.ShouldNotBeEmpty();
        result.Value.MessageId.ShouldBeGreaterThan(0);
    }

    [LiveSendFact]
    public async Task An_otp_is_sent_and_a_wrong_code_is_an_invalid_code_outcome()
    {
        await using var live = LiveHarness.Create(b => b.AddOtp());
        var requestId = $"live-{Guid.NewGuid():N}";

        var sent = await live.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = LiveSettings.Recipient!, RequestId = requestId });
        output.WriteLine($"send: {sent} (recorded to {live.Sink.File})");
        sent.IsSuccess.ShouldBeTrue(sent.Error?.Message);

        var checkedCode = await live.Get<IOtpVerifier>().VerifyAsync(new VerifyOtpRequest
        {
            PhoneNumber = LiveSettings.Recipient!,
            RequestId = requestId,
            Code = "000000",
        });
        output.WriteLine($"verify: {checkedCode}");
        checkedCode.IsSuccess.ShouldBeTrue(checkedCode.Error?.Message);
        checkedCode.Value.Status.ShouldBe(OtpVerificationStatus.InvalidCode);
    }

    [LiveSendFact]
    public async Task A_second_otp_with_the_same_request_id_reports_already_sent()
    {
        await using var live = LiveHarness.Create(b => b.AddOtp());
        var requestId = $"live-{Guid.NewGuid():N}";
        await live.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = LiveSettings.Recipient!, RequestId = requestId });

        var again = await live.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = LiveSettings.Recipient!, RequestId = requestId });

        output.WriteLine($"{again} (recorded to {live.Sink.File})");
        again.IsSuccess.ShouldBeFalse();
        again.Error.VendorCode.ShouldBe(7);
        again.Error.Details.ContainsKey("retryAfterSeconds").ShouldBeTrue("the JSON answer should say how long to wait; if not, adjust Taqnyat:Otp:ResponseRetryAfterProperties");
    }
}
