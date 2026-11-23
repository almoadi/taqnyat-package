# Taqnyat.AspNetCore

ASP.NET Core (.NET 10) client for the [Taqnyat](https://dev.taqnyat.sa) **SMS** and **OTP (Verify)** APIs.

```csharp
builder.Services
    .AddTaqnyat(builder.Configuration)   // reads the "Taqnyat" section
    .AddSms()
    .AddOtp();
```

```csharp
var sent = await smsSender.SendAsync(new SendSmsRequest { Recipients = ["0500000000"], Body = "Hello" });
var code = await otpSender.SendAsync(new SendOtpRequest { PhoneNumber = "0500000000" });
var ok   = await otpVerifier.VerifyAsync(new VerifyOtpRequest { PhoneNumber = "0500000000", RequestId = code.Value!.RequestId, Code = "1234" });
```

* Everything operational (URLs, endpoints, tokens, limits, formats, retry policy, defaults) comes from
  `appsettings.json`; the library only ships defaults.
* Failures are `TaqnyatResult<T>` values with a stable `Kind` — every documented status and error code is mapped.
* Sends are never retried automatically; tokens, phone numbers, OTP codes and message text are never logged.

Full documentation: configuration reference, architecture and the status/error-code matrix are in the repository's `docs/`.
