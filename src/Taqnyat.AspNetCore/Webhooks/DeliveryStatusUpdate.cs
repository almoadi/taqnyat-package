namespace Taqnyat.AspNetCore.Webhooks;

/// <summary>A delivery-status callback received from Taqnyat.</summary>
/// <param name="MessageId">The message id, when the payload carried one.</param>
/// <param name="Status">The delivery status as Taqnyat wrote it, when present.</param>
/// <param name="Recipient">The recipient number, when present.</param>
/// <param name="Fields">All top-level fields of the payload as text (the format is not documented, so nothing is dropped).</param>
/// <param name="RawBody">The unparsed request body.</param>
/// <param name="ReceivedAt">When the callback arrived.</param>
public sealed record DeliveryStatusUpdate(
    string? MessageId,
    string? Status,
    string? Recipient,
    IReadOnlyDictionary<string, string> Fields,
    string RawBody,
    DateTimeOffset ReceivedAt);
