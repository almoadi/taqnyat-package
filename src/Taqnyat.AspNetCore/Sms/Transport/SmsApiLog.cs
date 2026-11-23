using Microsoft.Extensions.Logging;

using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.Sms.Transport;

/// <summary>Source-generated log messages. Bodies, tokens and phone numbers are never logged.</summary>
internal static partial class SmsApiLog
{
    [LoggerMessage(EventId = 1, Level = LogLevel.Debug, Message = "Taqnyat SMS {Operation}: HTTP {StatusCode} in {ElapsedMs} ms")]
    public static partial void Completed(ILogger logger, string operation, int statusCode, double elapsedMs);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "Taqnyat SMS {Operation} failed: {Kind} (vendor code {VendorCode}, HTTP {StatusCode})")]
    public static partial void Failed(ILogger logger, string operation, TaqnyatErrorKind kind, int? vendorCode, int? statusCode);
}
