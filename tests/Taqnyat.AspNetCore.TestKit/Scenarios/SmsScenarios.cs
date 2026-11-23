using System.Text.Json;

using Taqnyat.AspNetCore.TestKit.Documented;
using Taqnyat.AspNetCore.TestKit.Server;

namespace Taqnyat.AspNetCore.TestKit.Scenarios;

/// <summary>Ready-made scripted responses for the SMS API, one per documented outcome.</summary>
public static class SmsScenarios
{
    public const string Unauthorized = """{"statusCode":401,"message":"invalid credentials information"}""";
    public const string MethodNotAllowed = """{"statusCode":405,"message":"Method Not Allowed"}""";

    /// <summary>A 400 response for a documented error, with or without the optional <c>errorCode</c> field.</summary>
    public static FakeResponse Error(DocumentedError error, bool includeErrorCode) =>
        new(400, includeErrorCode
            ? JsonSerializer.Serialize(new { statusCode = 400, message = error.Message, errorCode = error.Code })
            : JsonSerializer.Serialize(new { statusCode = 400, message = error.Message }));

    public static FakeResponse InvalidToken() => new(401, Unauthorized);

    public static FakeResponse WrongMethod() => new(405, MethodNotAllowed);

    public static FakeResponse InvalidDeleteKey() => new(422, """{"statusCode":422,"message":"Invalid deleteKey"}""");

    /// <summary>The documented 400 answer of <c>/system/status</c> during maintenance.</summary>
    public static FakeResponse Maintenance() => new(
        400,
        """{"statusCode":400,"status":{"service":"SMS","description":"Service is down for maintenance"}}""");

    public static FakeResponse Operational() => new(
        200,
        """{"statusCode":200,"status":{"service":"none","description":"All Services are Operational"}}""");

    public static FakeResponse SendAccepted(long messageId = 5452899970, string accepted = "[966500000000,]") => new(
        201,
        JsonSerializer.Serialize(new
        {
            statusCode = 201,
            messageId,
            cost = 0.026,
            currency = "SAR",
            totalCount = 1,
            msgLength = 1,
            accepted,
            rejected = "[]",
        }));

    public static FakeResponse Status(int statusCode, string body = "") => new(statusCode, body);

    public static FakeResponse TooManyRequests() => new(429, """{"statusCode":429,"message":"Too Many Requests"}""");

    public static FakeResponse ServerError(int statusCode = 500) => new(statusCode, """{"statusCode":500,"message":"Internal Server Error"}""");

    public static FakeResponse HtmlGatewayError() => new(502, "<html><body>Bad Gateway</body></html>", "text/html");

    public static FakeResponse SuccessWithGarbageBody() => new(201, "this is not json", "text/plain");

    public static FakeResponse SuccessWithEmptyBody() => new(201, string.Empty);

    public static FakeResponse Slow(TimeSpan delay) => SendAccepted() with { Delay = delay };
}
