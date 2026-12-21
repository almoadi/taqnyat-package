# taqnyat-package

`Taqnyat.AspNetCore` — a clean, configurable **.NET 10 / ASP.NET Core** client for the
[Taqnyat](https://dev.taqnyat.sa) **SMS** and **OTP (Verify)** APIs.

* **Everything from app settings** — the library ships only defaults ([reference](docs/appsettings.reference.json)).
* **One responsibility per class** — contracts → services → transport ([architecture](docs/architecture.md)).
* **Every documented status and code handled** — as `TaqnyatResult<T>`, no exceptions for expected failures ([matrix](docs/status-and-error-codes.md)).
* **Safe by default** — sends are never auto-retried, tokens/numbers/codes never logged, webhook off until you enable it.
* **Tested twice** — against an in-process fake of the Taqnyat API, and (opt-in) against the real API.

## Quick start

```csharp
// Program.cs
builder.Services
    .AddTaqnyat(builder.Configuration)      // reads the "Taqnyat" section
    .AddSms()
    .AddOtp()
    .AddWebhooks<MyDeliveryHandler>();      // optional
builder.Services.AddHealthChecks().AddTaqnyatCheck();      // optional

app.MapTaqnyatWebhook();                    // optional; 404 until Taqnyat:Webhook:Enabled
```

```jsonc
// appsettings.json  (token via user-secrets / env var Taqnyat__ApiToken — never commit it)
{ "Taqnyat": { "Sms": { "DefaultSender": "MySender" }, "Otp": { "DefaultSender": "MySender" } } }
```

```csharp
// SMS
var sent = await sms.SendAsync(new SendSmsRequest { Recipients = ["0500000000"], Body = "Hello" });
if (!sent.IsSuccess) { /* sent.Error.Kind, .VendorCode, .IsTransient, .Message */ }

// OTP
var otp = await otpSender.SendAsync(new SendOtpRequest { PhoneNumber = "0500000000" });   // keep otp.Value.RequestId
var check = await otpVerifier.VerifyAsync(new VerifyOtpRequest { PhoneNumber = "0500000000", RequestId = id, Code = "1234" });
if (check.IsSuccess && check.Value.IsVerified) { /* logged in */ }   // a wrong code is Status = InvalidCode, not an error
```

| Feature | Interfaces |
|---|---|
| SMS | `ISmsSender` (send, template), `ISmsScheduler` (schedule, cancel), `ISenderNameProvider`, `IAccountBalanceProvider`, `IServiceStatusProvider` |
| OTP | `IOtpSender`, `IOtpVerifier` |
| Delivery status | `IDeliveryStatusHandler` + `MapTaqnyatWebhook()` |
| Observability | `TaqnyatTelemetry.Name` (OpenTelemetry source + meter), `AddTaqnyatCheck()` |

## Repository layout

```
src/Taqnyat.AspNetCore/            the NuGet package
tests/Taqnyat.AspNetCore.TestKit/  fake Taqnyat server + scenarios + documented-code tables
tests/Taqnyat.AspNetCore.FakeServer/  the fake on Kestrel (demos)
tests/*.UnitTests, *.IntegrationTests, *.LiveTests
samples/Taqnyat.Sample.Api/        minimal API showing every feature
docs/                              architecture, configuration, status/error codes, documentation quirks
```

## Build and test

```bash
dotnet build Taqnyat.slnx
dotnet test  Taqnyat.slnx                      # unit + fake-server tests, offline (live tests are skipped)

# real API, opt-in, by cost tier (see tests/Taqnyat.AspNetCore.LiveTests/README.md)
TAQNYAT_LIVE=1 TAQNYAT_TOKEN=... dotnet test tests/Taqnyat.AspNetCore.LiveTests

# try the sample against the offline fake
dotnet run --project tests/Taqnyat.AspNetCore.FakeServer -- --urls http://localhost:5099 &
ASPNETCORE_ENVIRONMENT=Development dotnet run --project samples/Taqnyat.Sample.Api
```

## Publishing

Pushing a tag `vX.Y.Z` runs [`publish.yml`](.github/workflows/publish.yml): it tests, then packs and publishes **both**
`Taqnyat.AspNetCore` and `Taqnyat.AspNetCore.TestKit` at version `X.Y.Z` to GitHub Packages, using the workflow's own
`GITHUB_TOKEN` (no personal access token). The feed is private, like this repository:

```
https://nuget.pkg.github.com/almoadi/index.json
```

```bash
git tag v0.1.0 && git push origin v0.1.0
```

To restore the packages, a consumer needs one of:

* **a token with `read:packages`** on the feed (a personal access token for local work; never commit it), or
* **Actions access** granted on each package: *Package settings → Manage Actions access → add the consuming repository*.
  That repository's workflows can then restore with their own `GITHUB_TOKEN` (`permissions: packages: read`).

```xml
<!-- nuget.config in the consuming repository; the token comes from an environment variable -->
<configuration>
  <packageSources>
    <add key="taqnyat" value="https://nuget.pkg.github.com/almoadi/index.json" />
  </packageSources>
  <packageSourceCredentials>
    <taqnyat>
      <add key="Username" value="almoadi" />
      <add key="ClearTextPassword" value="%GH_PACKAGES_TOKEN%" />
    </taqnyat>
  </packageSourceCredentials>
</configuration>
```

## Status

* All documented SMS and OTP codes are covered by tests against the fake and by guards against the docs.
* **Not yet run against the real API** (no credential was available while building). The documentation is inconsistent in
  places; each uncertainty is listed with its configuration switch in [docs/doc-quirks.md](docs/doc-quirks.md) and is meant to be
  settled with one run of the live tests.
* No license has been chosen yet — add a `LICENSE` file and `PackageLicenseExpression` before publishing.
