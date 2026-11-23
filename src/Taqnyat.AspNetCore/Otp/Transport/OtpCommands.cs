using Taqnyat.AspNetCore.Otp.Contracts;

namespace Taqnyat.AspNetCore.Otp.Transport;

/// <summary>A prepared (validated, normalised, defaulted) request to generate and send a code.</summary>
internal sealed record OtpSendCommand(string PhoneNumber, string Sender, OtpLanguage Language, string RequestId, string? Note);

/// <summary>A prepared request to check a code.</summary>
internal sealed record OtpCheckCommand(string PhoneNumber, string Sender, OtpLanguage Language, string RequestId, string Code);

/// <summary>What Taqnyat answered: a result code (which may be an error code), text and an optional wait time.</summary>
internal sealed record OtpApiResponse(int Code, string? Message, TimeSpan? RetryAfter);
