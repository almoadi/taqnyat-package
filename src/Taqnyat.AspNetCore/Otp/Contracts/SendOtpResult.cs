namespace Taqnyat.AspNetCore.Otp.Contracts;

/// <summary>The code was generated and sent.</summary>
/// <param name="RequestId">Keep this: it is required to verify the code.</param>
/// <param name="Message">Taqnyat's confirmation text.</param>
public sealed record SendOtpResult(string RequestId, string Message);
