using Microsoft.Extensions.DependencyInjection;

using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.DependencyInjection;
using Taqnyat.AspNetCore.Otp.Contracts;
using Taqnyat.AspNetCore.TestKit;
using Taqnyat.AspNetCore.TestKit.Documented;
using Taqnyat.AspNetCore.TestKit.Scenarios;
using Taqnyat.AspNetCore.TestKit.Server;
using Taqnyat.AspNetCore.TestKit.Support;

namespace Taqnyat.AspNetCore.IntegrationTests.Otp;

/// <summary>
/// The "handle every status in the docs" matrix for OTP: every documented result code, as JSON and as a bare code,
/// for both operations - plus every HTTP status and transport failure.
/// </summary>
public class OtpStatusCoverageTests
{
    private static readonly SendOtpRequest Send = new() { PhoneNumber = "0500000000", RequestId = "r1" };
    private static readonly VerifyOtpRequest Verify = new() { PhoneNumber = "0500000000", RequestId = "r1", Code = "1234" };

    public static TheoryData<int, bool> CodesAndFormats()
    {
        var data = new TheoryData<int, bool>();
        foreach (var code in DocumentedOtpResults.Codes)
        {
            data.Add(code, true);
            data.Add(code, false);
        }

        return data;
    }

    public static TheoryData<string, int, TaqnyatErrorKind, bool> HttpStatuses()
    {
        (int Status, TaqnyatErrorKind Kind, bool Transient)[] statuses =
        [
            (401, TaqnyatErrorKind.Authentication, false),
            (403, TaqnyatErrorKind.Authentication, false),
            (404, TaqnyatErrorKind.NotFound, false),
            (405, TaqnyatErrorKind.MethodNotAllowed, false),
            (408, TaqnyatErrorKind.Timeout, true),
            (429, TaqnyatErrorKind.RateLimited, true),
            (500, TaqnyatErrorKind.ServiceUnavailable, true),
            (502, TaqnyatErrorKind.ServiceUnavailable, true),
            (503, TaqnyatErrorKind.ServiceUnavailable, true),
            (504, TaqnyatErrorKind.ServiceUnavailable, true),
        ];

        var data = new TheoryData<string, int, TaqnyatErrorKind, bool>();
        foreach (var operation in new[] { "send", "verify" })
        {
            foreach (var (status, kind, transient) in statuses)
            {
                data.Add(operation, status, kind, transient);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(CodesAndFormats))]
    public async Task Every_documented_result_code_is_interpreted_for_sending(int code, bool asJson)
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddOtp());
        h.State.Enqueue(FakeRoute.Otp, OtpScenarios.Result(code, asJson));
        var expected = ExpectedOtpClassification.ForSend(code);

        var result = await h.Get<IOtpSender>().SendAsync(Send);

        result.IsSuccess.ShouldBe(expected.IsSuccess);
        if (expected.IsSuccess)
        {
            result.Value!.RequestId.ShouldBe("r1");
        }
        else
        {
            result.Error!.Kind.ShouldBe(expected.ErrorKind!.Value);
            result.Error.IsTransient.ShouldBe(expected.Transient);
            result.Error.VendorCode.ShouldBe(code);
        }
    }

    [Theory]
    [MemberData(nameof(CodesAndFormats))]
    public async Task Every_documented_result_code_is_interpreted_for_verifying(int code, bool asJson)
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddOtp());
        h.State.Enqueue(FakeRoute.Otp, OtpScenarios.Result(code, asJson));
        var expected = ExpectedOtpClassification.ForVerify(code);

        var result = await h.Get<IOtpVerifier>().VerifyAsync(Verify);

        result.IsSuccess.ShouldBe(expected.IsSuccess);
        if (expected.IsSuccess)
        {
            result.Value!.Status.ShouldBe(expected.Status!.Value);
        }
        else
        {
            result.Error!.Kind.ShouldBe(expected.ErrorKind!.Value);
            result.Error.IsTransient.ShouldBe(expected.Transient);
            result.Error.VendorCode.ShouldBe(code);
        }
    }

    [Theory]
    [MemberData(nameof(HttpStatuses))]
    public async Task Every_http_status_is_classified_and_never_retried(string operation, int status, TaqnyatErrorKind kind, bool transient)
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddOtp());
        h.State.Always(FakeRoute.Otp, SmsScenarios.Status(status, $$"""{"statusCode":{{status}},"message":"boom"}"""));

        var error = operation == "send"
            ? (await h.Get<IOtpSender>().SendAsync(Send)).Error
            : (await h.Get<IOtpVerifier>().VerifyAsync(Verify)).Error;

        error.ShouldNotBeNull();
        error.Kind.ShouldBe(kind);
        error.IsTransient.ShouldBe(transient);
        error.HttpStatusCode.ShouldBe(status);
        h.Fake.Requests.Count.ShouldBe(1, "generating or checking a code must never be retried automatically");
    }

    [Fact]
    public async Task A_slow_server_becomes_a_transient_timeout()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddOtp(), new() { ["Taqnyat:Http:TimeoutSeconds"] = "1" });
        h.State.Enqueue(FakeRoute.Otp, OtpScenarios.Result(5) with { Delay = TimeSpan.FromSeconds(5) });

        var error = (await h.Get<IOtpSender>().SendAsync(Send)).Error;

        error!.Kind.ShouldBe(TaqnyatErrorKind.Timeout);
        error.IsTransient.ShouldBeTrue();
    }

    [Fact]
    public async Task A_dead_network_is_a_transient_network_error_without_retries()
    {
        var dead = StubHttpHandler.Throwing(new HttpRequestException("no route to host"));
        await using var services = TaqnyatTestServices.Build(() => dead, b => b.AddOtp());

        var error = (await services.GetService<IOtpVerifier>()!.VerifyAsync(Verify)).Error;

        error!.Kind.ShouldBe(TaqnyatErrorKind.Network);
        error.IsTransient.ShouldBeTrue();
        dead.Requests.Count.ShouldBe(1);
    }

    [Fact]
    public void The_matrix_covers_every_documented_code()
    {
        CodesAndFormats().Select(row => (int)row[0]).Distinct().Order().ShouldBe(DocumentedOtpResults.Codes.Order());
    }
}
