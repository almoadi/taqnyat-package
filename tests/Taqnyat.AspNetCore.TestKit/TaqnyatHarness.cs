using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Taqnyat.AspNetCore.DependencyInjection;
using Taqnyat.AspNetCore.TestKit.Server;

namespace Taqnyat.AspNetCore.TestKit;

/// <summary>A fake Taqnyat server plus a real service provider wired to it; dispose to tear both down.</summary>
public sealed class TaqnyatHarness : IAsyncDisposable
{
    private TaqnyatHarness(FakeTaqnyatServer fake, ServiceProvider services)
    {
        Fake = fake;
        Services = services;
    }

    public FakeTaqnyatServer Fake { get; }

    public FakeTaqnyatState State => Fake.State;

    public ServiceProvider Services { get; }

    public T Get<T>()
        where T : notnull => Services.GetRequiredService<T>();

    public static async Task<TaqnyatHarness> StartAsync(
        Action<ITaqnyatBuilder> features,
        Dictionary<string, string?>? settings = null,
        ILoggerProvider? loggerProvider = null)
    {
        var fake = await FakeTaqnyatServer.StartAsync();
        return new TaqnyatHarness(fake, TaqnyatTestServices.Build(fake, features, settings, loggerProvider));
    }

    public async ValueTask DisposeAsync()
    {
        await Services.DisposeAsync();
        await Fake.DisposeAsync();
    }
}
