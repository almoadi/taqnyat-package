namespace Taqnyat.AspNetCore.Otp.Configuration;

/// <summary>
/// OTP (Verify) feature settings, bound from <c>Taqnyat:Otp</c>. Everything here is a default that configuration can override.
/// </summary>
public sealed class OtpOptions
{
    /// <summary>Section name below <c>Taqnyat</c>.</summary>
    public const string SectionName = "Otp";

    /// <summary>Optional token used only for the OTP API (sent as <c>apiKey</c>); falls back to <c>Taqnyat:ApiToken</c>.</summary>
    public string? ApiToken { get; set; }

    /// <summary>Sender name used when a request does not name one.</summary>
    public string? DefaultSender { get; set; }

    /// <summary>Request path, relative to <c>Taqnyat:BaseUrl</c>.</summary>
    public string Endpoint { get; set; } = "verify.php";

    /// <summary>How the code is delivered (<c>method</c>); Taqnyat currently supports <c>sms</c> only.</summary>
    public string Method { get; set; } = "sms";

    /// <summary>Message language used when a request does not choose one.</summary>
    public Contracts.OtpLanguage DefaultLanguage { get; set; } = Contracts.OtpLanguage.Arabic;

    /// <summary>Ask Taqnyat to answer in JSON (<c>returnJson=1</c>).</summary>
    public bool ReturnJson { get; set; } = true;

    /// <summary>
    /// Send the body as a one-element JSON array, exactly like the samples in Taqnyat's documentation. Switch it off
    /// to send a plain object if the API turns out to prefer it.
    /// </summary>
    public bool WrapBodyInArray { get; set; } = true;

    /// <summary>.NET GUID format (<c>N</c>, <c>D</c>, <c>B</c>, <c>P</c>, <c>X</c>) of generated request ids.</summary>
    public string RequestIdFormat { get; set; } = "N";

    /// <summary>Numbers must start with this prefix (Taqnyat: "numbers started with international 966"). Empty disables the check.</summary>
    public string? RequiredNumberPrefix { get; set; } = "966";

    /// <summary>
    /// Comma-separated property names searched (case-insensitively, in this order) for the result code in a JSON
    /// answer. The documentation does not describe the JSON shape, so these are tolerant defaults; set your own list
    /// if your account answers differently (a configured value replaces the whole default list).
    /// </summary>
    public string ResponseCodeProperties { get; set; } = "code,status,statusCode,result,resultCode";

    /// <summary>Comma-separated property names searched for the human-readable message in a JSON answer.</summary>
    public string ResponseMessageProperties { get; set; } = "message,msg,description";

    /// <summary>Comma-separated property names searched for "seconds until you may resend" (result code 7).</summary>
    public string ResponseRetryAfterProperties { get; set; } = "retryAfter,retry_after,seconds,remaining";

    /// <summary>Optional replacement texts keyed by result code, for example to localise messages.</summary>
    public Dictionary<int, string> ErrorMessages { get; set; } = [];

    /// <summary>Never prints the token.</summary>
    public override string ToString() =>
        $"{nameof(OtpOptions)} {{ DefaultSender = {DefaultSender}, ApiToken = {(string.IsNullOrEmpty(ApiToken) ? "<not set>" : "<redacted>")} }}";
}
