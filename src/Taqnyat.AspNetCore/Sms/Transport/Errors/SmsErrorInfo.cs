using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Common.Text;

namespace Taqnyat.AspNetCore.Sms.Transport.Errors;

/// <summary>One row of the SMS error table: how a code is classified and which vendor texts it appears with.</summary>
internal sealed class SmsErrorInfo
{
    private readonly MessageTemplate[] _templates;

    public SmsErrorInfo(SmsErrorCode code, TaqnyatErrorKind kind, bool isTransient, params string[] vendorMessages)
    {
        Code = code;
        Kind = kind;
        IsTransient = isTransient;
        VendorMessages = vendorMessages;
        _templates = [.. vendorMessages.Select(m => new MessageTemplate(m))];
    }

    public SmsErrorCode Code { get; }

    public TaqnyatErrorKind Kind { get; }

    public bool IsTransient { get; }

    /// <summary>The texts Taqnyat documents for this code; may contain <c>{placeholders}</c>.</summary>
    public IReadOnlyList<string> VendorMessages { get; }

    /// <summary>Whether <paramref name="message"/> is one of this code's documented texts; extracts placeholder values.</summary>
    public bool TryMatchMessage(string? message, out IReadOnlyDictionary<string, string> details)
    {
        foreach (var template in _templates)
        {
            if (template.TryMatch(message, out details))
            {
                return true;
            }
        }

        details = System.Collections.ObjectModel.ReadOnlyDictionary<string, string>.Empty;
        return false;
    }
}
