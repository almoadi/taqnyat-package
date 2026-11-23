using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.Sms.Transport.Errors;

/// <summary>
/// The single source of truth for SMS error codes (transcribed from the "Error Code" table of the Taqnyat docs):
/// code → classification, transience and documented message(s). Everything else (mapping, tests, documentation
/// checks) reads this table.
/// </summary>
internal static class SmsErrorCatalog
{
    private static readonly SmsErrorInfo[] Entries =
    [
        new(SmsErrorCode.BalanceIsZero, TaqnyatErrorKind.InsufficientBalance, false, "Your balance is 0"),
        new(SmsErrorCode.BalanceNotEnough, TaqnyatErrorKind.InsufficientBalance, false, "Your balance is not enough"),
        new(SmsErrorCode.ApiNotResponding, TaqnyatErrorKind.ServiceUnavailable, true, "SMS-API not responding , please try again"),
        new(SmsErrorCode.SenderNotAccepted, TaqnyatErrorKind.InvalidSender, false, "Sender Name is not accepted"),
        new(SmsErrorCode.SenderNotActive, TaqnyatErrorKind.InvalidSender, false, "Sender Name not active"),
        new(SmsErrorCode.InvalidRecipients, TaqnyatErrorKind.InvalidRecipient, false, "Mobile(s) number(s) is not specified or incorrect"),
        new(SmsErrorCode.SenderMissing, TaqnyatErrorKind.Validation, false, "Sender Name is not specified"),
        new(SmsErrorCode.BodyMissing, TaqnyatErrorKind.Validation, false, "Message text is not specified"),
        new(SmsErrorCode.SendingStoppedBySupport, TaqnyatErrorKind.AccountRestricted, false, "Sending SMS stopped from support"),
        new(SmsErrorCode.NoData, TaqnyatErrorKind.NoData, false, "no data for this msg"),
        new(SmsErrorCode.TooManyRecipients, TaqnyatErrorKind.Validation, false, "The number of recipients is greater than 1000"),
        new(SmsErrorCode.SenderExpired, TaqnyatErrorKind.InvalidSender, false, "Sender Name is expired"),
        new(SmsErrorCode.SendingByApiDisabled, TaqnyatErrorKind.AccountRestricted, false, "sending by API is disabled"),
        new(SmsErrorCode.IpNotAuthorized, TaqnyatErrorKind.AccountRestricted, false, "this ip Not authorized to using the API"),
        new(SmsErrorCode.CountryNotAuthorized, TaqnyatErrorKind.AccountRestricted, false, "this country Not authorized to using the API"),
        new(SmsErrorCode.ProxyNotAllowed, TaqnyatErrorKind.AccountRestricted, false, "you can't use proxy to send"),
        new(SmsErrorCode.TemplateCheckFailed, TaqnyatErrorKind.Template, true, "Error while checking the template"),
        new(SmsErrorCode.TemplateNotFound, TaqnyatErrorKind.Template, false, "Template name does not exist or is not active"),
        new(
            SmsErrorCode.TemplateVariablesConfigInvalid, TaqnyatErrorKind.Template, false,
            "Invalid template variable configuration",
            "Undefined type for variable: {variableName}"),
        new(SmsErrorCode.TemplateVariablesFormatInvalid, TaqnyatErrorKind.Template, false, "Invalid variables format"),
        new(
            SmsErrorCode.TemplateVariablesCountMismatch, TaqnyatErrorKind.Template, false,
            "Variables count does not match template. Expected: {count}"),
        new(SmsErrorCode.TemplateVariableMissing, TaqnyatErrorKind.Template, false, "Missing variable: {variableName}"),
        new(
            SmsErrorCode.TemplateVariableValueInvalid, TaqnyatErrorKind.Template, false,
            "Invalid value for variable: {variableName}",
            "Invalid characters or spaces in variable: {variableName}"),
        new(
            SmsErrorCode.TemplateVariableTooLong, TaqnyatErrorKind.Template, false,
            "Variable {variableName} exceeds maximum length: {maxLength}"),
        new(
            SmsErrorCode.TemplateVariableTypeMismatch, TaqnyatErrorKind.Template, false,
            "Invalid type for variable {variableName}. Expected: {type}"),
        new(SmsErrorCode.TemplateCompanyNameMissing, TaqnyatErrorKind.Template, false, "Company name is missing for awareness template"),
    ];

    private static readonly Dictionary<int, SmsErrorInfo> ByCode = Entries.ToDictionary(e => (int)e.Code);

    public static IReadOnlyList<SmsErrorInfo> All => Entries;

    public static bool TryGetByCode(int code, out SmsErrorInfo info) => ByCode.TryGetValue(code, out info!);

    /// <summary>Recognises an error from its message alone (the docs' sample 400 bodies carry no <c>errorCode</c>).</summary>
    public static bool TryGetByMessage(string? message, out SmsErrorInfo info, out IReadOnlyDictionary<string, string> details)
    {
        foreach (var entry in Entries)
        {
            if (entry.TryMatchMessage(message, out details))
            {
                info = entry;
                return true;
            }
        }

        info = null!;
        details = System.Collections.ObjectModel.ReadOnlyDictionary<string, string>.Empty;
        return false;
    }
}
