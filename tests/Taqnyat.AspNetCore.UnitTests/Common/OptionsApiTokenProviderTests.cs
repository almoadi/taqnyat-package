using Taqnyat.AspNetCore.Common.Auth;
using Taqnyat.AspNetCore.Common.Configuration;
using Taqnyat.AspNetCore.TestKit.Support;

namespace Taqnyat.AspNetCore.UnitTests.Common;

public class OptionsApiTokenProviderTests
{
    private sealed class FakeSource(TaqnyatApi api, string? token) : IFeatureCredentialSource
    {
        public TaqnyatApi Api => api;

        public string? TokenOverride => token;
    }

    private static OptionsApiTokenProvider Create(string? shared, params IFeatureCredentialSource[] sources) =>
        new(new TestOptionsMonitor<TaqnyatOptions>(new TaqnyatOptions { ApiToken = shared }), sources);

    [Fact]
    public async Task Uses_the_shared_token_by_default()
    {
        var provider = Create("shared");

        (await provider.GetTokenAsync(TaqnyatApi.Sms)).ShouldBe("shared");
        (await provider.GetTokenAsync(TaqnyatApi.Otp)).ShouldBe("shared");
    }

    [Fact]
    public async Task Feature_override_wins_only_for_its_own_api()
    {
        var provider = Create("shared", new FakeSource(TaqnyatApi.Otp, "otp-token"));

        (await provider.GetTokenAsync(TaqnyatApi.Otp)).ShouldBe("otp-token");
        (await provider.GetTokenAsync(TaqnyatApi.Sms)).ShouldBe("shared");
    }

    [Fact]
    public async Task Blank_override_falls_back_to_shared()
    {
        var provider = Create("shared", new FakeSource(TaqnyatApi.Sms, "   "));

        (await provider.GetTokenAsync(TaqnyatApi.Sms)).ShouldBe("shared");
    }

    [Fact]
    public async Task Trims_the_token()
    {
        (await Create("  abc  ").GetTokenAsync(TaqnyatApi.Sms)).ShouldBe("abc");
    }

    [Fact]
    public async Task Missing_token_throws_with_actionable_message()
    {
        var provider = Create(null);

        var ex = await Should.ThrowAsync<InvalidOperationException>(async () => await provider.GetTokenAsync(TaqnyatApi.Otp));
        ex.Message.ShouldContain("Taqnyat:ApiToken");
        ex.Message.ShouldContain("Taqnyat:Otp:ApiToken");
    }
}
