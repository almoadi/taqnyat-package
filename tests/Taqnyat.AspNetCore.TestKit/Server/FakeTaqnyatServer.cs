using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Taqnyat.AspNetCore.TestKit.Server;

/// <summary>
/// An in-process fake of api.taqnyat.sa hosted on ASP.NET Core's <see cref="TestServer"/>. Point an
/// <see cref="HttpClient"/> at <see cref="CreateHandler"/> and use <see cref="State"/> to script outcomes
/// and to inspect what was sent.
/// </summary>
public sealed class FakeTaqnyatServer : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly TestServer _server;

    private FakeTaqnyatServer(WebApplication app, FakeTaqnyatState state)
    {
        _app = app;
        _server = app.GetTestServer();
        State = state;
    }

    public FakeTaqnyatState State { get; }

    public IReadOnlyList<CapturedRequest> Requests => State.Requests;

    public static async Task<FakeTaqnyatServer> StartAsync(FakeTaqnyatState? state = null)
    {
        state ??= new FakeTaqnyatState();

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();

        var app = builder.Build();
        app.Use(async (ctx, next) =>
        {
            ctx.Request.EnableBuffering();
            using var reader = new StreamReader(ctx.Request.Body, leaveOpen: true);
            var body = await reader.ReadToEndAsync(ctx.RequestAborted);
            ctx.Request.Body.Position = 0;
            ctx.Items[FakeTaqnyatEndpoints.BodyItemKey] = body;

            state.Capture(new CapturedRequest(
                ctx.Request.Method,
                ctx.Request.Path.Value ?? string.Empty,
                ctx.Request.QueryString.Value ?? string.Empty,
                ctx.Request.Headers.Authorization.ToString() is { Length: > 0 } auth ? auth : null,
                body.Length == 0 ? null : body));
            await next();
        });
        FakeTaqnyatEndpoints.Map(app, state);

        await app.StartAsync();
        return new FakeTaqnyatServer(app, state);
    }

    /// <summary>A handler that routes every request to the fake, whatever host it names.</summary>
    public HttpMessageHandler CreateHandler() => _server.CreateHandler();

    public async ValueTask DisposeAsync()
    {
        await _app.StopAsync();
        await _app.DisposeAsync();
    }
}
