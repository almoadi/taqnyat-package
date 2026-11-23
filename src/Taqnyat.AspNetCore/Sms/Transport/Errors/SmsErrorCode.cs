namespace Taqnyat.AspNetCore.Sms.Transport.Errors;

/// <summary>
/// Every error code in the "Error Code" table of the Taqnyat SMS documentation. The numeric value is the code
/// Taqnyat returns; unrecognised codes are still reported (with their raw number) as <c>Unknown</c> errors.
/// </summary>
public enum SmsErrorCode
{
    /// <summary>2 — Your balance is 0.</summary>
    BalanceIsZero = 2,

    /// <summary>3 — Your balance is not enough.</summary>
    BalanceNotEnough = 3,

    /// <summary>6 — SMS-API not responding, please try again.</summary>
    ApiNotResponding = 6,

    /// <summary>13 — Sender Name is not accepted (case sensitive).</summary>
    SenderNotAccepted = 13,

    /// <summary>14 — Sender Name not active.</summary>
    SenderNotActive = 14,

    /// <summary>15 — Mobile number(s) not specified or incorrect.</summary>
    InvalidRecipients = 15,

    /// <summary>16 — Sender Name is not specified.</summary>
    SenderMissing = 16,

    /// <summary>17 — Message text is not specified.</summary>
    BodyMissing = 17,

    /// <summary>18 — Sending SMS stopped from support.</summary>
    SendingStoppedBySupport = 18,

    /// <summary>21 — No data for this message.</summary>
    NoData = 21,

    /// <summary>22 — The number of recipients is greater than 1000.</summary>
    TooManyRecipients = 22,

    /// <summary>24 — Sender Name is expired.</summary>
    SenderExpired = 24,

    /// <summary>101 — Sending by API is disabled.</summary>
    SendingByApiDisabled = 101,

    /// <summary>102 — This IP is not authorised to use the API.</summary>
    IpNotAuthorized = 102,

    /// <summary>103 — This country is not authorised to use the API.</summary>
    CountryNotAuthorized = 103,

    /// <summary>104 — You can't use a proxy to send.</summary>
    ProxyNotAllowed = 104,

    /// <summary>130 — Error while checking the template.</summary>
    TemplateCheckFailed = 130,

    /// <summary>131 — Template name does not exist or is not active.</summary>
    TemplateNotFound = 131,

    /// <summary>132 — Invalid template variable configuration / undefined variable type.</summary>
    TemplateVariablesConfigInvalid = 132,

    /// <summary>133 — Invalid variables format.</summary>
    TemplateVariablesFormatInvalid = 133,

    /// <summary>134 — Variables count does not match the template.</summary>
    TemplateVariablesCountMismatch = 134,

    /// <summary>135 — A required variable is missing.</summary>
    TemplateVariableMissing = 135,

    /// <summary>136 — Invalid variable value / invalid characters or spaces in a variable.</summary>
    TemplateVariableValueInvalid = 136,

    /// <summary>137 — A variable exceeds its maximum length.</summary>
    TemplateVariableTooLong = 137,

    /// <summary>138 — A variable does not match its registered type.</summary>
    TemplateVariableTypeMismatch = 138,

    /// <summary>139 — Company name is missing for an awareness template.</summary>
    TemplateCompanyNameMissing = 139,
}
