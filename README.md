# taqnyat-package

`Taqnyat.AspNetCore` — a clean, configurable **.NET 10 / ASP.NET Core** client for the
[Taqnyat](https://dev.taqnyat.sa) **SMS** and **OTP (Verify)** APIs.

* **Everything from app settings** — the library ships only defaults.
* **One responsibility per class** — contracts → services → transport.
* **Result objects** — every documented HTTP status, SMS error code and OTP result code is mapped.
* **Tested twice** — against an in-process fake of the Taqnyat API, and (opt-in) against the real API.

```
src/Taqnyat.AspNetCore/            the NuGet package
tests/Taqnyat.AspNetCore.TestKit/  fake Taqnyat server + fixtures (shared by tests)
tests/*.UnitTests, *.IntegrationTests, *.LiveTests
samples/Taqnyat.Sample.Api/        minimal API showing every feature
docs/                              architecture, configuration, status/error-code matrix, doc quirks
```

```bash
dotnet build Taqnyat.slnx
dotnet test  Taqnyat.slnx                         # unit + fake-server tests (offline)
TAQNYAT_LIVE=1 TAQNYAT_TOKEN=... dotnet test tests/Taqnyat.AspNetCore.LiveTests   # real API, opt-in
```
