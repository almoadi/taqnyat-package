namespace Taqnyat.AspNetCore.Webhooks;

/// <summary>
/// Settings of the delivery-status callback endpoint, bound from <c>Taqnyat:Webhook</c>. The endpoint is
/// <b>off by default</b>. Taqnyat's callbacks carry no signature, so restrict callers with
/// <see cref="AllowedIpRanges"/> and use an unguessable <see cref="Path"/>.
/// </summary>
public sealed class WebhookOptions
{
    /// <summary>Section name below <c>Taqnyat</c>.</summary>
    public const string SectionName = "Webhook";

    /// <summary>Turns the endpoint on. When off it answers 404 even if it is mapped.</summary>
    public bool Enabled { get; set; }

    /// <summary>Route of the callback endpoint (fixed when the application maps it).</summary>
    public string Path { get; set; } = "/taqnyat/callback";

    /// <summary>
    /// The pass phrase configured in the Taqnyat portal. The endpoint answers 200 with this text once the update was
    /// handled; Taqnyat repeats the callback (up to three attempts) until it receives it. Required when enabled.
    /// </summary>
    public string? Passphrase { get; set; }

    /// <summary>
    /// Comma-separated IP addresses or CIDR ranges allowed to call the endpoint (for example <c>203.0.113.0/24,198.51.100.7</c>).
    /// Empty allows everyone - not recommended. Behind a reverse proxy, enable the forwarded-headers middleware so the
    /// real caller address is seen.
    /// </summary>
    public string AllowedIpRanges { get; set; } = string.Empty;

    /// <summary>Largest request body accepted, in bytes.</summary>
    public int MaxBodyBytes { get; set; } = 65_536;

    /// <summary>Comma-separated property/field names holding the message id (the payload is not documented, so this is tolerant).</summary>
    public string MessageIdProperties { get; set; } = "messageId,msgId,message_id,id";

    /// <summary>Comma-separated property/field names holding the delivery status.</summary>
    public string StatusProperties { get; set; } = "status,state,deliveryStatus,delivery_status";

    /// <summary>Comma-separated property/field names holding the recipient number.</summary>
    public string RecipientProperties { get; set; } = "number,recipient,mobile,to,msisdn";

    /// <summary>Never prints the pass phrase.</summary>
    public override string ToString() =>
        $"{nameof(WebhookOptions)} {{ Enabled = {Enabled}, Path = {Path}, Passphrase = {(string.IsNullOrEmpty(Passphrase) ? "<not set>" : "<redacted>")} }}";
}
