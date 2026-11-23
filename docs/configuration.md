# Configuration reference

Everything operational is read from configuration (`appsettings.json`, environment variables, user secrets, a vault ...).
The library ships **only defaults**; [`appsettings.reference.json`](appsettings.reference.json) lists every setting with its
default value, and a test keeps that file identical to the defaults in code.

```csharp
builder.Services.AddTaqnyat(builder.Configuration)   // section "Taqnyat" (or AddTaqnyat(config, "MySection"))
    .AddSms().AddOtp().AddWebhooks<MyHandler>();
```

* Key paths use `:` (JSON nesting). As environment variables use `__`: `Taqnyat__Sms__DefaultSender`.
* Settings are read through `IOptionsMonitor`, so changes to a reloadable source (for example `appsettings.json` with
  `reloadOnChange`) apply **without a restart**. The one exception: `Taqnyat:BaseUrl` and `Taqnyat:Http:*` are applied when
  the pooled `HttpClient` handler rotates (about every two minutes).
* Settings are validated **at application start**; a bad value stops the app with a message naming the key.
* Code can override settings: `AddSms(o => o.DefaultSender = "MySender")` (applied after configuration).
* Lists are written as comma-separated strings (`"code,status"`) because .NET configuration binding *appends* to list
  defaults instead of replacing them; a configured string replaces the default completely.

> **Never commit the token.** Use `dotnet user-secrets set Taqnyat:ApiToken <token>`, the environment variable
> `Taqnyat__ApiToken`, or a vault. The token is never logged or written into a URL.

## Shared — `Taqnyat`

| Key | Default | Meaning |
|---|---|---|
| `Taqnyat:BaseUrl` | `https://api.taqnyat.sa/` | Root URL; feature endpoints are relative to it. Must be https (http only for localhost). |
| `Taqnyat:ApiToken` | *(none)* | Bearer token from the Taqnyat portal (Developer → Application). A feature can override it. |
| `Taqnyat:Http:TimeoutSeconds` | `30` | Total time budget of one call, including retries (1-600). |
| `Taqnyat:Http:Retry:Enabled` | `true` | Retry policy for **idempotent** calls only (balance, senders, status). Sending, scheduling, cancelling, OTP generate/check are **never** retried. |
| `Taqnyat:Http:Retry:MaxAttempts` | `3` | Total attempts including the first (1-10). |
| `Taqnyat:Http:Retry:BaseDelayMs` | `500` | Base of the exponential back-off with jitter (0-60000). |
| `Taqnyat:Phone:DefaultCountryCode` | `966` | Completes local numbers (`05…` → `9665…`). |
| `Taqnyat:Phone:TrunkPrefix` | `0` | Leading digit(s) replaced by the country code; empty disables local-number completion. |
| `Taqnyat:Phone:MinDigits` | `8` | Shortest accepted normalised number. |
| `Taqnyat:Phone:MaxDigits` | `15` | Longest accepted normalised number (E.164 limit). |

## SMS — `Taqnyat:Sms`

| Key | Default | Meaning |
|---|---|---|
| `Taqnyat:Sms:ApiToken` | *(none)* | Token used only for SMS; falls back to `Taqnyat:ApiToken`. |
| `Taqnyat:Sms:DefaultSender` | *(none)* | Sender name used when a request names none (case sensitive, must be active on your account). |
| `Taqnyat:Sms:MaxRecipientsPerRequest` | `1000` | Local limit per request (Taqnyat rejects more with code 22). Larger audiences must be batched by the caller. |
| `Taqnyat:Sms:ScheduleDateTimeFormat` | `yyyy-MM-ddTHH:mm` | Format of `scheduledDatetime`. |
| `Taqnyat:Sms:ScheduleTimeZone` | `Asia/Riyadh` | Time zone in which Taqnyat reads `scheduledDatetime` (the docs do not say; Riyadh is assumed). `DateTimeOffset` inputs are converted to it. |
| `Taqnyat:Sms:MinScheduleLeadMinutes` | `1` | A scheduled message must be at least this far in the future (checked before any call). |
| `Taqnyat:Sms:GeneratedDeleteIdMaxValue` | `2147483647` | Generated cancel ids are random numbers in `[1, value]`. Prefer passing your own `DeleteId`. |
| `Taqnyat:Sms:ExpiryDateFormat` | `dd-MM-yyyy` | Format of `accountExpiryDate` in the balance answer. |
| `Taqnyat:Sms:CancelScheduledMode` | `JsonBody` | `JsonBody` = `DELETE v1/messages` with `{"deleteId":…}`; `QueryString` = `DELETE v1/messages/delete?deleteId=…` (the docs show both). |
| `Taqnyat:Sms:Endpoints:Send` | `v1/messages` | Send, template send and schedule (POST). |
| `Taqnyat:Sms:Endpoints:CancelScheduled` | `v1/messages` | Cancel in `JsonBody` mode (DELETE). |
| `Taqnyat:Sms:Endpoints:CancelScheduledQuery` | `v1/messages/delete` | Cancel in `QueryString` mode (DELETE). |
| `Taqnyat:Sms:Endpoints:Senders` | `v1/messages/senders` | List sender names (GET). |
| `Taqnyat:Sms:Endpoints:Balance` | `account/balance` | Account balance (GET). |
| `Taqnyat:Sms:Endpoints:Status` | `system/status` | Platform status (GET, no authentication). |
| `Taqnyat:Sms:ErrorMessages:<code>` | *(empty)* | Replacement text per Taqnyat error code, e.g. `"14": "اسم المرسل غير مفعل"` to localise. |

## OTP — `Taqnyat:Otp`

| Key | Default | Meaning |
|---|---|---|
| `Taqnyat:Otp:ApiToken` | *(none)* | Token used only for OTP (sent as `apiKey` in the body); falls back to `Taqnyat:ApiToken`. |
| `Taqnyat:Otp:DefaultSender` | *(none)* | Sender used when a request names none. **Not** shared with `Taqnyat:Sms:DefaultSender`. |
| `Taqnyat:Otp:Endpoint` | `verify.php` | Path of the Verify API. |
| `Taqnyat:Otp:Method` | `sms` | Delivery method (`method`); Taqnyat supports `sms` only. |
| `Taqnyat:Otp:DefaultLanguage` | `Arabic` | `Arabic` (`ar`) or `English` (`en`). |
| `Taqnyat:Otp:ReturnJson` | `true` | Sends `returnJson=1` so answers arrive as JSON. When off, answers are a bare result code, which is also understood. |
| `Taqnyat:Otp:WrapBodyInArray` | `true` | Send the body as a one-element array, exactly like the documentation's samples. Turn off to send a plain object. |
| `Taqnyat:Otp:RequestIdFormat` | `N` | .NET GUID format of generated request ids (`N`, `D`, `B`, `P`, `X`). |
| `Taqnyat:Otp:RequiredNumberPrefix` | `966` | Numbers must start with this (the docs: "numbers started with international 966"). Empty disables the check. |
| `Taqnyat:Otp:ResponseCodeProperties` | `code,status,statusCode,result,resultCode` | JSON property names searched, in order, for the result code. The docs do not describe the JSON shape. |
| `Taqnyat:Otp:ResponseMessageProperties` | `message,msg,description` | JSON property names searched for the message. |
| `Taqnyat:Otp:ResponseRetryAfterProperties` | `retryAfter,retry_after,seconds,remaining` | JSON property names searched for "seconds until you may resend" (result code 7). |
| `Taqnyat:Otp:ErrorMessages:<code>` | *(empty)* | Replacement text per OTP result code. |

## Webhook — `Taqnyat:Webhook`

The delivery-status callback is **off by default**. Taqnyat's callbacks are unsigned, so restrict who may call it.

| Key | Default | Meaning |
|---|---|---|
| `Taqnyat:Webhook:Enabled` | `false` | Turns the endpoint on (it answers 404 otherwise). |
| `Taqnyat:Webhook:Path` | `/taqnyat/callback` | Route (fixed when the app maps it). Use an unguessable path. |
| `Taqnyat:Webhook:Passphrase` | *(none)* | The pass phrase configured in the Taqnyat portal; returned (200, text) once the update was handled. Required when enabled. |
| `Taqnyat:Webhook:AllowedIpRanges` | *(empty)* | Comma-separated IPs/CIDRs allowed to call. Empty allows everyone (not recommended). Behind a proxy, enable forwarded headers. |
| `Taqnyat:Webhook:MaxBodyBytes` | `65536` | Largest accepted body. |
| `Taqnyat:Webhook:MessageIdProperties` | `messageId,msgId,message_id,id` | Field names holding the message id (payload is undocumented). |
| `Taqnyat:Webhook:StatusProperties` | `status,state,deliveryStatus,delivery_status` | Field names holding the delivery status. |
| `Taqnyat:Webhook:RecipientProperties` | `number,recipient,mobile,to,msisdn` | Field names holding the recipient. |
