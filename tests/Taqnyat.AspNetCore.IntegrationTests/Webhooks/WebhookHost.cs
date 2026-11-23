using System.Net;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Taqnyat.AspNetCore.DependencyInjection;
using Taqnyat.AspNetCore.TestKit.Support;
using Taqnyat.AspNetCore.Webhooks;

namespace Taqnyat.AspNetCore.IntegrationTests.Webhooks;

/// <summary>What the test handler received.</summary>
internal sealed class HandlerLog
{
    public List<DeliveryStatusUpdate> Updates { get; } = [];

    public bool Fail { get; set; }
}

/// <summary>A handler with a scoped dependency, to prove handlers are resolved per request.</summary>
internal sealed class RecordingHandler(HandlerLog log, RecordingHandler.ScopedMarker marker) : IDeliveryStatusHandler
{
    public sealed class ScopedMarker;

    public Task HandleAsync(DeliveryStatusUpdate update, CancellationToken cancellationToken)
    {
        _ = marker;
        if (log.Fail)
        {
            throw new InvalidOperationException("database is down");
        }

        log.Updates.Add(update);
        return Task.CompletedTask;
    }
}

/// <summary>A real ASP.NET Core pipeline (TestServer) with the webhook mapped.</summary>
internal sealed class WebhookHost : IAsyncDisposable
{
    private readonly WebApplication _app;

    private WebhookHost(WebApplication app, HandlerLog log, ReloadableConfiguration configuration)
    {
        _app = app;
        Log = log;
        Configuration = configuration;
        Client = app.GetTestClient();
    }

    public HttpClient Client { get; }

    public HandlerLog Log { get; }

    public ReloadableConfiguration Configuration { get; }

    public static async Task<WebhookHost> StartAsync(Dictionary<string, string?> settings, ILoggerProvider? logs = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        if (logs is not null)
        {
            builder.Logging.SetMinimumLevel(LogLevel.Trace).AddProvider(logs);
        }

        var configuration = new ReloadableConfiguration(settings);
        ((IConfigurationBuilder)builder.Configuration).Add(configuration);

        var log = new HandlerLog();
        builder.Services.AddSingleton(log);
        builder.Services.AddScoped<RecordingHandler.ScopedMarker>();
        builder.Services.AddTaqnyat(builder.Configuration).AddWebhooks<RecordingHandler>();

        var app = builder.Build();

        // lets a test pretend to be a given caller address
        app.Use((context, next) =>
        {
            if (context.Request.Headers.TryGetValue("X-Test-Caller", out var caller))
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse(caller.ToString());
            }

            return next();
        });
        app.MapTaqnyatWebhook();
        await app.StartAsync();
        return new WebhookHost(app, log, configuration);
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _app.StopAsync();
        await _app.DisposeAsync();
    }
}
