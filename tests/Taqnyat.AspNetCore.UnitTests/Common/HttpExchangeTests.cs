using System.Net;

using Taqnyat.AspNetCore.Common.Http;
using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.TestKit.Support;

namespace Taqnyat.AspNetCore.UnitTests.Common;

public class HttpExchangeTests
{
    private static async Task<TaqnyatResult<RawHttpResponse>> Send(StubHttpHandler handler, CancellationToken ct = default)
    {
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.example.test/") };
        using var request = new HttpRequestMessage(HttpMethod.Get, "ping");
        return await HttpExchange.SendAsync(client, request, ct);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.Created)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Any_http_response_is_a_success_carrying_status_and_body(HttpStatusCode status)
    {
        var result = await Send(StubHttpHandler.Returning(status, "{\"a\":1}"));

        result.IsSuccess.ShouldBeTrue();
        result.Value.StatusCode.ShouldBe(status);
        result.Value.Body.ShouldBe("{\"a\":1}");
    }

    [Fact]
    public async Task Connection_failure_becomes_a_transient_network_error()
    {
        var result = await Send(StubHttpHandler.Throwing(new HttpRequestException("connection refused")));

        result.IsSuccess.ShouldBeFalse();
        result.Error.Kind.ShouldBe(TaqnyatErrorKind.Network);
        result.Error.IsTransient.ShouldBeTrue();
    }

    [Fact]
    public async Task Http_client_timeout_becomes_a_transient_timeout_error()
    {
        var result = await Send(StubHttpHandler.Throwing(new TaskCanceledException("timed out")));

        result.IsSuccess.ShouldBeFalse();
        result.Error.Kind.ShouldBe(TaqnyatErrorKind.Timeout);
        result.Error.IsTransient.ShouldBeTrue();
    }

    [Fact]
    public async Task Caller_cancellation_is_not_swallowed()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() => Send(
            new StubHttpHandler((_, ct) => Task.FromCanceled<HttpResponseMessage>(ct)), cts.Token));
    }
}
