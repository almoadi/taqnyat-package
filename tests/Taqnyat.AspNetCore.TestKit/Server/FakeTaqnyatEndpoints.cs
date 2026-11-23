using System.Globalization;
using System.Text.Json;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

using Taqnyat.AspNetCore.TestKit.Documented;
using Taqnyat.AspNetCore.TestKit.Scenarios;

namespace Taqnyat.AspNetCore.TestKit.Server;

/// <summary>
/// A behavioural fake of api.taqnyat.sa that follows the documented contracts (paths, auth, field names, response
/// shapes - including the doc quirks such as string-encoded <c>accepted</c> lists). Scripted responses in
/// <see cref="FakeTaqnyatState"/> take precedence over the default behaviour.
/// </summary>
public static class FakeTaqnyatEndpoints
{
    /// <summary>Key under which the capture middleware stores the request body for the handlers.</summary>
    public const string BodyItemKey = "taqnyat.fake.body";

    private sealed record Operation(string Method, FakeRoute Route, Func<HttpContext, FakeTaqnyatState, Task<FakeResponse>> Behaviour);

    /// <summary>Records every request (for assertions) and exposes its body to the handlers.</summary>
    public static void UseRequestCapture(IApplicationBuilder app, FakeTaqnyatState state) =>
        app.Use(async (ctx, next) =>
        {
            ctx.Request.EnableBuffering();
            using var reader = new StreamReader(ctx.Request.Body, leaveOpen: true);
            var body = await reader.ReadToEndAsync(ctx.RequestAborted);
            ctx.Request.Body.Position = 0;
            ctx.Items[BodyItemKey] = body;

            state.Capture(new CapturedRequest(
                ctx.Request.Method,
                ctx.Request.Path.Value ?? string.Empty,
                ctx.Request.QueryString.Value ?? string.Empty,
                ctx.Request.Headers.Authorization.ToString() is { Length: > 0 } auth ? auth : null,
                body.Length == 0 ? null : body));
            await next();
        });

    public static void Map(IEndpointRouteBuilder app, FakeTaqnyatState state)
    {
        MapPath(app, state, "/system/status", new Operation("GET", FakeRoute.SystemStatus, (_, _) => Task.FromResult(SmsScenarios.Operational())));
        MapPath(app, state, "/account/balance", new Operation("GET", FakeRoute.AccountBalance, (ctx, s) => Task.FromResult(Authorized(ctx, s) ? Balance(s) : SmsScenarios.InvalidToken())));
        MapPath(
            app,
            state,
            "/v1/messages",
            new Operation("POST", FakeRoute.SendMessages, Send),
            new Operation("DELETE", FakeRoute.CancelScheduled, Cancel));
        MapPath(app, state, "/v1/messages/delete", new Operation("DELETE", FakeRoute.CancelScheduled, Cancel));
        MapPath(app, state, "/v1/messages/senders", new Operation("GET", FakeRoute.Senders, (ctx, s) => Task.FromResult(Authorized(ctx, s) ? Senders(s) : SmsScenarios.InvalidToken())));
        MapPath(app, state, "/verify.php", new Operation("POST", FakeRoute.Otp, Otp));
    }

    // One mapping per path; other HTTP methods get the documented 405 body.
    private static void MapPath(IEndpointRouteBuilder app, FakeTaqnyatState state, string path, params Operation[] operations) =>
        app.Map(path, async ctx =>
        {
            var operation = operations.FirstOrDefault(o => HttpMethods.Equals(ctx.Request.Method, o.Method));
            var response = operation is null
                ? SmsScenarios.WrongMethod()
                : state.TakeOverride(operation.Route) ?? await operation.Behaviour(ctx, state);
            await Write(ctx, response);
        });

    private static async Task Write(HttpContext ctx, FakeResponse response)
    {
        if (response.Delay is { } delay)
        {
            await Task.Delay(delay, ctx.RequestAborted);
        }

        ctx.Response.StatusCode = response.StatusCode;
        ctx.Response.ContentType = response.ContentType;
        await ctx.Response.WriteAsync(response.Body, ctx.RequestAborted);
    }

    private static bool Authorized(HttpContext ctx, FakeTaqnyatState state) =>
        string.Equals(ctx.Request.Headers.Authorization.ToString(), $"Bearer {state.ExpectedToken}", StringComparison.Ordinal);

    private static FakeResponse Balance(FakeTaqnyatState state) => new(
        200,
        JsonSerializer.Serialize(new
        {
            statusCode = 200,
            accountStatus = "active",
            accountExpiryDate = "23-08-2031",
            balance = state.Balance.ToString("F3", CultureInfo.InvariantCulture),
            currency = "SAR",
        }));

    private static FakeResponse Senders(FakeTaqnyatState state) => new(
        201,
        JsonSerializer.Serialize(new
        {
            statusCode = 201,
            senders = state.ActiveSenders
                .Select(name => new { senderName = name, status = "active", destination = "KSA" })
                .Append(new { senderName = "Taqnyat-Intl", status = "active", destination = "international" }),
        }));

    private static async Task<FakeResponse> Send(HttpContext ctx, FakeTaqnyatState state)
    {
        if (!Authorized(ctx, state))
        {
            return SmsScenarios.InvalidToken();
        }

        using var doc = await ReadJson(ctx);
        if (doc is null || doc.RootElement.ValueKind != JsonValueKind.Object)
        {
            return DocumentedFailure(15);
        }

        var root = doc.RootElement;
        var recipients = Strings(root, "recipients");
        if (recipients.Count == 0 || recipients.Any(r => !IsInternationalNumber(r)))
        {
            return DocumentedFailure(15);
        }

        if (recipients.Count > 1000)
        {
            return DocumentedFailure(22);
        }

        var sender = Text(root, "sender");
        if (string.IsNullOrWhiteSpace(sender))
        {
            return DocumentedFailure(16);
        }

        if (!state.ActiveSenders.Contains(sender))
        {
            return DocumentedFailure(14);
        }

        var isTemplate = root.TryGetProperty("templateName", out var templateName);
        if (isTemplate)
        {
            if (!state.Templates.Contains(templateName.GetString() ?? string.Empty))
            {
                return TemplateFailure(131, "Template name does not exist or is not active");
            }
        }
        else if (string.IsNullOrWhiteSpace(Text(root, "body")))
        {
            return DocumentedFailure(17);
        }

        var scheduled = root.TryGetProperty("scheduledDatetime", out _);
        if (scheduled && root.TryGetProperty("deleteId", out var deleteId) && deleteId.TryGetInt64(out var id))
        {
            state.ScheduledIds.Add(id);
        }

        var accepted = $"[{string.Join(',', recipients)},]";
        var body = scheduled
            ? JsonSerializer.Serialize(new
            {
                statusCode = 201,
                messageId = state.NextMessageId(),
                balance = 0.026, // the docs show the scheduled response with "balance" instead of "cost"
                currency = "SAR",
                totalCount = recipients.Count,
                msgLength = 1,
                accepted,
                rejected = "[]",
            })
            : JsonSerializer.Serialize(new
            {
                statusCode = 201,
                messageId = state.NextMessageId(),
                cost = 0.026,
                currency = "SAR",
                totalCount = recipients.Count,
                msgLength = 1,
                accepted,
                rejected = "[]",
            });
        return new FakeResponse(201, body);
    }

    private static async Task<FakeResponse> Cancel(HttpContext ctx, FakeTaqnyatState state)
    {
        if (!Authorized(ctx, state))
        {
            return SmsScenarios.InvalidToken();
        }

        long? id = null;
        if (long.TryParse(ctx.Request.Query["deleteId"], CultureInfo.InvariantCulture, out var fromQuery))
        {
            id = fromQuery;
        }
        else
        {
            using var doc = await ReadJson(ctx);
            if (doc is not null && doc.RootElement.ValueKind == JsonValueKind.Object
                && doc.RootElement.TryGetProperty("deleteId", out var element) && element.TryGetInt64(out var fromBody))
            {
                id = fromBody;
            }
        }

        return id is { } known && state.ScheduledIds.Remove(known)
            ? new FakeResponse(201, """{"statusCode":201,"message":"Deleted successfully"}""")
            : SmsScenarios.InvalidDeleteKey();
    }

    private static async Task<FakeResponse> Otp(HttpContext ctx, FakeTaqnyatState state)
    {
        using var doc = await ReadJson(ctx);
        var root = doc?.RootElement ?? default;
        if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() > 0)
        {
            root = root[0];
        }

        var asJson = root.ValueKind == JsonValueKind.Object
            && root.TryGetProperty("returnJson", out var flag)
            && (flag.ValueKind == JsonValueKind.Number ? flag.GetInt32() == 1 : flag.GetString() == "1");

        FakeResponse Result(int code) => OtpScenarios.Result(code, asJson);

        if (root.ValueKind != JsonValueKind.Object || Text(root, "apiKey") != state.ExpectedToken)
        {
            return Result(1);
        }

        var numbers = Strings(root, "numbers");
        if (numbers.Count != 1 || !numbers[0].StartsWith("966", StringComparison.Ordinal))
        {
            return Result(3);
        }

        var sender = Text(root, "sender");
        var requestId = Text(root, "requestId");
        if (string.IsNullOrWhiteSpace(requestId) || sender is null || !state.ActiveSenders.Contains(sender))
        {
            return Result(6);
        }

        var activeKey = Text(root, "activeKey");
        if (activeKey is null)
        {
            if (state.Balance <= 0)
            {
                return Result(4);
            }

            if (state.OtpSessions.TryGetValue(requestId, out var existing) && !existing.Verified)
            {
                return asJson ? OtpScenarios.AlreadySent(60) : Result(7);
            }

            if (existing is { Verified: true })
            {
                return Result(13);
            }

            state.OtpSessions[requestId] = new OtpSession { Number = numbers[0], Code = state.OtpCode };
            return Result(5);
        }

        if (!state.OtpSessions.TryGetValue(requestId, out var session) || session.Number != numbers[0])
        {
            return Result(11);
        }

        if (session.Verified)
        {
            return Result(19);
        }

        if (session.FailedAttempts >= state.OtpMaxAttempts)
        {
            return Result(12);
        }

        if (activeKey == session.Code)
        {
            session.Verified = true;
            return Result(10);
        }

        session.FailedAttempts++;
        return Result(11);
    }

    private static FakeResponse DocumentedFailure(int code) =>
        SmsScenarios.Error(DocumentedSmsErrors.All.First(e => e.Code == code), includeErrorCode: false);

    private static FakeResponse TemplateFailure(int code, string message) =>
        new(400, JsonSerializer.Serialize(new { statusCode = 400, message, errorCode = code }));

    private static bool IsInternationalNumber(string number) =>
        number.Length is >= 8 and <= 15 && number.All(char.IsAsciiDigit) && number[0] != '0';

    private static Task<JsonDocument?> ReadJson(HttpContext ctx)
    {
        if (ctx.Items[BodyItemKey] is not string body || string.IsNullOrWhiteSpace(body))
        {
            return Task.FromResult<JsonDocument?>(null);
        }

        try
        {
            return Task.FromResult<JsonDocument?>(JsonDocument.Parse(body));
        }
        catch (JsonException)
        {
            return Task.FromResult<JsonDocument?>(null);
        }
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static List<string> Strings(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return [.. value.EnumerateArray().Select(e => e.ValueKind == JsonValueKind.String ? e.GetString()! : e.GetRawText())];
    }
}
