using Microsoft.Extensions.Logging;

using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.Otp.Transport;

/// <summary>Source-generated log messages. The api key, codes, request ids and phone numbers are never logged.</summary>
internal static partial class OtpApiLog
{
    [LoggerMessage(EventId = 1, Level = LogLevel.Debug, Message = "Taqnyat OTP {Operation}: HTTP {StatusCode}, result code {ResultCode} in {ElapsedMs} ms")]
    public static partial void Completed(ILogger logger, string operation, int statusCode, int? resultCode, double elapsedMs);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "Taqnyat OTP {Operation} failed: {Kind} (HTTP {StatusCode})")]
    public static partial void Failed(ILogger logger, string operation, TaqnyatErrorKind kind, int? statusCode);
}
