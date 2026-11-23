# Status and error-code coverage

Every status and code in the Taqnyat documentation is handled. The tables below are checked by tests
(`StatusDocumentationTests`, `SmsErrorCatalogTests`, `OtpResultCatalogTests`): adding or removing a code in the library, in
the transcription of the docs (`tests/Taqnyat.AspNetCore.TestKit/Documented`) or in this file without the others fails the build.
Each code is also exercised end-to-end against the fake server (`SmsStatusCoverageTests`, `OtpStatusCoverageTests`).

Failures are returned as `TaqnyatResult<T>` with a `TaqnyatError`: `Kind` (stable, branch on it), `VendorCode`,
`HttpStatusCode`, `IsTransient` (advice only — sends are never retried automatically), `Message`, `Details`.
Anything the library does not recognise is kept (`Kind = Unknown`, raw code and text preserved) rather than lost.

## HTTP statuses

| Status | Where | Result |
|---|---|---|
| 200 | balance, status, OTP answers | success |
| 201 | send, template, schedule, cancel, senders | success |
| 400 | any | SMS: classified by `errorCode` or message (see below); `/system/status`: a *successful* `ServiceStatus` with `IsOperational = false`; OTP: documented result code if the body carries one, else `Validation` |
| 401 | any | `Authentication` (`invalid credentials information`) |
| 403 | any | `Authentication` |
| 404 | any | `NotFound` |
| 405 | any | `MethodNotAllowed` (misconfigured endpoint/method) |
| 408 | any | `Timeout`, transient |
| 422 | cancel | `NotFound` (`Invalid deleteKey`); elsewhere `Validation` |
| 429 | any | `RateLimited`, transient |
| 5xx | any | `ServiceUnavailable`, transient (HTML/empty bodies are fine) |
| timeout | any | `Timeout`, transient |
| network failure | any | `Network`, transient |
| unreadable 2xx body | any | `InvalidResponse` |

401/405/422 are the statuses the docs list; the others are handled defensively. Idempotent GETs are retried on transient
failures (configurable); POST/DELETE never are.

## SMS error codes

Taqnyat returns HTTP 400 with `{"statusCode":400,"message":"…","errorCode":N}`. The docs' sample 400 bodies show **no**
`errorCode` for non-template errors, so a code is recognised either from `errorCode` or from the message alone.

| Code | Vendor message | `Kind` | Transient | `SmsErrorCode` |
|---|---|---|---|---|
| 2 | Your balance is 0 | `InsufficientBalance` | no | `BalanceIsZero` |
| 3 | Your balance is not enough | `InsufficientBalance` | no | `BalanceNotEnough` |
| 6 | SMS-API not responding , please try again | `ServiceUnavailable` | yes | `ApiNotResponding` |
| 13 | Sender Name is not accepted | `InvalidSender` | no | `SenderNotAccepted` |
| 14 | Sender Name not active | `InvalidSender` | no | `SenderNotActive` |
| 15 | Mobile(s) number(s) is not specified or incorrect | `InvalidRecipient` | no | `InvalidRecipients` |
| 16 | Sender Name is not specified | `Validation` | no | `SenderMissing` |
| 17 | Message text is not specified | `Validation` | no | `BodyMissing` |
| 18 | Sending SMS stopped from support | `AccountRestricted` | no | `SendingStoppedBySupport` |
| 21 | no data for this msg | `NoData` | no | `NoData` |
| 22 | The number of recipients is greater than 1000 | `Validation` | no | `TooManyRecipients` |
| 24 | Sender Name is expired | `InvalidSender` | no | `SenderExpired` |
| 101 | sending by API is disabled | `AccountRestricted` | no | `SendingByApiDisabled` |
| 102 | this ip Not authorized to using the API | `AccountRestricted` | no | `IpNotAuthorized` |
| 103 | this country Not authorized to using the API | `AccountRestricted` | no | `CountryNotAuthorized` |
| 104 | you can't use proxy to send | `AccountRestricted` | no | `ProxyNotAllowed` |
| 130 | Error while checking the template | `Template` | yes | `TemplateCheckFailed` |
| 131 | Template name does not exist or is not active | `Template` | no | `TemplateNotFound` |
| 132 | Invalid template variable configuration · Undefined type for variable: {variableName} | `Template` | no | `TemplateVariablesConfigInvalid` |
| 133 | Invalid variables format | `Template` | no | `TemplateVariablesFormatInvalid` |
| 134 | Variables count does not match template. Expected: {count} | `Template` | no | `TemplateVariablesCountMismatch` |
| 135 | Missing variable: {variableName} | `Template` | no | `TemplateVariableMissing` |
| 136 | Invalid value for variable: {variableName} · Invalid characters or spaces in variable: {variableName} | `Template` | no | `TemplateVariableValueInvalid` |
| 137 | Variable {variableName} exceeds maximum length: {maxLength} | `Template` | no | `TemplateVariableTooLong` |
| 138 | Invalid type for variable {variableName}. Expected: {type} | `Template` | no | `TemplateVariableTypeMismatch` |
| 139 | Company name is missing for awareness template | `Template` | no | `TemplateCompanyNameMissing` |

Codes 132 and 136 have two documented messages each; both map to the one code. Placeholder values (`variableName`,
`count`, `maxLength`, `type`) are extracted into `TaqnyatError.Details`. Texts can be replaced (e.g. localised) with
`Taqnyat:Sms:ErrorMessages:<code>`. Codes outside this table (HTTP 400) become `Kind = Unknown` with the raw code kept.

Locally, before any call: empty/oversized recipient lists, blank body/template, missing sender, malformed phone numbers and
schedule times in the past are rejected as `Validation`/`InvalidRecipient` and **never reach the network**.

## OTP result codes

The Verify API answers with a result code (HTTP 200). What a code *means* depends on the operation: a wrong code is a normal
outcome of a check, not a failure. Business outcomes are a **successful** `VerifyOtpResult`; operational problems are failed results.

| Code | Vendor meaning | `SendAsync` | `VerifyAsync` |
|---|---|---|---|
| 0 | Connection failed to Taqnyat server | `Network`, transient | `Network`, transient |
| 1 | invalid apiKey | `Authentication` | `Authentication` |
| 3 | Mobile number is not specified or incorrect. | `InvalidRecipient` | `InvalidRecipient` |
| 4 | Your balance is not enough. | `InsufficientBalance` | `InsufficientBalance` |
| 5 | Activation code sent successfully. | **success** | `InvalidResponse` (unexpected) |
| 6 | Unknown error (sender not authorised, balance 0 ...) | `Unknown` | `Unknown` |
| 7 | The activation code has already been sent; re-send after some seconds | `RateLimited`, transient, `Details["retryAfterSeconds"]` when reported | `InvalidResponse` (unexpected) |
| 8 | Allowed number of attempts exceeded; use a new requestId | `RateLimited` | **outcome** `AttemptsExhausted` |
| 10 | Activation process completed successfully. | `InvalidResponse` (unexpected) | **outcome** `Verified` |
| 11 | Activation code is incorrect. | `InvalidResponse` (unexpected) | **outcome** `InvalidCode` |
| 12 | Attempts to enter activation code have been exhausted. | `InvalidResponse` (unexpected) | **outcome** `AttemptsExhausted` |
| 13 | This number is activated. | `Conflict` | **outcome** `AlreadyVerified` |
| 19 | Mobile number is already verified | `Conflict` | **outcome** `AlreadyVerified` |

Every row is tested for both operations, for answers delivered as JSON and as a bare code. Unrecognised codes keep their
number (`Kind = Unknown`). Texts can be replaced with `Taqnyat:Otp:ErrorMessages:<code>`.

## Other statuses

| Value | Where | Handling |
|---|---|---|
| `accountStatus` (`active`) | balance | kept as text; `AccountBalance.IsActive` |
| sender `status` (`active`) | senders | kept as text; `SenderInfo.IsActive` |
| sender `destination` (`KSA`, `international`) | senders | `SenderDestination.Ksa/International`; anything else → `Other` with the raw text in `DestinationName` |
| `/system/status` `service` / `description` | status | `ServiceStatus`; HTTP 400 ⇒ `IsOperational = false` |
| callback delivery statuses | webhook | **undocumented**; delivered as text in `DeliveryStatusUpdate.Status` plus all fields |
