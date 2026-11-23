namespace Taqnyat.AspNetCore.Sms.Configuration;

/// <summary>Request paths of the SMS API, relative to <c>Taqnyat:BaseUrl</c>.</summary>
public sealed class SmsEndpointsOptions
{
    /// <summary>Send, template-send and schedule (POST).</summary>
    public string Send { get; set; } = "v1/messages";

    /// <summary>Cancel a scheduled message when <see cref="CancelScheduledMode.JsonBody"/> is used (DELETE).</summary>
    public string CancelScheduled { get; set; } = "v1/messages";

    /// <summary>Cancel a scheduled message when <see cref="CancelScheduledMode.QueryString"/> is used (DELETE).</summary>
    public string CancelScheduledQuery { get; set; } = "v1/messages/delete";

    /// <summary>List sender names (GET).</summary>
    public string Senders { get; set; } = "v1/messages/senders";

    /// <summary>Account balance (GET).</summary>
    public string Balance { get; set; } = "account/balance";

    /// <summary>Platform status (GET, no authentication).</summary>
    public string Status { get; set; } = "system/status";
}
