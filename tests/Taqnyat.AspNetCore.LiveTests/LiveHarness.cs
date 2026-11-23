using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Taqnyat.AspNetCore.DependencyInjection;

namespace Taqnyat.AspNetCore.LiveTests;

/// <summary>A service provider talking to the real API (no fakes), recording sanitised exchanges.</summary>
internal sealed class LiveHarness : IAsyncDisposable
{
    private LiveHarness(ServiceProvider services, RecordingSink sink)
    {
        Services = services;
        Sink = sink;
    }

    public ServiceProvider Services { get; }

    public RecordingSink Sink { get; }

    public T Get<T>()
        where T : notnull => Services.GetRequiredService<T>();

    public static LiveHarness Create(
        Action<ITaqnyatBuilder> features,
        Dictionary<string, string?>? overrides = null,
        string? tokenOverride = null)
    {
        var token = tokenOverride ?? LiveSettings.Token ?? "not-set";
        var settings = new Dictionary<string, string?>
        {
            ["Taqnyat:ApiToken"] = token,
            ["Taqnyat:Sms:DefaultSender"] = LiveSettings.Sender,
            ["Taqnyat:Otp:DefaultSender"] = LiveSettings.Sender,
        };

        if (LiveSettings.BaseUrl is { } baseUrl)
        {
            settings["Taqnyat:BaseUrl"] = baseUrl;
        }

        foreach (var (key, value) in overrides ?? [])
        {
            settings[key] = value;
        }

        // Real apps configure Taqnyat through any configuration source; environment variables such as
        // Taqnyat__Sms__Endpoints__Send are honoured too, on top of the settings above.
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .AddEnvironmentVariables()
            .AddInMemoryCollection(overrides ?? [])
            .Build();

        var sink = new RecordingSink(
            LiveSettings.RecordDirectory,
            [LiveSettings.Token, tokenOverride],
            [LiveSettings.Recipient]);

        var services = new ServiceCollection();
        services.AddLogging();
        features(services.AddTaqnyat(configuration));
        services.ConfigureHttpClientDefaults(client => client.AddHttpMessageHandler(() => new RecordingHandler(sink)));
        return new LiveHarness(services.BuildServiceProvider(), sink);
    }

    public ValueTask DisposeAsync() => Services.DisposeAsync();
}
