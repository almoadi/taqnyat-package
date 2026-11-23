namespace Taqnyat.AspNetCore.Webhooks;

/// <summary>
/// Your code that reacts to delivery-status callbacks. Return normally to acknowledge the callback; throw to make the
/// endpoint answer 500 so Taqnyat retries it later.
/// </summary>
public interface IDeliveryStatusHandler
{
    /// <summary>Handles one status update. Must be idempotent: Taqnyat may repeat a callback.</summary>
    Task HandleAsync(DeliveryStatusUpdate update, CancellationToken cancellationToken);
}
