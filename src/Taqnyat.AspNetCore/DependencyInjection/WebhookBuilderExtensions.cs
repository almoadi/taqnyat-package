using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Webhooks;

namespace Taqnyat.AspNetCore.DependencyInjection;

/// <summary>Registers and maps the delivery-status callback endpoint.</summary>
public static class WebhookBuilderExtensions
{
    /// <summary>
    /// Registers the webhook services with <typeparamref name="THandler"/> as the receiver of delivery statuses,
    /// configured from <c>Taqnyat:Webhook</c>. Call <see cref="MapTaqnyatWebhook"/> to expose the endpoint.
    /// </summary>
    public static ITaqnyatBuilder AddWebhooks<THandler>(this ITaqnyatBuilder builder, Action<WebhookOptions>? configure = null)
        where THandler : class, IDeliveryStatusHandler
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddFeatureOptions<WebhookOptions, WebhookOptionsValidator>(WebhookOptions.SectionName, configure);

        var services = builder.Services;
        services.TryAddSingleton<CallerFilter>();
        services.TryAddSingleton<DeliveryStatusParser>();
        services.TryAddSingleton<WebhookEndpoint>();
        services.Replace(ServiceDescriptor.Scoped<IDeliveryStatusHandler, THandler>());
        return builder;
    }

    /// <summary>
    /// Maps <c>POST {Taqnyat:Webhook:Path}</c>. The endpoint is anonymous (Taqnyat cannot authenticate) and answers 404
    /// unless <c>Taqnyat:Webhook:Enabled</c> is true; protect it with <c>Taqnyat:Webhook:AllowedIpRanges</c>.
    /// </summary>
    public static RouteHandlerBuilder MapTaqnyatWebhook(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var path = endpoints.ServiceProvider.GetRequiredService<IOptions<WebhookOptions>>().Value.Path;
        return endpoints
            .MapPost(path, (HttpContext context, WebhookEndpoint endpoint, IDeliveryStatusHandler handler) => endpoint.HandleAsync(context, handler))
            .WithName("TaqnyatWebhook")
            .AllowAnonymous()
            .DisableAntiforgery();
    }
}
