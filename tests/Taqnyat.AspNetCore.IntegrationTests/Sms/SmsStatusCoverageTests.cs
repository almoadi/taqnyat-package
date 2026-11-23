using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.DependencyInjection;
using Taqnyat.AspNetCore.Sms.Contracts;
using Taqnyat.AspNetCore.TestKit;
using Taqnyat.AspNetCore.TestKit.Documented;
using Taqnyat.AspNetCore.TestKit.Scenarios;
using Taqnyat.AspNetCore.TestKit.Server;

namespace Taqnyat.AspNetCore.IntegrationTests.Sms;

/// <summary>
/// The "handle every status in the docs" matrix, end to end: every documented HTTP status on every operation, and
/// every documented error code - with and without the optional <c>errorCode</c> field - on every sending operation.
/// </summary>
public class SmsStatusCoverageTests
{
    private static readonly string[] AllOperations = [.. SmsOperations.All.Select(o => o.Name)];
    private static readonly string[] SendingOperations = ["send", "send-template", "schedule"];

    public static TheoryData<string, int, TaqnyatErrorKind, bool> HttpStatuses()
    {
        (int Status, TaqnyatErrorKind Kind, bool Transient)[] statuses =
        [
            (401, TaqnyatErrorKind.Authentication, false),      // documented
            (405, TaqnyatErrorKind.MethodNotAllowed, false),    // documented
            (403, TaqnyatErrorKind.Authentication, false),
            (404, TaqnyatErrorKind.NotFound, false),
            (408, TaqnyatErrorKind.Timeout, true),
            (429, TaqnyatErrorKind.RateLimited, true),
            (500, TaqnyatErrorKind.ServiceUnavailable, true),
            (502, TaqnyatErrorKind.ServiceUnavailable, true),
            (503, TaqnyatErrorKind.ServiceUnavailable, true),
            (504, TaqnyatErrorKind.ServiceUnavailable, true),
        ];

        var data = new TheoryData<string, int, TaqnyatErrorKind, bool>();
        foreach (var operation in AllOperations)
        {
            foreach (var (status, kind, transient) in statuses)
            {
                data.Add(operation, status, kind, transient);
            }
        }

        return data;
    }

    public static TheoryData<string, int, string, bool> DocumentedErrors()
    {
        var data = new TheoryData<string, int, string, bool>();
        foreach (var operation in SendingOperations)
        {
            foreach (var row in DocumentedSmsErrors.All)
            {
                data.Add(operation, row.Code, row.Message, true);
                data.Add(operation, row.Code, row.Message, false);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(HttpStatuses))]
    public async Task Every_http_status_is_classified_on_every_operation(string operation, int status, TaqnyatErrorKind kind, bool transient)
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms());
        var op = SmsOperations.Named(operation);
        h.State.Always(op.Route, SmsScenarios.Status(status, $$"""{"statusCode":{{status}},"message":"boom"}"""));

        var error = await op.Invoke(h.Services);

        error.ShouldNotBeNull();
        error.Kind.ShouldBe(kind);
        error.IsTransient.ShouldBe(transient);
        error.HttpStatusCode.ShouldBe(status);
        error.Message.ShouldBe("boom");
    }

    [Theory]
    [MemberData(nameof(DocumentedErrors))]
    public async Task Every_documented_error_code_is_handled_end_to_end(string operation, int code, string message, bool includeErrorCode)
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms());
        var op = SmsOperations.Named(operation);
        h.State.Enqueue(op.Route, SmsScenarios.Error(new DocumentedError(code, message), includeErrorCode));

        var error = await op.Invoke(h.Services);

        error.ShouldNotBeNull();
        error.VendorCode.ShouldBe(code);
        error.Kind.ShouldBe(ExpectedSmsClassification.Kind(code));
        error.IsTransient.ShouldBe(ExpectedSmsClassification.IsTransient(code));
        error.HttpStatusCode.ShouldBe(400);
        error.Message.ShouldBe(message);
    }

    [Theory]
    [InlineData("senders")]
    [InlineData("balance")]
    public async Task Read_operations_also_classify_documented_errors(string operation)
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms());
        var op = SmsOperations.Named(operation);
        h.State.Enqueue(op.Route, SmsScenarios.Error(new DocumentedError(101, "sending by API is disabled"), includeErrorCode: false));

        var error = await op.Invoke(h.Services);

        error!.Kind.ShouldBe(TaqnyatErrorKind.AccountRestricted);
        error.VendorCode.ShouldBe(101);
    }

    [Fact]
    public async Task Cancel_422_invalid_delete_key_is_not_found()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms());
        h.State.Enqueue(FakeRoute.CancelScheduled, SmsScenarios.InvalidDeleteKey());

        var error = await SmsOperations.Named("cancel").Invoke(h.Services);

        error!.Kind.ShouldBe(TaqnyatErrorKind.NotFound);
        error.HttpStatusCode.ShouldBe(422);
        error.Message.ShouldBe("Invalid deleteKey");
    }

    [Fact]
    public async Task Status_400_is_a_notice_not_an_error_but_other_failures_are_errors()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms());
        h.State.Enqueue(FakeRoute.SystemStatus, SmsScenarios.Maintenance());
        var maintenance = await h.Get<IServiceStatusProvider>().GetStatusAsync();
        maintenance.IsSuccess.ShouldBeTrue();
        maintenance.Value.IsOperational.ShouldBeFalse();

        h.State.Enqueue(FakeRoute.SystemStatus, SmsScenarios.Status(400, "{}"));
        var noStatusObject = await h.Get<IServiceStatusProvider>().GetStatusAsync();
        noStatusObject.IsSuccess.ShouldBeFalse();
    }

    [Theory]
    [InlineData("send")]
    [InlineData("schedule")]
    [InlineData("cancel")]
    [InlineData("balance")]
    [InlineData("senders")]
    public async Task Garbage_or_empty_success_bodies_are_invalid_responses(string operation)
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms());
        var op = SmsOperations.Named(operation);

        h.State.Enqueue(op.Route, SmsScenarios.SuccessWithGarbageBody());
        (await op.Invoke(h.Services))!.Kind.ShouldBe(TaqnyatErrorKind.InvalidResponse);

        h.State.Enqueue(op.Route, SmsScenarios.SuccessWithEmptyBody());
        (await op.Invoke(h.Services))!.Kind.ShouldBe(TaqnyatErrorKind.InvalidResponse);
    }

    [Fact]
    public async Task A_non_json_gateway_error_page_is_still_classified_by_status()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms());
        h.State.Always(FakeRoute.SendMessages, SmsScenarios.HtmlGatewayError());

        var error = await SmsOperations.Named("send").Invoke(h.Services);

        error!.Kind.ShouldBe(TaqnyatErrorKind.ServiceUnavailable);
        error.IsTransient.ShouldBeTrue();
        error.HttpStatusCode.ShouldBe(502);
    }

    [Fact]
    public async Task An_unknown_error_code_is_preserved_not_lost()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms());
        h.State.Enqueue(FakeRoute.SendMessages, SmsScenarios.Error(new DocumentedError(777, "new vendor error"), includeErrorCode: true));

        var error = await SmsOperations.Named("send").Invoke(h.Services);

        error!.Kind.ShouldBe(TaqnyatErrorKind.Unknown);
        error.VendorCode.ShouldBe(777);
        error.Message.ShouldBe("new vendor error");
    }

    [Fact]
    public async Task A_slow_server_becomes_a_transient_timeout()
    {
        await using var h = await TaqnyatHarness.StartAsync(b => b.AddSms(), new() { ["Taqnyat:Http:TimeoutSeconds"] = "1" });
        h.State.Enqueue(FakeRoute.SendMessages, SmsScenarios.Slow(TimeSpan.FromSeconds(5)));

        var error = await SmsOperations.Named("send").Invoke(h.Services);

        error!.Kind.ShouldBe(TaqnyatErrorKind.Timeout);
        error.IsTransient.ShouldBeTrue();
    }

    [Fact]
    public async Task A_dead_network_is_a_transient_network_error()
    {
        var dead = TestKit.Support.StubHttpHandler.Throwing(new HttpRequestException("no route to host"));
        await using var services = TaqnyatTestServices.Build(() => dead, b => b.AddSms());

        var error = await SmsOperations.Named("send").Invoke(services);

        error!.Kind.ShouldBe(TaqnyatErrorKind.Network);
        error.IsTransient.ShouldBeTrue();
        dead.Requests.Count.ShouldBe(1, "sending must never be retried automatically");
    }

    [Fact]
    public void Operation_matrix_covers_every_public_sms_operation() =>
        AllOperations.Order().ShouldBe(["balance", "cancel", "schedule", "send", "send-template", "senders", "status"]);
}
