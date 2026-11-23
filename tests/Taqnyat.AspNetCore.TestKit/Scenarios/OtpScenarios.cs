using System.Text.Json;

using Taqnyat.AspNetCore.TestKit.Documented;
using Taqnyat.AspNetCore.TestKit.Server;

namespace Taqnyat.AspNetCore.TestKit.Scenarios;

/// <summary>
/// Scripted responses for the OTP (Verify) API. The documentation does not describe the JSON returned for
/// <c>returnJson=1</c>; the shape used here (<c>{"code":N,"message":"…"}</c>) is an assumption that the live tests
/// are meant to confirm or correct.
/// </summary>
public static class OtpScenarios
{
    /// <summary>A result for <paramref name="result"/> as JSON (<c>returnJson=1</c>) or as the bare code.</summary>
    public static FakeResponse Result(DocumentedError result, bool asJson = true) =>
        asJson
            ? new FakeResponse(200, JsonSerializer.Serialize(new { code = result.Code, message = result.Message }))
            : new FakeResponse(200, result.Code.ToString(System.Globalization.CultureInfo.InvariantCulture), "text/plain");

    public static FakeResponse Result(int code, bool asJson = true) =>
        Result(DocumentedOtpResults.All.Single(r => r.Code == code), asJson);

    /// <summary>Code 7 with the number of seconds to wait.</summary>
    public static FakeResponse AlreadySent(int retryAfterSeconds) =>
        new(200, JsonSerializer.Serialize(new
        {
            code = 7,
            message = DocumentedOtpResults.All.Single(r => r.Code == 7).Message,
            retryAfter = retryAfterSeconds,
        }));
}
