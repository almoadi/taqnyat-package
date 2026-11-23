namespace Taqnyat.AspNetCore.Sms.Configuration;

/// <summary>
/// SMS feature settings, bound from <c>Taqnyat:Sms</c>. Everything here is a default that configuration can override.
/// </summary>
public sealed class SmsOptions
{
    /// <summary>Section name below <c>Taqnyat</c>.</summary>
    public const string SectionName = "Sms";

    /// <summary>Optional token used only for the SMS API; falls back to <c>Taqnyat:ApiToken</c>.</summary>
    public string? ApiToken { get; set; }

    /// <summary>Sender name used when a request does not name one.</summary>
    public string? DefaultSender { get; set; }

    /// <summary>Largest number of recipients accepted per request (Taqnyat allows 1000).</summary>
    public int MaxRecipientsPerRequest { get; set; } = 1000;

    /// <summary>Format of <c>scheduledDatetime</c>.</summary>
    public string ScheduleDateTimeFormat { get; set; } = "yyyy-MM-ddTHH:mm";

    /// <summary>Time zone (IANA or Windows id) in which <c>scheduledDatetime</c> is interpreted by Taqnyat.</summary>
    public string ScheduleTimeZone { get; set; } = "Asia/Riyadh";

    /// <summary>A scheduled message must be at least this many minutes in the future.</summary>
    public int MinScheduleLeadMinutes { get; set; } = 1;

    /// <summary>Generated cancel ids are random numbers between 1 and this value.</summary>
    public long GeneratedDeleteIdMaxValue { get; set; } = int.MaxValue;

    /// <summary>Format of <c>accountExpiryDate</c> in the balance response.</summary>
    public string ExpiryDateFormat { get; set; } = "dd-MM-yyyy";

    /// <summary>How the cancel call carries the <c>deleteId</c>.</summary>
    public CancelScheduledMode CancelScheduledMode { get; set; } = CancelScheduledMode.JsonBody;

    /// <summary>Request paths.</summary>
    public SmsEndpointsOptions Endpoints { get; set; } = new();

    /// <summary>
    /// Optional replacement texts keyed by Taqnyat error code, for example <c>"14": "اسم المرسل غير مفعل"</c>
    /// to localise messages. Codes not listed keep the vendor's text.
    /// </summary>
    public Dictionary<int, string> ErrorMessages { get; set; } = [];

    /// <summary>Never prints the token.</summary>
    public override string ToString() =>
        $"{nameof(SmsOptions)} {{ DefaultSender = {DefaultSender}, ApiToken = {(string.IsNullOrEmpty(ApiToken) ? "<not set>" : "<redacted>")} }}";
}
