using Microsoft.Extensions.Http.Resilience;

using Polly;

using Taqnyat.AspNetCore.Common.Configuration;

namespace Taqnyat.AspNetCore.Common.Http;

/// <summary>Builds the resilience pipeline of the Taqnyat HTTP clients from <see cref="RetryOptions"/>.</summary>
internal static class HttpResilience
{
    public static void Configure(ResiliencePipelineBuilder<HttpResponseMessage> pipeline, RetryOptions retry)
    {
        if (!retry.Enabled || retry.MaxAttempts <= 1)
        {
            return;
        }

        var strategy = new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = retry.MaxAttempts - 1,
            Delay = TimeSpan.FromMilliseconds(retry.BaseDelayMs),
            BackoffType = DelayBackoffType.Exponential,
            UseJitter = true,
        };

        // Safety first: POST/PUT/PATCH/DELETE (sending SMS/OTP, cancelling) are never retried automatically.
        strategy.DisableForUnsafeHttpMethods();
        pipeline.AddRetry(strategy);
    }
}
