using System.Collections.ObjectModel;

namespace Taqnyat.AspNetCore.Common.Results;

/// <summary>Describes why a Taqnyat operation did not succeed.</summary>
/// <param name="Kind">Stable classification to branch on.</param>
/// <param name="Message">Human-readable explanation (vendor text, or a configured override).</param>
public sealed record TaqnyatError(TaqnyatErrorKind Kind, string Message)
{
    /// <summary>The HTTP status code returned by Taqnyat, when the failure came from a response.</summary>
    public int? HttpStatusCode { get; init; }

    /// <summary>The vendor error/result code (SMS <c>errorCode</c> or OTP result code), when one was supplied.</summary>
    public int? VendorCode { get; init; }

    /// <summary>
    /// <see langword="true"/> when repeating the same request later may succeed (maintenance, timeout, rate limit).
    /// The library never retries non-idempotent calls on its own; this flag is advice to the caller.
    /// </summary>
    public bool IsTransient { get; init; }

    /// <summary>Structured extra information (for example the offending template variable or a retry delay).</summary>
    public IReadOnlyDictionary<string, string> Details { get; init; } = ReadOnlyDictionary<string, string>.Empty;
}
