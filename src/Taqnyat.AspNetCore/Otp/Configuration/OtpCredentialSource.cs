using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Auth;

namespace Taqnyat.AspNetCore.Otp.Configuration;

/// <summary>Contributes <c>Taqnyat:Otp:ApiToken</c> to the shared token provider.</summary>
internal sealed class OtpCredentialSource(IOptionsMonitor<OtpOptions> options) : IFeatureCredentialSource
{
    public TaqnyatApi Api => TaqnyatApi.Otp;

    public string? TokenOverride => options.CurrentValue.ApiToken;
}
