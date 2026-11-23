using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.DependencyInjection;
using Taqnyat.AspNetCore.Otp.Contracts;
using Taqnyat.AspNetCore.TestKit;
using Taqnyat.AspNetCore.TestKit.Scenarios;
using Taqnyat.AspNetCore.TestKit.Server;

namespace Taqnyat.AspNetCore.IntegrationTests.Otp;

/// <summary>The real send → verify journey through DI, options, HTTP and the fake Verify API.</summary>
public class OtpFlowTests
{
    private static Task<TaqnyatHarness> Start(Dictionary<string, string?>? settings = null) =>
        TaqnyatHarness.StartAsync(b => b.AddOtp(), settings);

    [Fact]
    public async Task Send_posts_the_documented_body_with_the_token_as_api_key_and_no_authorization_header()
    {
        await using var h = await Start();

        var result = await h.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = "0500000000", RequestId = "login-1", Note = "hi" });

        result.IsSuccess.ShouldBeTrue(result.Error?.Message);
        result.Value.RequestId.ShouldBe("login-1");
        result.Value.Message.ShouldBe("Activation code sent successfully.");

        var request = h.Fake.Requests.Single();
        request.Method.ShouldBe("POST");
        request.Path.ShouldBe("/verify.php");
        request.Authorization.ShouldBeNull("the OTP API takes the token in the body");
        request.Query.ShouldBeEmpty();
        var body = request.Json!.AsArray().Single()!; // documented samples wrap the object in an array
        body["apiKey"]!.GetValue<string>().ShouldBe("test-token");
        body["numbers"]!.AsArray().Select(n => n!.GetValue<string>()).ShouldBe(["966500000000"]);
        body["method"]!.GetValue<string>().ShouldBe("sms");
        body["sender"]!.GetValue<string>().ShouldBe("Taqnyat");
        body["lang"]!.GetValue<string>().ShouldBe("ar");
        body["requestId"]!.GetValue<string>().ShouldBe("login-1");
        body["note"]!.GetValue<string>().ShouldBe("hi");
        body["returnJson"]!.GetValue<int>().ShouldBe(1);
        body.AsObject().ContainsKey("activeKey").ShouldBeFalse();
    }

    [Fact]
    public async Task Send_generates_a_request_id_when_none_is_given()
    {
        await using var h = await Start();

        var result = await h.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = "0500000000" });

        result.Value!.RequestId.Length.ShouldBe(32);
        h.Fake.Requests.Single().Json!.AsArray().Single()!["requestId"]!.GetValue<string>().ShouldBe(result.Value.RequestId);
    }

    [Fact]
    public async Task The_array_wrapper_can_be_switched_off_by_settings()
    {
        await using var h = await Start(new() { ["Taqnyat:Otp:WrapBodyInArray"] = "false" });

        var result = await h.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = "0500000000", RequestId = "r" });

        result.IsSuccess.ShouldBeTrue(result.Error?.Message);
        h.Fake.Requests.Single().Json.ShouldBeOfType<System.Text.Json.Nodes.JsonObject>();
    }

    [Fact]
    public async Task Plain_text_answers_work_when_json_is_switched_off()
    {
        await using var h = await Start(new() { ["Taqnyat:Otp:ReturnJson"] = "false" });
        var otp = h.Get<IOtpSender>();

        var sent = await otp.SendAsync(new SendOtpRequest { PhoneNumber = "0500000000", RequestId = "r" });
        var verified = await h.Get<IOtpVerifier>().VerifyAsync(new VerifyOtpRequest { PhoneNumber = "0500000000", RequestId = "r", Code = "1234" });

        sent.IsSuccess.ShouldBeTrue(sent.Error?.Message);
        verified.Value!.Status.ShouldBe(OtpVerificationStatus.Verified);
        h.Fake.Requests.ShouldAllBe(r => r.Json!.AsArray().Single()!.AsObject().ContainsKey("returnJson") == false);
    }

    [Fact]
    public async Task The_whole_journey_wrong_code_then_right_code_then_again()
    {
        await using var h = await Start();
        var sender = h.Get<IOtpSender>();
        var verifier = h.Get<IOtpVerifier>();
        var sent = await sender.SendAsync(new SendOtpRequest { PhoneNumber = "+966500000000", Language = OtpLanguage.English });
        VerifyOtpRequest Check(string code) => new() { PhoneNumber = "0500000000", RequestId = sent.Value!.RequestId, Code = code };

        var wrong = await verifier.VerifyAsync(Check("9999"));
        var right = await verifier.VerifyAsync(Check("1234"));
        var again = await verifier.VerifyAsync(Check("1234"));

        wrong.IsSuccess.ShouldBeTrue(wrong.Error?.Message);
        wrong.Value.Status.ShouldBe(OtpVerificationStatus.InvalidCode);
        wrong.Value.IsVerified.ShouldBeFalse();
        right.Value!.Status.ShouldBe(OtpVerificationStatus.Verified);
        right.Value.IsVerified.ShouldBeTrue();
        again.Value!.Status.ShouldBe(OtpVerificationStatus.AlreadyVerified);
        again.Value.IsVerified.ShouldBeTrue();

        var check = h.Fake.Requests[1].Json!.AsArray().Single()!;
        check["activeKey"]!.GetValue<string>().ShouldBe("9999");
        check["lang"]!.GetValue<string>().ShouldBe("ar", "the verify request did not choose a language, so the default applies");
        h.Fake.Requests[0].Json!.AsArray().Single()!["lang"]!.GetValue<string>().ShouldBe("en");
    }

    [Fact]
    public async Task Too_many_wrong_codes_exhaust_the_attempts()
    {
        await using var h = await Start();
        h.State.OtpMaxAttempts = 2;
        var sent = await h.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = "0500000000" });
        VerifyOtpRequest Check(string code) => new() { PhoneNumber = "0500000000", RequestId = sent.Value!.RequestId, Code = code };
        var verifier = h.Get<IOtpVerifier>();

        (await verifier.VerifyAsync(Check("1"))).Value!.Status.ShouldBe(OtpVerificationStatus.InvalidCode);
        (await verifier.VerifyAsync(Check("2"))).Value!.Status.ShouldBe(OtpVerificationStatus.InvalidCode);
        (await verifier.VerifyAsync(Check("3"))).Value!.Status.ShouldBe(OtpVerificationStatus.AttemptsExhausted);
        (await verifier.VerifyAsync(Check("1234"))).Value!.Status.ShouldBe(OtpVerificationStatus.AttemptsExhausted);
    }

    [Fact]
    public async Task Sending_again_with_the_same_request_id_reports_already_sent_with_the_wait_time()
    {
        await using var h = await Start();
        var sender = h.Get<IOtpSender>();
        await sender.SendAsync(new SendOtpRequest { PhoneNumber = "0500000000", RequestId = "same" });

        var second = await sender.SendAsync(new SendOtpRequest { PhoneNumber = "0500000000", RequestId = "same" });

        second.Error!.Kind.ShouldBe(TaqnyatErrorKind.RateLimited);
        second.Error.IsTransient.ShouldBeTrue();
        second.Error.VendorCode.ShouldBe(7);
        second.Error.Details["retryAfterSeconds"].ShouldBe("60");
    }

    [Fact]
    public async Task Sending_to_an_already_verified_request_is_a_conflict()
    {
        await using var h = await Start();
        await h.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = "0500000000", RequestId = "done" });
        await h.Get<IOtpVerifier>().VerifyAsync(new VerifyOtpRequest { PhoneNumber = "0500000000", RequestId = "done", Code = "1234" });

        var again = await h.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = "0500000000", RequestId = "done" });

        again.Error!.Kind.ShouldBe(TaqnyatErrorKind.Conflict);
        again.Error.VendorCode.ShouldBe(13);
    }

    [Fact]
    public async Task A_wrong_api_key_is_an_authentication_error()
    {
        await using var h = await Start(new() { ["Taqnyat:ApiToken"] = "wrong" });

        var result = await h.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = "0500000000" });

        result.Error!.Kind.ShouldBe(TaqnyatErrorKind.Authentication);
        result.Error.VendorCode.ShouldBe(1);
    }

    [Fact]
    public async Task An_unauthorised_sender_surfaces_as_the_documented_unknown_error()
    {
        await using var h = await Start();

        var result = await h.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = "0500000000", Sender = "Stranger" });

        result.Error!.Kind.ShouldBe(TaqnyatErrorKind.Unknown);
        result.Error.VendorCode.ShouldBe(6);
    }

    [Fact]
    public async Task No_balance_is_reported_as_insufficient_balance()
    {
        await using var h = await Start();
        h.State.Balance = 0;

        var result = await h.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = "0500000000" });

        result.Error!.Kind.ShouldBe(TaqnyatErrorKind.InsufficientBalance);
        result.Error.VendorCode.ShouldBe(4);
    }

    [Fact]
    public async Task Numbers_the_service_does_not_accept_are_rejected_before_any_request()
    {
        await using var h = await Start();

        var result = await h.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = "447700900123" });

        result.Error!.Kind.ShouldBe(TaqnyatErrorKind.InvalidRecipient);
        h.Fake.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task With_the_prefix_rule_off_the_server_rejects_foreign_numbers_with_code_3()
    {
        await using var h = await Start(new() { ["Taqnyat:Otp:RequiredNumberPrefix"] = string.Empty });

        var result = await h.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = "447700900123" });

        result.Error!.Kind.ShouldBe(TaqnyatErrorKind.InvalidRecipient);
        result.Error.VendorCode.ShouldBe(3);
        h.Fake.Requests.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Verify_failures_before_sending_report_a_wrong_code_for_an_unknown_request()
    {
        await using var h = await Start();

        var result = await h.Get<IOtpVerifier>().VerifyAsync(new VerifyOtpRequest { PhoneNumber = "0500000000", RequestId = "never-sent", Code = "1234" });

        result.Value!.Status.ShouldBe(OtpVerificationStatus.InvalidCode);
    }

    [Fact]
    public async Task Garbage_and_empty_answers_are_invalid_responses()
    {
        await using var h = await Start();
        var sender = h.Get<IOtpSender>();

        h.State.Enqueue(FakeRoute.Otp, new FakeResponse(200, "this is not a result", "text/plain"));
        (await sender.SendAsync(new SendOtpRequest { PhoneNumber = "0500000000" })).Error!.Kind.ShouldBe(TaqnyatErrorKind.InvalidResponse);

        h.State.Enqueue(FakeRoute.Otp, new FakeResponse(200, string.Empty));
        (await sender.SendAsync(new SendOtpRequest { PhoneNumber = "0500000000" })).Error!.Kind.ShouldBe(TaqnyatErrorKind.InvalidResponse);

        h.State.Enqueue(FakeRoute.Otp, new FakeResponse(200, """{"hello":"world"}"""));
        (await sender.SendAsync(new SendOtpRequest { PhoneNumber = "0500000000" })).Error!.Kind.ShouldBe(TaqnyatErrorKind.InvalidResponse);
    }

    [Fact]
    public async Task An_unrecognised_result_code_is_preserved()
    {
        await using var h = await Start();
        h.State.Enqueue(FakeRoute.Otp, OtpScenarios.Result(new TestKit.Documented.DocumentedError(42, "brand new")));

        var error = (await h.Get<IOtpSender>().SendAsync(new SendOtpRequest { PhoneNumber = "0500000000" })).Error!;

        error.Kind.ShouldBe(TaqnyatErrorKind.Unknown);
        error.VendorCode.ShouldBe(42);
        error.Message.ShouldBe("brand new");
    }

    [Fact]
    public async Task A_documented_code_carried_by_an_error_status_is_still_honoured()
    {
        await using var h = await Start();
        h.State.Enqueue(FakeRoute.Otp, new FakeResponse(400, """{"code":11,"message":"Activation code is incorrect."}"""));

        var result = await h.Get<IOtpVerifier>().VerifyAsync(new VerifyOtpRequest { PhoneNumber = "0500000000", RequestId = "r", Code = "0000" });

        result.Value!.Status.ShouldBe(OtpVerificationStatus.InvalidCode);
    }
}
