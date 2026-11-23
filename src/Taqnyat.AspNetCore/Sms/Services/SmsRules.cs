using System.Globalization;

using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Validation;
using Taqnyat.AspNetCore.Sms.Configuration;

namespace Taqnyat.AspNetCore.Sms.Services;

/// <summary>Rules shared by several SMS requests (recipients, sender), kept in one place.</summary>
internal sealed class SmsRules(IOptionsMonitor<SmsOptions> options)
{
    public void CheckRecipients(ValidationErrors errors, IReadOnlyList<string>? recipients)
    {
        if (recipients is null || recipients.Count == 0)
        {
            errors.Add("recipients", "at least one recipient is required.");
            return;
        }

        var max = options.CurrentValue.MaxRecipientsPerRequest;
        errors.Require(
            recipients.Count <= max,
            "recipients",
            string.Create(CultureInfo.InvariantCulture, $"at most {max} recipients are allowed per request (got {recipients.Count})."));
    }

    public void CheckSender(ValidationErrors errors, string? requested) =>
        errors.Require(
            ResolveSender(requested) is not null,
            "sender",
            "a sender name is required: set it on the request or configure 'Taqnyat:Sms:DefaultSender'.");

    /// <summary>The sender to use: the request's, else the configured default; <see langword="null"/> when neither is set.</summary>
    public string? ResolveSender(string? requested)
    {
        if (!string.IsNullOrWhiteSpace(requested))
        {
            return requested.Trim();
        }

        var fallback = options.CurrentValue.DefaultSender;
        return string.IsNullOrWhiteSpace(fallback) ? null : fallback.Trim();
    }
}
