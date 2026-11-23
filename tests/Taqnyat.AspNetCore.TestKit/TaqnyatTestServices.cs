using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Taqnyat.AspNetCore.DependencyInjection;
using Taqnyat.AspNetCore.TestKit.Server;

namespace Taqnyat.AspNetCore.TestKit;

/// <summary>Builds a real service provider (real DI, real options, real HttpClient pipeline) whose HTTP goes to a test double.</summary>
public static class TaqnyatTestServices
{
    /// <summary>Settings a typical test needs; override any of them through <c>settings</c>.</summary>
    public static Dictionary<string, string?> DefaultSettings(string token = "test-token") => new()
    {
        ["Taqnyat:ApiToken"] = token,
        ["Taqnyat:Http:Retry:BaseDelayMs"] = "1",
        ["Taqnyat:Sms:DefaultSender"] = "Taqnyat",
        ["Taqnyat:Otp:DefaultSender"] = "Taqnyat",
    };

    /// <summary>Routes all HTTP to the fake server.</summary>
    public static ServiceProvider Build(
        FakeTaqnyatServer fake,
        Action<ITaqnyatBuilder> addFeatures,
        Dictionary<string, string?>? settings = null,
        ILoggerProvider? loggerProvider = null) =>
        Build(fake.CreateHandler, addFeatures, settings, fake.State.ExpectedToken, loggerProvider);

    /// <summary>Routes all HTTP to any handler (for example one that simulates a dead network).</summary>
    public static ServiceProvider Build(
        Func<HttpMessageHandler> primaryHandler,
        Action<ITaqnyatBuilder> addFeatures,
        Dictionary<string, string?>? settings = null,
        string token = "test-token",
        ILoggerProvider? loggerProvider = null)
    {
        var values = DefaultSettings(token);
        foreach (var (key, value) in settings ?? new Dictionary<string, string?>())
        {
            values[key] = value;
        }

        return Build(primaryHandler, addFeatures, new ConfigurationBuilder().AddInMemoryCollection(values).Build(), loggerProvider);
    }

    /// <summary>Uses a caller-supplied configuration (for example a reloadable one).</summary>
    public static ServiceProvider Build(
        Func<HttpMessageHandler> primaryHandler,
        Action<ITaqnyatBuilder> addFeatures,
        IConfiguration configuration,
        ILoggerProvider? loggerProvider = null)
    {
        var services = new ServiceCollection();
        services.AddLogging(logging =>
        {
            logging.SetMinimumLevel(LogLevel.Trace);
            if (loggerProvider is not null)
            {
                logging.AddProvider(loggerProvider);
            }
        });

        addFeatures(services.AddTaqnyat(configuration));
        services.ConfigureHttpClientDefaults(client => client.ConfigurePrimaryHttpMessageHandler(primaryHandler));
        return services.BuildServiceProvider();
    }
}
