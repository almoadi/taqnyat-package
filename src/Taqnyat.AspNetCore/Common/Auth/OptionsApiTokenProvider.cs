using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Configuration;

namespace Taqnyat.AspNetCore.Common.Auth;

/// <summary>Default <see cref="IApiTokenProvider"/>: feature override first, then <c>Taqnyat:ApiToken</c>.</summary>
internal sealed class OptionsApiTokenProvider(
    IOptionsMonitor<TaqnyatOptions> sharedOptions,
    IEnumerable<IFeatureCredentialSource> featureSources) : IApiTokenProvider
{
    public ValueTask<string> GetTokenAsync(TaqnyatApi api, CancellationToken cancellationToken = default)
    {
        var featureToken = featureSources.FirstOrDefault(s => s.Api == api)?.TokenOverride;
        var token = string.IsNullOrWhiteSpace(featureToken) ? sharedOptions.CurrentValue.ApiToken : featureToken;

        return string.IsNullOrWhiteSpace(token)
            ? throw new InvalidOperationException(
                $"No Taqnyat API token is configured for the {api} API. Set '{TaqnyatOptions.SectionName}:ApiToken' or '{TaqnyatOptions.SectionName}:{api}:ApiToken'.")
            : ValueTask.FromResult(token.Trim());
    }
}
