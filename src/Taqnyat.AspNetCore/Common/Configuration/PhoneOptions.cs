namespace Taqnyat.AspNetCore.Common.Configuration;

/// <summary>Rules used to turn user-entered phone numbers into Taqnyat's international format.</summary>
public sealed class PhoneOptions
{
    /// <summary>Country calling code (digits, no <c>+</c>) used to complete local numbers such as <c>05xxxxxxxx</c>.</summary>
    public string DefaultCountryCode { get; set; } = "966";

    /// <summary>National trunk prefix that is replaced by <see cref="DefaultCountryCode"/>. Empty disables local-number completion.</summary>
    public string TrunkPrefix { get; set; } = "0";

    /// <summary>Minimum number of digits of a normalised number.</summary>
    public int MinDigits { get; set; } = 8;

    /// <summary>Maximum number of digits of a normalised number (E.164 allows 15).</summary>
    public int MaxDigits { get; set; } = 15;
}
