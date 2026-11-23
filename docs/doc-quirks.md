# Documentation quirks and how they are handled

Taqnyat's documentation (https://dev.taqnyat.sa/en/doc/sms and `/doc/verify`) is inconsistent in places, and silent on a
few things. The library follows the docs **literally** by default, keeps each quirk inside the wire layer
(`Sms/Transport`, `Otp/Transport`), and makes the uncertain ones switchable by configuration.

**"Verified live" is *no* for every row: no API credential was available when this was written.** Run the opt-in live tests
(`tests/Taqnyat.AspNetCore.LiveTests/README.md`); they record sanitised exchanges that settle each row.

| # | The docs say | Handling | Setting | Verified live |
|---|---|---|---|---|
| 1 | SMS: `Authorization: Bearer`. OTP: the token goes in the **body** as `apiKey`. | Two auth strategies (`BearerTokenHandler`; `apiKey` in `OtpWireRequest`). | `Taqnyat:ApiToken`, per feature `…:Sms:ApiToken` / `…:Otp:ApiToken` | no |
| 2 | Examples also pass the token as `?bearerTokens=` in the URL. | Deliberately **not** used: tokens in URLs leak into logs. | — | n/a |
| 3 | `accepted`/`rejected` are strings like `"[966500000000,]"`. | `RecipientListParser` accepts that, plain lists and real JSON arrays. | — | no |
| 4 | The *schedule* response reports the charge as `balance`, send as `cost`. | `Cost = cost ?? balance`. | — | no |
| 5 | `deleteId` is a number in curl samples, a string in the .NET sample. | Sent as a JSON number (`long`). | — | no |
| 6 | Cancel is `DELETE /v1/messages` + JSON body in the curl sample, but `/v1/messages/delete?deleteId=` in the text. | Both implemented. Default = the curl sample. | `Taqnyat:Sms:CancelScheduledMode`, `…:Endpoints:CancelScheduled(Query)` | no — the live schedule test reports which works |
| 7 | Sample 400 bodies show no `errorCode` for non-template errors. | Classified by `errorCode` **or** by message (tolerant of odd spacing such as `"not responding , please"`). | — | no |
| 8 | Codes 132 and 136 each list two messages. | One code, both messages matched; placeholder values extracted. | — | no |
| 9 | `/system/status` returns 400 + a status body during maintenance. | A 400 with a status object is a *successful* `ServiceStatus(IsOperational=false)`. | — | no |
| 10 | `scheduledDatetime` has no time zone (`2020-09-30T14:26`). | Assumed Riyadh time; inputs are `DateTimeOffset` and converted. | `Taqnyat:Sms:ScheduleTimeZone`, `…:ScheduleDateTimeFormat` | no |
| 11 | OTP samples wrap the request in a JSON array. | Sent as a one-element array, exactly like the samples. | `Taqnyat:Otp:WrapBodyInArray` | no |
| 12 | OTP `returnJson=1` returns JSON, but its shape is not described. Without it, a bare code. | Both parsed; JSON property names are searched (`code`, `status`, …), nested one level, from settings. | `Taqnyat:Otp:ResponseCodeProperties`, `…MessageProperties`, `…RetryAfterProperties`, `…:ReturnJson` | no |
| 13 | "Generate" and "check" are the same URL (`/verify.php`); check adds `activeKey`. | One endpoint, two operations (`IOtpSender`, `IOtpVerifier`). | `Taqnyat:Otp:Endpoint` | no |
| 14 | OTP numbers "started with international 966". | Enforced locally (default `966`); other countries need the setting changed. | `Taqnyat:Otp:RequiredNumberPrefix` | no |
| 15 | `requestId` is required and must be reused when checking. | Generated (GUID) when omitted and returned in `SendOtpResult.RequestId`. | `Taqnyat:Otp:RequestIdFormat` | no |
| 16 | Callback ("webhook"): configured in the portal with a pass phrase that must be sent back, three retries. **The payload and HTTP method are not documented**; the sample under "Callback" is a copy of the senders sample. | POST endpoint, tolerant JSON/array/form parsing keeping every field; field names from settings; answers the pass phrase after the handler succeeds (500 otherwise ⇒ Taqnyat retries). Off by default, IP allow-list available. | `Taqnyat:Webhook:*` | no — needs a real callback |
| 17 | Sender / account `status` shows only `active`. | Raw text kept; `IsActive` convenience. | — | no |
| 18 | Max 1000 recipients per request. | Local limit, setting. Batching larger audiences is the caller's job (not automated: it changes the meaning of `messageId`). | `Taqnyat:Sms:MaxRecipientsPerRequest` | no |
| 19 | The OpenAPI file linked from the docs (`github.com/taqnyat/OpenAPI`, `sms/v1/openapi.yaml`) was **not** consulted: the repository could not be attached in this session. | Reconcile it with the fixtures when available. | — | n/a |
