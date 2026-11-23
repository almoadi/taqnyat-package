using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Http;
using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Sms.Configuration;
using Taqnyat.AspNetCore.Sms.Contracts;
using Taqnyat.AspNetCore.Sms.Transport.Errors;
using Taqnyat.AspNetCore.Sms.Transport.Wire;

namespace Taqnyat.AspNetCore.Sms.Transport;

/// <summary>HTTP client for the Taqnyat SMS API: builds requests, calls the server, classifies the answer.</summary>
internal sealed class SmsApiClient(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<SmsOptions> options,
    SmsErrorMapper errors,
    ILogger<SmsApiClient> logger) : ISmsApiClient
{
    /// <summary>Name of the configured <see cref="HttpClient"/> (see <see cref="TaqnyatHttpClientRegistration"/>).</summary>
    public const string HttpClientName = "Taqnyat.Sms";

    public async Task<TaqnyatResult<SendSmsResult>> SendAsync(SendSmsRequest request, CancellationToken cancellationToken)
    {
        using var message = Json(HttpMethod.Post, options.CurrentValue.Endpoints.Send, SmsWireMapper.ToWire(request), SmsJsonContext.Default.SendMessageWireRequest);
        var wire = await ExecuteAsync("send", message, SmsJsonContext.Default.SendMessageWireResponse, adjustError: null, cancellationToken).ConfigureAwait(false);
        return wire.Bind(SmsWireMapper.ToSendResult);
    }

    public async Task<TaqnyatResult<SendSmsResult>> SendTemplateAsync(SendTemplateSmsRequest request, CancellationToken cancellationToken)
    {
        using var message = Json(HttpMethod.Post, options.CurrentValue.Endpoints.Send, SmsWireMapper.ToWire(request), SmsJsonContext.Default.TemplateMessageWireRequest);
        var wire = await ExecuteAsync("send-template", message, SmsJsonContext.Default.SendMessageWireResponse, adjustError: null, cancellationToken).ConfigureAwait(false);
        return wire.Bind(SmsWireMapper.ToSendResult);
    }

    public async Task<TaqnyatResult<ScheduleSmsResult>> ScheduleAsync(ScheduleSmsRequest request, long deleteId, CancellationToken cancellationToken)
    {
        var settings = options.CurrentValue;
        using var message = Json(HttpMethod.Post, settings.Endpoints.Send, SmsWireMapper.ToWire(request, deleteId, settings), SmsJsonContext.Default.SendMessageWireRequest);
        var wire = await ExecuteAsync("schedule", message, SmsJsonContext.Default.SendMessageWireResponse, adjustError: null, cancellationToken).ConfigureAwait(false);
        return wire.Bind(SmsWireMapper.ToSendResult).Map(sent => new ScheduleSmsResult(sent, deleteId));
    }

    public async Task<TaqnyatResult<CancelScheduledSmsResult>> CancelScheduledAsync(CancelScheduledSmsRequest request, CancellationToken cancellationToken)
    {
        var settings = options.CurrentValue;
        using var message = settings.CancelScheduledMode == CancelScheduledMode.QueryString
            ? new HttpRequestMessage(
                HttpMethod.Delete,
                $"{settings.Endpoints.CancelScheduledQuery}?deleteId={request.DeleteId.ToString(CultureInfo.InvariantCulture)}")
            : Json(HttpMethod.Delete, settings.Endpoints.CancelScheduled, new CancelWireRequest { DeleteId = request.DeleteId }, SmsJsonContext.Default.CancelWireRequest);

        // Taqnyat answers 422 "Invalid deleteKey" when no scheduled message has that id.
        var wire = await ExecuteAsync(
            "cancel-scheduled",
            message,
            SmsJsonContext.Default.MessageWireResponse,
            error => error.HttpStatusCode == (int)HttpStatusCode.UnprocessableEntity ? error with { Kind = TaqnyatErrorKind.NotFound } : error,
            cancellationToken).ConfigureAwait(false);
        return wire.Map(body => new CancelScheduledSmsResult(body.Message ?? string.Empty));
    }

    public async Task<TaqnyatResult<IReadOnlyList<SenderInfo>>> GetSendersAsync(CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Get, options.CurrentValue.Endpoints.Senders);
        var wire = await ExecuteAsync("senders", message, SmsJsonContext.Default.SendersWireResponse, adjustError: null, cancellationToken).ConfigureAwait(false);
        return wire.Map(SmsWireMapper.ToSenders);
    }

    public async Task<TaqnyatResult<AccountBalance>> GetBalanceAsync(CancellationToken cancellationToken)
    {
        var settings = options.CurrentValue;
        using var message = new HttpRequestMessage(HttpMethod.Get, settings.Endpoints.Balance);
        var wire = await ExecuteAsync("balance", message, SmsJsonContext.Default.BalanceWireResponse, adjustError: null, cancellationToken).ConfigureAwait(false);
        return wire.Bind(body => SmsWireMapper.ToBalance(body, settings));
    }

    public async Task<TaqnyatResult<ServiceStatus>> GetStatusAsync(CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Get, options.CurrentValue.Endpoints.Status);
        var exchange = await SendRawAsync("status", message, cancellationToken).ConfigureAwait(false);
        if (!exchange.IsSuccess)
        {
            return TaqnyatResult<ServiceStatus>.Failure(exchange.Error);
        }

        var raw = exchange.Value;

        // 400 is a legitimate answer here: it carries the maintenance notice. Anything with a status object is a status.
        if (raw.StatusCode is HttpStatusCode.OK or HttpStatusCode.BadRequest
            && TryDeserialize(raw.Body, SmsJsonContext.Default.StatusWireResponse) is { Status: not null } wire)
        {
            return SmsWireMapper.ToStatus(raw.StatusCode == HttpStatusCode.OK, wire);
        }

        return Classify<ServiceStatus>(raw, "status", adjustError: null);
    }

    private async Task<TaqnyatResult<TWire>> ExecuteAsync<TWire>(
        string operation,
        HttpRequestMessage message,
        JsonTypeInfo<TWire> typeInfo,
        Func<TaqnyatError, TaqnyatError>? adjustError,
        CancellationToken cancellationToken)
        where TWire : class
    {
        var exchange = await SendRawAsync(operation, message, cancellationToken).ConfigureAwait(false);
        if (!exchange.IsSuccess)
        {
            return TaqnyatResult<TWire>.Failure(exchange.Error);
        }

        var raw = exchange.Value;
        if ((int)raw.StatusCode is >= 200 and < 300)
        {
            return TryDeserialize(raw.Body, typeInfo) is { } wire
                ? TaqnyatResult<TWire>.Success(wire)
                : Fail<TWire>(operation, new TaqnyatError(TaqnyatErrorKind.InvalidResponse, "Taqnyat returned a success status with an unreadable body.")
                {
                    HttpStatusCode = (int)raw.StatusCode,
                });
        }

        return Classify<TWire>(raw, operation, adjustError);
    }

    private TaqnyatResult<T> Classify<T>(RawHttpResponse raw, string operation, Func<TaqnyatError, TaqnyatError>? adjustError)
    {
        var error = errors.Map(raw.StatusCode, TryDeserialize(raw.Body, SmsJsonContext.Default.ErrorWireResponse));
        return Fail<T>(operation, adjustError is null ? error : adjustError(error));
    }

    private TaqnyatResult<T> Fail<T>(string operation, TaqnyatError error)
    {
        SmsApiLog.Failed(logger, operation, error.Kind, error.VendorCode, error.HttpStatusCode);
        return TaqnyatResult<T>.Failure(error);
    }

    private async Task<TaqnyatResult<RawHttpResponse>> SendRawAsync(string operation, HttpRequestMessage message, CancellationToken cancellationToken)
    {
        using var http = httpClientFactory.CreateClient(HttpClientName);
        var started = Stopwatch.GetTimestamp();
        var exchange = await HttpExchange.SendAsync(http, message, cancellationToken).ConfigureAwait(false);
        var elapsedMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        if (exchange.IsSuccess)
        {
            SmsApiLog.Completed(logger, operation, (int)exchange.Value.StatusCode, elapsedMs);
        }
        else
        {
            SmsApiLog.Failed(logger, operation, exchange.Error.Kind, exchange.Error.VendorCode, exchange.Error.HttpStatusCode);
        }

        return exchange;
    }

    private static HttpRequestMessage Json<T>(HttpMethod method, string path, T body, JsonTypeInfo<T> typeInfo) =>
        new(method, path) { Content = JsonContent.Create(body, typeInfo) };

    private static T? TryDeserialize<T>(string body, JsonTypeInfo<T> typeInfo)
        where T : class
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize(body, typeInfo);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
