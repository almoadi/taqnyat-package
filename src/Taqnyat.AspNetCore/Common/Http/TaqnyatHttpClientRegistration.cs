using System.Net.Http.Headers;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Auth;
using Taqnyat.AspNetCore.Common.Configuration;

namespace Taqnyat.AspNetCore.Common.Http;

/// <summary>Registers a named <see cref="HttpClient"/> whose address, timeout and retry policy come from options.</summary>
internal static class TaqnyatHttpClientRegistration
{
    private static readonly string ClientVersion =
        typeof(TaqnyatHttpClientRegistration).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    public static IHttpClientBuilder Add(IServiceCollection services, string clientName, TaqnyatApi api, bool sendBearerHeader)
    {
        var builder = services.AddHttpClient(
            clientName,
            (provider, client) => Configure(provider.GetRequiredService<IOptionsMonitor<TaqnyatOptions>>().CurrentValue, client));

        builder.AddResilienceHandler(
            $"{clientName}-resilience",
            (pipeline, context) =>
            {
                var retry = context.ServiceProvider.GetRequiredService<IOptionsMonitor<TaqnyatOptions>>().CurrentValue.Http.Retry;
                HttpResilience.Configure(pipeline, retry);
            });

        if (sendBearerHeader)
        {
            builder.AddHttpMessageHandler(
                provider => new BearerTokenHandler(api, provider.GetRequiredService<IApiTokenProvider>()));
        }

        return builder;
    }

    private static void Configure(TaqnyatOptions options, HttpClient client)
    {
        var baseUrl = options.BaseUrl.EndsWith('/') ? options.BaseUrl : options.BaseUrl + "/";
        client.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
        client.Timeout = TimeSpan.FromSeconds(options.Http.TimeoutSeconds);
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Taqnyat.AspNetCore", ClientVersion));
    }
}
