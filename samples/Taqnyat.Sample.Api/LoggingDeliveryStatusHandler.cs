using Taqnyat.AspNetCore.Webhooks;

namespace Taqnyat.Sample.Api;

/// <summary>Your reaction to delivery statuses goes here (update an order, notify a user ...). This one just logs.</summary>
internal sealed partial class LoggingDeliveryStatusHandler(ILogger<LoggingDeliveryStatusHandler> logger) : IDeliveryStatusHandler
{
    public Task HandleAsync(DeliveryStatusUpdate update, CancellationToken cancellationToken)
    {
        LogUpdate(logger, update.MessageId, update.Status, update.Fields.Count);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Delivery status for message {MessageId}: {Status} ({FieldCount} fields)")]
    private static partial void LogUpdate(ILogger logger, string? messageId, string? status, int fieldCount);
}
