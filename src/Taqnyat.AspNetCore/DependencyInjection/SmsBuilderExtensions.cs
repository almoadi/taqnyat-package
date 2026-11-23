using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Taqnyat.AspNetCore.Common.Auth;
using Taqnyat.AspNetCore.Common.Http;
using Taqnyat.AspNetCore.Common.Validation;
using Taqnyat.AspNetCore.Sms.Configuration;
using Taqnyat.AspNetCore.Sms.Contracts;
using Taqnyat.AspNetCore.Sms.Services;
using Taqnyat.AspNetCore.Sms.Transport;
using Taqnyat.AspNetCore.Sms.Transport.Errors;

namespace Taqnyat.AspNetCore.DependencyInjection;

/// <summary>Registers the SMS feature.</summary>
public static class SmsBuilderExtensions
{
    /// <summary>
    /// Adds <see cref="ISmsSender"/>, <see cref="ISmsScheduler"/>, <see cref="ISenderNameProvider"/>,
    /// <see cref="IAccountBalanceProvider"/> and <see cref="IServiceStatusProvider"/>, configured from <c>Taqnyat:Sms</c>.
    /// </summary>
    public static ITaqnyatBuilder AddSms(this ITaqnyatBuilder builder, Action<SmsOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddFeatureOptions<SmsOptions, SmsOptionsValidator>(SmsOptions.SectionName, configure);

        var services = builder.Services;
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IFeatureCredentialSource, SmsCredentialSource>());
        TaqnyatHttpClientRegistration.Add(services, SmsApiClient.HttpClientName, TaqnyatApi.Sms, sendBearerHeader: true);

        // transport
        services.TryAddSingleton<SmsErrorMapper>();
        services.TryAddSingleton<SmsApiClient>();
        services.TryAddSingleton<ISmsApiClient>(provider => new InstrumentedSmsApiClient(provider.GetRequiredService<SmsApiClient>()));

        // rules and preparation
        services.TryAddSingleton<SmsRules>();
        services.TryAddSingleton<SmsRequestNormalizer>();
        services.TryAddSingleton<IDeleteIdGenerator, RandomDeleteIdGenerator>();
        services.TryAddSingleton<IRequestValidator<SendSmsRequest>, SendSmsRequestValidator>();
        services.TryAddSingleton<IRequestValidator<SendTemplateSmsRequest>, SendTemplateSmsRequestValidator>();
        services.TryAddSingleton<IRequestValidator<ScheduleSmsRequest>, ScheduleSmsRequestValidator>();
        services.TryAddSingleton<IRequestValidator<CancelScheduledSmsRequest>, CancelScheduledSmsRequestValidator>();

        // public services
        services.TryAddSingleton<ISmsSender, SmsSender>();
        services.TryAddSingleton<ISmsScheduler, SmsScheduler>();
        services.TryAddSingleton<ISenderNameProvider, SenderNameProvider>();
        services.TryAddSingleton<IAccountBalanceProvider, AccountBalanceProvider>();
        services.TryAddSingleton<IServiceStatusProvider, ServiceStatusProvider>();

        return builder;
    }
}
