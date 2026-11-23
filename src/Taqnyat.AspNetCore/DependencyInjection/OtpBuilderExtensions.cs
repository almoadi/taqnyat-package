using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Taqnyat.AspNetCore.Common.Auth;
using Taqnyat.AspNetCore.Common.Http;
using Taqnyat.AspNetCore.Common.Validation;
using Taqnyat.AspNetCore.Otp.Configuration;
using Taqnyat.AspNetCore.Otp.Contracts;
using Taqnyat.AspNetCore.Otp.Services;
using Taqnyat.AspNetCore.Otp.Transport;

namespace Taqnyat.AspNetCore.DependencyInjection;

/// <summary>Registers the OTP (Verify) feature.</summary>
public static class OtpBuilderExtensions
{
    /// <summary>
    /// Adds <see cref="IOtpSender"/> and <see cref="IOtpVerifier"/>, configured from <c>Taqnyat:Otp</c>.
    /// </summary>
    public static ITaqnyatBuilder AddOtp(this ITaqnyatBuilder builder, Action<OtpOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddFeatureOptions<OtpOptions, OtpOptionsValidator>(OtpOptions.SectionName, configure);

        var services = builder.Services;
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IFeatureCredentialSource, OtpCredentialSource>());

        // The OTP API takes the token in the request body, so no Authorization header is added.
        TaqnyatHttpClientRegistration.Add(services, OtpApiClient.HttpClientName, TaqnyatApi.Otp, sendBearerHeader: false);

        services.TryAddSingleton<OtpResponseParser>();
        services.TryAddSingleton<OtpApiClient>();
        services.TryAddSingleton<IOtpApiClient>(provider => new InstrumentedOtpApiClient(provider.GetRequiredService<OtpApiClient>()));

        services.TryAddSingleton<OtpRules>();
        services.TryAddSingleton<OtpPhonePreparer>();
        services.TryAddSingleton<OtpResultInterpreter>();
        services.TryAddSingleton<IOtpRequestIdGenerator, GuidOtpRequestIdGenerator>();
        services.TryAddSingleton<IRequestValidator<SendOtpRequest>, SendOtpRequestValidator>();
        services.TryAddSingleton<IRequestValidator<VerifyOtpRequest>, VerifyOtpRequestValidator>();

        services.TryAddSingleton<IOtpSender, OtpSender>();
        services.TryAddSingleton<IOtpVerifier, OtpVerifier>();

        return builder;
    }
}
