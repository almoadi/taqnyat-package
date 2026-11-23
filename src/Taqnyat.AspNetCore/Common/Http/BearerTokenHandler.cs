using System.Net.Http.Headers;

using Taqnyat.AspNetCore.Common.Auth;

namespace Taqnyat.AspNetCore.Common.Http;

/// <summary>Adds <c>Authorization: Bearer &lt;token&gt;</c> to every request, resolving the token per request so rotation works.</summary>
internal sealed class BearerTokenHandler(TaqnyatApi api, IApiTokenProvider tokens) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await tokens.GetTokenAsync(api, cancellationToken).ConfigureAwait(false);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
    }
}
