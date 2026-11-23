using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Taqnyat.AspNetCore.DependencyInjection;

/// <summary>Shared registration helpers for feature modules.</summary>
internal static class TaqnyatBuilderExtensions
{
    /// <summary>
    /// Registers a feature's options: bound from <c>Taqnyat:&lt;sectionName&gt;</c> (hot-reloadable), then the optional
    /// code callback, validated at application start.
    /// </summary>
    public static void AddFeatureOptions<TOptions, TValidator>(
        this ITaqnyatBuilder builder,
        string sectionName,
        Action<TOptions>? configure)
        where TOptions : class
        where TValidator : class, IValidateOptions<TOptions>
    {
        var options = builder.Services.AddOptions<TOptions>();
        if (builder.Configuration is not null)
        {
            options.Bind(builder.Configuration.GetSection(sectionName));
        }

        if (configure is not null)
        {
            options.Configure(configure);
        }

        options.ValidateOnStart();
        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<TOptions>, TValidator>());
    }
}
