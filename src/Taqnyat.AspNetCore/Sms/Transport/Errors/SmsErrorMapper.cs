using System.Net;

using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Http;
using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Sms.Configuration;
using Taqnyat.AspNetCore.Sms.Transport.Wire;

namespace Taqnyat.AspNetCore.Sms.Transport.Errors;

/// <summary>
/// Turns a non-success SMS response into a <see cref="TaqnyatError"/>: the vendor code (or, failing that, the
/// message) is looked up in <see cref="SmsErrorCatalog"/>; anything else falls back to the bare HTTP status.
/// </summary>
internal sealed class SmsErrorMapper(IOptionsMonitor<SmsOptions> options)
{
    public TaqnyatError Map(HttpStatusCode status, ErrorWireResponse? envelope)
    {
        var vendorMessage = envelope?.Message;
        var vendorCode = envelope?.ErrorCode;

        var info = Find(vendorCode, vendorMessage, out var details);
        if (info is null)
        {
            var fallback = HttpStatusErrorMapper.Map(status, vendorMessage);
            var kind = vendorCode is not null && status == HttpStatusCode.BadRequest ? TaqnyatErrorKind.Unknown : fallback.Kind;
            return fallback with
            {
                Kind = kind,
                VendorCode = vendorCode,
                Message = Override(vendorCode) ?? fallback.Message,
            };
        }

        return new TaqnyatError(
            info.Kind,
            Override((int)info.Code) ?? (string.IsNullOrWhiteSpace(vendorMessage) ? info.VendorMessages[0] : vendorMessage))
        {
            HttpStatusCode = (int)status,
            VendorCode = (int)info.Code,
            IsTransient = info.IsTransient,
            Details = details,
        };
    }

    private static SmsErrorInfo? Find(int? code, string? message, out IReadOnlyDictionary<string, string> details)
    {
        if (code is { } known && SmsErrorCatalog.TryGetByCode(known, out var byCode))
        {
            byCode.TryMatchMessage(message, out details);
            return byCode;
        }

        if (SmsErrorCatalog.TryGetByMessage(message, out var byMessage, out details))
        {
            return byMessage;
        }

        details = System.Collections.ObjectModel.ReadOnlyDictionary<string, string>.Empty;
        return null;
    }

    private string? Override(int? code) =>
        code is { } value && options.CurrentValue.ErrorMessages.TryGetValue(value, out var text) ? text : null;
}
