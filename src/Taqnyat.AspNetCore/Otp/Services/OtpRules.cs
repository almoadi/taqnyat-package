using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Validation;
using Taqnyat.AspNetCore.Otp.Configuration;
using Taqnyat.AspNetCore.Otp.Contracts;

namespace Taqnyat.AspNetCore.Otp.Services;

/// <summary>Rules and defaults shared by the send and verify requests.</summary>
internal sealed class OtpRules(IOptionsMonitor<OtpOptions> options)
{
    public static void CheckPhone(ValidationErrors errors, string? phoneNumber) =>
        errors.Require(!string.IsNullOrWhiteSpace(phoneNumber), "phoneNumber", "the phone number is required.");

    public void CheckSender(ValidationErrors errors, string? requested) =>
        errors.Require(
            ResolveSender(requested) is not null,
            "sender",
            "a sender name is required: set it on the request or configure 'Taqnyat:Otp:DefaultSender'.");

    public static void CheckLanguage(ValidationErrors errors, OtpLanguage? language) =>
        errors.Require(language is null || Enum.IsDefined(language.Value), "language", "must be Arabic or English.");

    public string? ResolveSender(string? requested)
    {
        if (!string.IsNullOrWhiteSpace(requested))
        {
            return requested.Trim();
        }

        var fallback = options.CurrentValue.DefaultSender;
        return string.IsNullOrWhiteSpace(fallback) ? null : fallback.Trim();
    }

    public OtpLanguage ResolveLanguage(OtpLanguage? requested) => requested ?? options.CurrentValue.DefaultLanguage;
}
