using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Auth;

namespace Taqnyat.AspNetCore.Sms.Configuration;

/// <summary>Contributes <c>Taqnyat:Sms:ApiToken</c> to the shared token provider.</summary>
internal sealed class SmsCredentialSource(IOptionsMonitor<SmsOptions> options) : IFeatureCredentialSource
{
    public TaqnyatApi Api => TaqnyatApi.Sms;

    public string? TokenOverride => options.CurrentValue.ApiToken;
}
