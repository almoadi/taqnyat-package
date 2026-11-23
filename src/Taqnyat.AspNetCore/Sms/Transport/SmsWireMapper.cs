using System.Globalization;

using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Sms.Configuration;
using Taqnyat.AspNetCore.Sms.Contracts;
using Taqnyat.AspNetCore.Sms.Transport.Wire;

namespace Taqnyat.AspNetCore.Sms.Transport;

/// <summary>
/// Pure translation between the public SMS models and the wire DTOs: formats and field quirks live here, HTTP does not.
/// Settings that influence formatting are passed in, so every method is trivially unit-testable.
/// </summary>
internal static class SmsWireMapper
{
    public static SendMessageWireRequest ToWire(SendSmsRequest request) => new()
    {
        Recipients = request.Recipients,
        Body = request.Body,
        Sender = request.Sender,
    };

    public static TemplateMessageWireRequest ToWire(SendTemplateSmsRequest request) => new()
    {
        Recipients = request.Recipients,
        TemplateName = request.TemplateName,
        Sender = request.Sender,
        CampaignName = request.CampaignName,
        Variables = request.Variables,
    };

    public static SendMessageWireRequest ToWire(ScheduleSmsRequest request, long deleteId, SmsOptions options) => new()
    {
        Recipients = request.Recipients,
        Body = request.Body,
        Sender = request.Sender,
        ScheduledDatetime = FormatSchedule(request.ScheduledAt, options),
        DeleteId = deleteId,
    };

    /// <summary>Converts to the configured time zone and formats with the configured pattern.</summary>
    public static string FormatSchedule(DateTimeOffset scheduledAt, SmsOptions options)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(options.ScheduleTimeZone);
        return TimeZoneInfo.ConvertTime(scheduledAt, zone).ToString(options.ScheduleDateTimeFormat, CultureInfo.InvariantCulture);
    }

    public static TaqnyatResult<SendSmsResult> ToSendResult(SendMessageWireResponse wire)
    {
        if (wire.MessageId is not { } messageId)
        {
            return Invalid<SendSmsResult>("the response did not contain a messageId.");
        }

        return TaqnyatResult<SendSmsResult>.Success(new SendSmsResult(
            messageId,
            wire.Cost ?? wire.Balance, // scheduled responses document the charge as "balance"
            wire.Currency,
            wire.TotalCount ?? 0,
            wire.MessageLength ?? 0,
            RecipientListParser.Parse(wire.Accepted),
            RecipientListParser.Parse(wire.Rejected)));
    }

    public static TaqnyatResult<AccountBalance> ToBalance(BalanceWireResponse wire, SmsOptions options)
    {
        if (wire.Balance is not { } balance)
        {
            return Invalid<AccountBalance>("the response did not contain a balance.");
        }

        return TaqnyatResult<AccountBalance>.Success(new AccountBalance(
            balance,
            wire.Currency ?? string.Empty,
            wire.AccountStatus ?? string.Empty,
            ParseExpiry(wire.AccountExpiryDate, options)));
    }

    public static IReadOnlyList<SenderInfo> ToSenders(SendersWireResponse wire) =>
    [
        .. (wire.Senders ?? [])
            .Where(s => !string.IsNullOrWhiteSpace(s.SenderName))
            .Select(s => new SenderInfo(
                s.SenderName!,
                s.Status ?? string.Empty,
                ParseDestination(s.Destination),
                s.Destination ?? string.Empty)),
    ];

    public static TaqnyatResult<ServiceStatus> ToStatus(bool isOperational, StatusWireResponse wire) =>
        wire.Status is { } status
            ? TaqnyatResult<ServiceStatus>.Success(new ServiceStatus(isOperational, status.Service, status.Description ?? string.Empty))
            : Invalid<ServiceStatus>("the response did not contain a status object.");

    private static DateOnly? ParseExpiry(string? text, SmsOptions options) =>
        DateOnly.TryParseExact(text, options.ExpiryDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

    private static SenderDestination ParseDestination(string? text) => text?.Trim().ToLowerInvariant() switch
    {
        "ksa" => SenderDestination.Ksa,
        "international" => SenderDestination.International,
        _ => SenderDestination.Other,
    };

    private static TaqnyatResult<T> Invalid<T>(string reason) =>
        TaqnyatResult<T>.Failure(new TaqnyatError(TaqnyatErrorKind.InvalidResponse, $"Unexpected Taqnyat response: {reason}"));
}
