using System.Text;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Taqnyat.AspNetCore.Webhooks;

/// <summary>
/// The request pipeline of the callback endpoint: switch → caller check → size limit → parse → handler → acknowledgement.
/// The pass phrase is only ever written to callers that passed the checks and whose update was handled.
/// </summary>
internal sealed partial class WebhookEndpoint(
    IOptionsMonitor<WebhookOptions> options,
    CallerFilter callers,
    DeliveryStatusParser parser,
    ILogger<WebhookEndpoint> logger)
{
    /// <param name="context">The request.</param>
    /// <param name="handler">Resolved per request so it may depend on scoped services (a DbContext, for example).</param>
    public async Task<IResult> HandleAsync(HttpContext context, IDeliveryStatusHandler handler)
    {
        var settings = options.CurrentValue;
        if (!settings.Enabled)
        {
            return Results.NotFound();
        }

        if (!callers.IsAllowed(context.Connection.RemoteIpAddress))
        {
            LogRejectedCaller(logger, context.Connection.RemoteIpAddress?.ToString() ?? "unknown");
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        if (context.Request.ContentLength > settings.MaxBodyBytes)
        {
            return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
        }

        var body = await ReadBodyAsync(context.Request, settings.MaxBodyBytes, context.RequestAborted).ConfigureAwait(false);
        if (body is null)
        {
            return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
        }

        try
        {
            foreach (var update in parser.Parse(body, context.Request.ContentType))
            {
                await handler.HandleAsync(update, context.RequestAborted).ConfigureAwait(false);
                LogHandled(logger, update.MessageId, update.Status);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // No acknowledgement: Taqnyat keeps retrying (up to three attempts) while we are unable to process it.
            LogHandlerFailed(logger, ex);
            return Results.StatusCode(StatusCodes.Status500InternalServerError);
        }

        return Results.Text(settings.Passphrase, "text/plain", Encoding.UTF8);
    }

    private static async Task<string?> ReadBodyAsync(HttpRequest request, int limit, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[Math.Min(limit, 8192) + 1];
        int read;
        while ((read = await request.Body.ReadAsync(chunk, cancellationToken).ConfigureAwait(false)) > 0)
        {
            if (buffer.Length + read > limit)
            {
                return null;
            }

            buffer.Write(chunk, 0, read);
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Warning, Message = "Taqnyat webhook rejected a call from {Caller} (not in AllowedIpRanges)")]
    private static partial void LogRejectedCaller(ILogger logger, string caller);

    [LoggerMessage(EventId = 2, Level = LogLevel.Debug, Message = "Taqnyat delivery status handled: message {MessageId}, status {Status}")]
    private static partial void LogHandled(ILogger logger, string? messageId, string? status);

    [LoggerMessage(EventId = 3, Level = LogLevel.Error, Message = "The delivery status handler failed; Taqnyat will be told to retry")]
    private static partial void LogHandlerFailed(ILogger logger, Exception exception);
}
