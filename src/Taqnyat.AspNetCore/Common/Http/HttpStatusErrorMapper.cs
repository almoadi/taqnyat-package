using System.Net;

using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.Common.Http;

/// <summary>
/// Maps a bare HTTP status (401, 405, 429, 5xx ...) to a <see cref="TaqnyatError"/>. Vendor-specific
/// codes are layered on top of this by each API's own catalog.
/// </summary>
internal static class HttpStatusErrorMapper
{
    public static TaqnyatError Map(HttpStatusCode status, string? vendorMessage)
    {
        var (kind, isTransient, fallbackMessage) = status switch
        {
            HttpStatusCode.BadRequest => (TaqnyatErrorKind.Validation, false, "The request was rejected as invalid."),
            HttpStatusCode.Unauthorized => (TaqnyatErrorKind.Authentication, false, "invalid credentials information"),
            HttpStatusCode.Forbidden => (TaqnyatErrorKind.Authentication, false, "Access to the Taqnyat API was refused."),
            HttpStatusCode.NotFound => (TaqnyatErrorKind.NotFound, false, "The requested Taqnyat resource was not found."),
            HttpStatusCode.MethodNotAllowed => (TaqnyatErrorKind.MethodNotAllowed, false, "Method Not Allowed"),
            HttpStatusCode.RequestTimeout => (TaqnyatErrorKind.Timeout, true, "Taqnyat timed out."),
            HttpStatusCode.UnprocessableEntity => (TaqnyatErrorKind.Validation, false, "The request could not be processed."),
            HttpStatusCode.TooManyRequests => (TaqnyatErrorKind.RateLimited, true, "Too many requests."),
            >= HttpStatusCode.InternalServerError => (TaqnyatErrorKind.ServiceUnavailable, true, "Taqnyat is temporarily unavailable."),
            _ => (TaqnyatErrorKind.Unknown, false, "Taqnyat returned an unexpected response."),
        };

        return new TaqnyatError(kind, string.IsNullOrWhiteSpace(vendorMessage) ? fallbackMessage : vendorMessage)
        {
            HttpStatusCode = (int)status,
            IsTransient = isTransient,
        };
    }
}
