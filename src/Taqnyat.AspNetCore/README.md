# Taqnyat.AspNetCore

ASP.NET Core (.NET 10) client for the [Taqnyat](https://dev.taqnyat.sa) **SMS** and **OTP (Verify)** APIs.

```csharp
builder.Services
    .AddTaqnyat(builder.Configuration)   // reads the "Taqnyat" section
    .AddSms()
    .AddOtp();
```

Everything operational (URLs, endpoints, tokens, limits, formats, retry policy, defaults) comes from
`appsettings.json`; the library only ships defaults. See the repository `docs/configuration.md`.
