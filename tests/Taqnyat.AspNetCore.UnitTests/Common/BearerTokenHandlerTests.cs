using System.Net;

using Taqnyat.AspNetCore.Common.Auth;
using Taqnyat.AspNetCore.Common.Http;
using Taqnyat.AspNetCore.TestKit.Support;

namespace Taqnyat.AspNetCore.UnitTests.Common;

public class BearerTokenHandlerTests
{
    private static HttpClient CreateClient(StubTokenProvider tokens, StubHttpHandler inner, TaqnyatApi api = TaqnyatApi.Sms) =>
        new(new BearerTokenHandler(api, tokens) { InnerHandler = inner })
        {
            BaseAddress = new Uri("https://api.example.test/"),
        };

    [Fact]
    public async Task Adds_the_bearer_header_resolved_for_the_api()
    {
        var tokens = new StubTokenProvider("tok-123");
        var inner = StubHttpHandler.Returning(HttpStatusCode.OK);
        using var client = CreateClient(tokens, inner);

        await client.GetAsync("account/balance");

        inner.Requests.Single().Authorization.ShouldBe("Bearer tok-123");
        tokens.Requested.ShouldBe([TaqnyatApi.Sms]);
    }

    [Fact]
    public async Task Resolves_the_token_on_every_request_so_rotation_takes_effect()
    {
        var inner = StubHttpHandler.Returning(HttpStatusCode.OK);
        using var client = CreateClient(new StubTokenProvider("first", "second"), inner);

        await client.GetAsync("a");
        await client.GetAsync("b");

        inner.Requests.Select(r => r.Authorization).ShouldBe(["Bearer first", "Bearer second"]);
    }
}
