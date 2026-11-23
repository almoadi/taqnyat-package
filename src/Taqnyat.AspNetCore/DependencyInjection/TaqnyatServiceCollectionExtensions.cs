using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Auth;
using Taqnyat.AspNetCore.Common.Configuration;
using Taqnyat.AspNetCore.Common.Phone;

namespace Taqnyat.AspNetCore.DependencyInjection;

/// <summary>Entry point: <c>services.AddTaqnyat(configuration).AddSms().AddOtp()</c>.</summary>
public static class TaqnyatServiceCollectionExtensions
{
    /// <summary>
    /// Registers the shared Taqnyat services, binding <see cref="TaqnyatOptions"/> from the
    /// <paramref name="sectionName"/> section of <paramref name="configuration"/>.
    /// </summary>
    public static ITaqnyatBuilder AddTaqnyat(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = TaqnyatOptions.SectionName)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(sectionName);

        var section = configuration.GetSection(sectionName);
        services.AddOptions<TaqnyatOptions>().Bind(section).ValidateOnStart();
        return AddCore(services, section);
    }

    /// <summary>Registers the shared Taqnyat services configured purely in code.</summary>
    public static ITaqnyatBuilder AddTaqnyat(this IServiceCollection services, Action<TaqnyatOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.AddOptions<TaqnyatOptions>().Configure(configure).ValidateOnStart();
        return AddCore(services, configuration: null);
    }

    private static TaqnyatBuilder AddCore(IServiceCollection services, IConfiguration? configuration)
    {
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<TaqnyatOptions>, TaqnyatOptionsValidator>());
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IPhoneNumberNormalizer, PhoneNumberNormalizer>();
        services.TryAddSingleton<IApiTokenProvider, OptionsApiTokenProvider>();
        return new TaqnyatBuilder(services, configuration);
    }
}
