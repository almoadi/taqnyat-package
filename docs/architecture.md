# Architecture

Goals: **clean code, one responsibility per class, easy to maintain, nothing hard-coded**. The package is one NuGet
(`Taqnyat.AspNetCore`) with feature folders; each feature has the same three layers.

```
             your code
                 │ uses interfaces only
   ┌─────────────▼──────────────┐
   │ Contracts   (public)       │  ISmsSender · ISmsScheduler · ISenderNameProvider · IAccountBalanceProvider ·
   │                            │  IServiceStatusProvider · IOtpSender · IOtpVerifier · request/result records
   └─────────────▲──────────────┘
   ┌─────────────┴──────────────┐
   │ Services    (internal)     │  validate → normalise phone numbers → apply defaults → call → interpret
   └─────────────▲──────────────┘  never touches HttpClient or JSON field names
   ┌─────────────┴──────────────┐
   │ Transport   (internal)     │  *ApiClient (HTTP verbs/paths/JSON) · *WireMapper (domain ↔ DTO) ·
   │                            │  error catalogs · the ONLY place that knows vendor quirks
   └─────────────▲──────────────┘
                 │  Instrumented*ApiClient (metrics/traces)  →  named HttpClient
                 │  [resilience: retry idempotent calls only] → [BearerTokenHandler (SMS)] → network
```

## Folder map

```
src/Taqnyat.AspNetCore/
  Common/            Configuration · Auth · Results · Phone · Http · Text · Validation   (feature-agnostic)
  Sms/               Contracts · Configuration · Services · Transport (Wire, Errors)
  Otp/               Contracts · Configuration · Services · Transport (Wire, Errors)
  Webhooks/          options · parser · caller filter · endpoint · handler contract
  Diagnostics/       TaqnyatTelemetry · TaqnyatHealthCheck
  DependencyInjection/  AddTaqnyat · AddSms · AddOtp · AddWebhooks<T> · MapTaqnyatWebhook · AddTaqnyatCheck
tests/
  Taqnyat.AspNetCore.TestKit/            FakeTaqnyatServer (behavioural fake), scenarios, documented-code tables, helpers
  Taqnyat.AspNetCore.FakeServer/         the same fake on Kestrel (demos, offline live-test dry runs)
  Taqnyat.AspNetCore.UnitTests/          pure logic + coverage guards + documentation guards
  Taqnyat.AspNetCore.IntegrationTests/   real DI + options + HttpClient pipeline against the fake
  Taqnyat.AspNetCore.LiveTests/          real API, opt-in
samples/Taqnyat.Sample.Api/              minimal API using every feature
```

## One responsibility per class

| Class | Its only job |
|---|---|
| `TaqnyatOptions`, `SmsOptions`, `OtpOptions`, `WebhookOptions` | hold settings and their **defaults** |
| `*OptionsValidator` | refuse unusable settings at start-up |
| `OptionsApiTokenProvider` | answer "which token now?" (feature override → shared token) |
| `PhoneNumberNormalizer` | digits/`+`/`00`/local → Taqnyat's format; reject the ambiguous |
| `SendSmsRequestValidator` … (one per request) | business rules for one request type |
| `SmsRequestNormalizer`, `OtpPhonePreparer` | normalise recipients; enforce the OTP prefix rule |
| `SmsSender`, `SmsScheduler`, `OtpSender`, `OtpVerifier` | orchestrate one use case |
| `SenderNameProvider`, `AccountBalanceProvider`, `ServiceStatusProvider` | one read-only query each |
| `SmsApiClient`, `OtpApiClient` | HTTP verbs, paths, serialisation — nothing else |
| `SmsWireMapper`, `OtpWireMapper` | domain ↔ wire DTO (formats, field quirks) — pure functions |
| `SmsErrorCatalog`, `OtpResultCatalog` | the single table of vendor codes |
| `SmsErrorMapper` | response → `TaqnyatError` (catalog + HTTP fallback + message overrides) |
| `OtpResultInterpreter` | what a result code means for *this* operation |
| `OtpResponseParser` | read a bare code or tolerant JSON |
| `HttpExchange`, `HttpStatusErrorMapper` | transport failures / bare HTTP statuses → results |
| `BearerTokenHandler` | add the Authorization header |
| `Instrumented*ApiClient` | metrics and traces (decorator) |
| `WebhookEndpoint`, `CallerFilter`, `DeliveryStatusParser` | callback pipeline: gate, authorise caller, parse |

## Decisions

* **Result objects, not exceptions.** `TaqnyatResult<T>` carries a `TaqnyatError` (stable `Kind`). Only programmer errors
  (null arguments), cancellation and invalid *configuration* throw. A wrong OTP code is a normal outcome (`VerifyOtpResult`).
* **No automatic retry of anything that spends money.** Taqnyat has no idempotency key, so retrying a send could double-send
  and double-bill. Only idempotent GETs are retried; `IsTransient` tells *you* when a retry is reasonable.
* **Defaults live in options classes; everything is overridable.** Only wire identifiers (JSON property names, code enums)
  are in code. Settings are validated at start-up and hot-reloadable through `IOptionsMonitor`.
* **Anti-corruption layer.** Vendor quirks (string-encoded lists, `balance` vs `cost`, two cancel forms, array-wrapped OTP
  bodies …) are absorbed in `Transport/` and listed in [doc-quirks.md](doc-quirks.md); services and consumers never see them.
* **Fail closed.** Ambiguous phone numbers are rejected, not guessed; unknown vendor codes are preserved as `Unknown`;
  the webhook is off by default, size-limited, optionally IP-restricted, and only returns its pass phrase to allowed callers.
* **No secrets in logs, metrics or URLs.** Tokens, OTP codes, request ids, phone numbers and message text are never logged.
* **Safe with singletons.** Clients obtain `HttpClient`s from `IHttpClientFactory` per call, so handler rotation and
  reloaded settings work for long-lived services; user webhook handlers are resolved per request (scoped dependencies work).

## Extension points

Register your own implementation **before** `AddTaqnyat(...)` (the library uses `TryAdd`) or replace it afterwards:

| Interface | Default | Replace to … |
|---|---|---|
| `IApiTokenProvider` | reads configuration | fetch tokens from a vault, support multiple tenants |
| `IPhoneNumberNormalizer` | rules from `Taqnyat:Phone` | use libphonenumber |
| `IDeleteIdGenerator` | random id | derive cancel ids from your own keys |
| `IOtpRequestIdGenerator` | GUID | tie request ids to your login attempts |
| `IDeliveryStatusHandler` | *(you provide it)* | react to delivery statuses |
| `TimeProvider` | `TimeProvider.System` | control time in tests |

## Testing strategy

1. **Unit tests** — validators, normaliser, mappers, parsers, interpreters, options, plus **coverage guards** that compare
   the library's catalogs with an independent transcription of the docs and with these documents.
2. **Integration tests** — the real DI graph, option binding (incl. hot reload), `HttpClient` pipeline and resilience handler
   against an in-process behavioural fake of `api.taqnyat.sa`: every documented HTTP status on every operation and every
   documented code, with and without the optional fields.
3. **Live tests** — opt-in, tiered by cost, recording sanitised exchanges to settle the documentation quirks.
