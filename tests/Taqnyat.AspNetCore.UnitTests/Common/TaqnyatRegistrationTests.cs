using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Auth;
using Taqnyat.AspNetCore.Common.Configuration;
using Taqnyat.AspNetCore.Common.Phone;
using Taqnyat.AspNetCore.DependencyInjection;

namespace Taqnyat.AspNetCore.UnitTests.Common;

public class TaqnyatRegistrationTests
{
    private static ServiceProvider Build(Dictionary<string, string?> settings, string section = "Taqnyat")
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTaqnyat(configuration, section);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void Binds_shared_options_from_the_taqnyat_section()
    {
        using var provider = Build(new()
        {
            ["Taqnyat:BaseUrl"] = "https://example.test/api",
            ["Taqnyat:ApiToken"] = "abc",
            ["Taqnyat:Http:TimeoutSeconds"] = "5",
            ["Taqnyat:Http:Retry:MaxAttempts"] = "2",
            ["Taqnyat:Phone:DefaultCountryCode"] = "20",
        });

        var options = provider.GetRequiredService<IOptions<TaqnyatOptions>>().Value;

        options.BaseUrl.ShouldBe("https://example.test/api");
        options.ApiToken.ShouldBe("abc");
        options.Http.TimeoutSeconds.ShouldBe(5);
        options.Http.Retry.MaxAttempts.ShouldBe(2);
        options.Phone.DefaultCountryCode.ShouldBe("20");
    }

    [Fact]
    public void Missing_settings_fall_back_to_the_defaults()
    {
        using var provider = Build([]);

        var options = provider.GetRequiredService<IOptions<TaqnyatOptions>>().Value;

        options.BaseUrl.ShouldBe("https://api.taqnyat.sa/");
        options.Http.TimeoutSeconds.ShouldBe(30);
        options.Phone.DefaultCountryCode.ShouldBe("966");
    }

    [Fact]
    public void Supports_a_custom_section_name()
    {
        using var provider = Build(new() { ["MySms:ApiToken"] = "x" }, section: "MySms");

        provider.GetRequiredService<IOptions<TaqnyatOptions>>().Value.ApiToken.ShouldBe("x");
    }

    [Fact]
    public void Invalid_settings_fail_with_a_clear_message()
    {
        using var provider = Build(new() { ["Taqnyat:BaseUrl"] = "http://insecure.example/" });

        var ex = Should.Throw<OptionsValidationException>(() => provider.GetRequiredService<IOptions<TaqnyatOptions>>().Value);

        ex.Message.ShouldContain("Taqnyat:BaseUrl");
    }

    [Fact]
    public void Registers_shared_services_once_even_if_called_twice()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTaqnyat(o => o.ApiToken = "a");
        services.AddTaqnyat(o => o.ApiToken = "b");
        using var provider = services.BuildServiceProvider();

        provider.GetServices<IPhoneNumberNormalizer>().Count().ShouldBe(1);
        provider.GetServices<IApiTokenProvider>().Count().ShouldBe(1);
        provider.GetServices<IValidateOptions<TaqnyatOptions>>().Count().ShouldBe(1);
    }

    [Fact]
    public void Code_only_configuration_works()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var builder = services.AddTaqnyat(o => o.ApiToken = "code-token");
        using var provider = services.BuildServiceProvider();

        builder.Configuration.ShouldBeNull();
        provider.GetRequiredService<IOptions<TaqnyatOptions>>().Value.ApiToken.ShouldBe("code-token");
    }

    [Fact]
    public async Task Default_token_provider_reads_the_configured_token()
    {
        using var provider = Build(new() { ["Taqnyat:ApiToken"] = "from-config" });

        var token = await provider.GetRequiredService<IApiTokenProvider>().GetTokenAsync(TaqnyatApi.Sms);

        token.ShouldBe("from-config");
    }
}
