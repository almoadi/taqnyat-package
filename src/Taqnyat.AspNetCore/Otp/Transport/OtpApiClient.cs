using System.Diagnostics;
using System.Net.Http.Json;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Auth;
using Taqnyat.AspNetCore.Common.Http;
using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Otp.Configuration;
using Taqnyat.AspNetCore.Otp.Transport.Errors;
using Taqnyat.AspNetCore.Otp.Transport.Wire;

namespace Taqnyat.AspNetCore.Otp.Transport;

/// <summary>HTTP client for the Taqnyat Verify API. Owns the body shape (token as <c>apiKey</c>) and nothing else.</summary>
internal sealed class OtpApiClient(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<OtpOptions> options,
    IApiTokenProvider tokens,
    OtpResponseParser parser,
    ILogger<OtpApiClient> logger) : IOtpApiClient
{
    /// <summary>Name of the configured <see cref="HttpClient"/> (see <see cref="TaqnyatHttpClientRegistration"/>).</summary>
    public const string HttpClientName = "Taqnyat.Otp";

    public Task<TaqnyatResult<OtpApiResponse>> SendCodeAsync(OtpSendCommand command, CancellationToken cancellationToken) =>
        PostAsync("send", (token, settings) => OtpWireMapper.ToWire(command, token, settings), cancellationToken);

    public Task<TaqnyatResult<OtpApiResponse>> CheckCodeAsync(OtpCheckCommand command, CancellationToken cancellationToken) =>
        PostAsync("check", (token, settings) => OtpWireMapper.ToWire(command, token, settings), cancellationToken);

    private async Task<TaqnyatResult<OtpApiResponse>> PostAsync(
        string operation,
        Func<string, OtpOptions, OtpWireRequest> build,
        CancellationToken cancellationToken)
    {
        var settings = options.CurrentValue;
        var token = await tokens.GetTokenAsync(TaqnyatApi.Otp, cancellationToken).ConfigureAwait(false);
        var wire = build(token, settings);

        using var message = new HttpRequestMessage(HttpMethod.Post, settings.Endpoint)
        {
            // The documentation's samples wrap the body in an array; WrapBodyInArray lets that be switched off.
            Content = settings.WrapBodyInArray
                ? JsonContent.Create(new[] { wire }, OtpJsonContext.Default.OtpWireRequestArray)
                : JsonContent.Create(wire, OtpJsonContext.Default.OtpWireRequest),
        };

        using var http = httpClientFactory.CreateClient(HttpClientName);
        var started = Stopwatch.GetTimestamp();
        var exchange = await HttpExchange.SendAsync(http, message, cancellationToken).ConfigureAwait(false);
        var elapsedMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;

        if (!exchange.IsSuccess)
        {
            OtpApiLog.Failed(logger, operation, exchange.Error.Kind, exchange.Error.HttpStatusCode);
            return TaqnyatResult<OtpApiResponse>.Failure(exchange.Error);
        }

        var raw = exchange.Value;
        var parsed = parser.Parse(raw.Body);
        var isSuccessStatus = (int)raw.StatusCode is >= 200 and < 300;

        // Result codes normally arrive with HTTP 200. If an error status still carries a documented code, keep the code.
        if (parsed.IsSuccess && (isSuccessStatus || OtpResultCatalog.TryGet(parsed.Value.Code, out _)))
        {
            OtpApiLog.Completed(logger, operation, (int)raw.StatusCode, parsed.Value.Code, elapsedMs);
            return parsed;
        }

        var error = isSuccessStatus
            ? parsed.Error! with { HttpStatusCode = (int)raw.StatusCode }
            : HttpStatusErrorMapper.Map(raw.StatusCode, vendorMessage: null);
        OtpApiLog.Failed(logger, operation, error.Kind, error.HttpStatusCode);
        return TaqnyatResult<OtpApiResponse>.Failure(error);
    }
}
