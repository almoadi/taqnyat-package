namespace Taqnyat.AspNetCore.TestKit.Documented;

/// <summary>
/// The SMS "Error Code" table of https://dev.taqnyat.sa/en/doc/sms, transcribed independently of the library so
/// tests can prove the library covers every documented row. Placeholders are replaced by sample values.
/// Codes 132 and 136 appear twice because the documentation lists two messages for each.
/// </summary>
public static class DocumentedSmsErrors
{
    public static IReadOnlyList<DocumentedError> All { get; } =
    [
        new(2, "Your balance is 0"),
        new(3, "Your balance is not enough"),
        new(6, "SMS-API not responding , please try again"),
        new(13, "Sender Name is not accepted"),
        new(14, "Sender Name not active"),
        new(15, "Mobile(s) number(s) is not specified or incorrect"),
        new(16, "Sender Name is not specified"),
        new(17, "Message text is not specified"),
        new(18, "Sending SMS stopped from support"),
        new(21, "no data for this msg"),
        new(22, "The number of recipients is greater than 1000"),
        new(24, "Sender Name is expired"),
        new(101, "sending by API is disabled"),
        new(102, "this ip Not authorized to using the API"),
        new(103, "this country Not authorized to using the API"),
        new(104, "you can't use proxy to send"),
        new(130, "Error while checking the template"),
        new(131, "Template name does not exist or is not active"),
        new(132, "Invalid template variable configuration"),
        new(132, "Undefined type for variable: code"),
        new(133, "Invalid variables format"),
        new(134, "Variables count does not match template. Expected: 2"),
        new(135, "Missing variable: code"),
        new(136, "Invalid value for variable: code"),
        new(136, "Invalid characters or spaces in variable: code"),
        new(137, "Variable code exceeds maximum length: 8"),
        new(138, "Invalid type for variable code. Expected: number"),
        new(139, "Company name is missing for awareness template"),
    ];

    /// <summary>The distinct codes of <see cref="All"/>.</summary>
    public static IReadOnlyList<int> Codes { get; } = [.. All.Select(e => e.Code).Distinct()];
}
