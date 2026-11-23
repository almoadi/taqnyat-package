using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.Sample.Api;

/// <summary>
/// How an application might turn a <see cref="TaqnyatResult{T}"/> into an HTTP answer. The library never decides this
/// for you: whether "invalid credentials" is a 502 for your callers or a page for your operators is your call.
/// </summary>
internal static class TaqnyatResultHttpExtensions
{
    public static IResult ToHttpResult<T>(this TaqnyatResult<T> result, int successStatus = StatusCodes.Status200OK) =>
        result.IsSuccess
            ? Results.Json(result.Value, statusCode: successStatus)
            : Results.Problem(
                title: result.Error.Kind.ToString(),
                detail: result.Error.Message,
                statusCode: StatusFor(result.Error.Kind),
                extensions: new Dictionary<string, object?>
                {
                    ["vendorCode"] = result.Error.VendorCode,
                    ["transient"] = result.Error.IsTransient,
                    ["details"] = result.Error.Details,
                });

    private static int StatusFor(TaqnyatErrorKind kind) => kind switch
    {
        TaqnyatErrorKind.Validation or TaqnyatErrorKind.InvalidRecipient or TaqnyatErrorKind.InvalidSender or TaqnyatErrorKind.Template
            => StatusCodes.Status422UnprocessableEntity,
        TaqnyatErrorKind.NotFound => StatusCodes.Status404NotFound,
        TaqnyatErrorKind.Conflict => StatusCodes.Status409Conflict,
        TaqnyatErrorKind.RateLimited => StatusCodes.Status429TooManyRequests,
        TaqnyatErrorKind.Timeout => StatusCodes.Status504GatewayTimeout,
        TaqnyatErrorKind.ServiceUnavailable or TaqnyatErrorKind.Network => StatusCodes.Status503ServiceUnavailable,

        // our own credentials, balance or account are at fault: callers can do nothing about it
        _ => StatusCodes.Status502BadGateway,
    };
}
