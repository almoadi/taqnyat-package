namespace Taqnyat.AspNetCore.Common.Results;

/// <summary>
/// Stable, vendor-neutral classification of everything that can go wrong when calling Taqnyat.
/// Callers should branch on this rather than on message text.
/// </summary>
public enum TaqnyatErrorKind
{
    /// <summary>The failure could not be classified (unrecognised vendor code or status).</summary>
    Unknown = 0,

    /// <summary>The request was rejected locally or by the API because its content is invalid.</summary>
    Validation,

    /// <summary>The API token is missing, invalid or not accepted (HTTP 401/403, OTP code 1).</summary>
    Authentication,

    /// <summary>The account may not send (disabled API, IP/country not authorised, support block).</summary>
    AccountRestricted,

    /// <summary>The account balance is zero or too low for the request.</summary>
    InsufficientBalance,

    /// <summary>The sender name is missing, unknown, inactive or expired.</summary>
    InvalidSender,

    /// <summary>A destination mobile number is missing or malformed.</summary>
    InvalidRecipient,

    /// <summary>A template-based request failed template or variable validation.</summary>
    Template,

    /// <summary>The API returned no data for the request.</summary>
    NoData,

    /// <summary>The referenced resource (for example a scheduled message) does not exist.</summary>
    NotFound,

    /// <summary>The operation conflicts with current state (for example the number is already verified).</summary>
    Conflict,

    /// <summary>The configured endpoint does not allow the HTTP method used (HTTP 405).</summary>
    MethodNotAllowed,

    /// <summary>Too many requests or attempts; wait or use a new request id.</summary>
    RateLimited,

    /// <summary>Taqnyat is down, in maintenance or returned a 5xx response.</summary>
    ServiceUnavailable,

    /// <summary>The connection to Taqnyat failed.</summary>
    Network,

    /// <summary>The call exceeded the configured timeout.</summary>
    Timeout,

    /// <summary>Taqnyat answered with something this client cannot interpret.</summary>
    InvalidResponse,
}
