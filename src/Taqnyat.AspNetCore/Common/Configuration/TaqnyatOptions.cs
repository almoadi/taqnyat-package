namespace Taqnyat.AspNetCore.Common.Configuration;

/// <summary>
/// Settings shared by all Taqnyat features. Bound from the <c>Taqnyat</c> configuration section.
/// Every value here is only a default; override it in <c>appsettings.json</c>, environment variables or user secrets.
/// </summary>
public sealed class TaqnyatOptions
{
    /// <summary>Default configuration section name.</summary>
    public const string SectionName = "Taqnyat";

    /// <summary>Root URL of the Taqnyat API; feature endpoints are resolved relative to it.</summary>
    public string BaseUrl { get; set; } = "https://api.taqnyat.sa/";

    /// <summary>
    /// Bearer token created in the Taqnyat portal (Developer → Application).
    /// Keep it out of source control: use user secrets, environment variable <c>Taqnyat__ApiToken</c> or a vault.
    /// Individual features may override it with their own <c>ApiToken</c>.
    /// </summary>
    public string? ApiToken { get; set; }

    /// <summary>HTTP transport settings.</summary>
    public HttpOptions Http { get; set; } = new();

    /// <summary>Phone-number normalisation rules.</summary>
    public PhoneOptions Phone { get; set; } = new();

    /// <summary>Never prints the token.</summary>
    public override string ToString() =>
        $"{nameof(TaqnyatOptions)} {{ BaseUrl = {BaseUrl}, ApiToken = {(string.IsNullOrEmpty(ApiToken) ? "<not set>" : "<redacted>")} }}";
}
