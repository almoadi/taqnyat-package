using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Validation;

namespace Taqnyat.AspNetCore.Common.Configuration;

/// <summary>Fails application start-up when the shared settings are unusable.</summary>
internal sealed class TaqnyatOptionsValidator : IValidateOptions<TaqnyatOptions>
{
    public ValidateOptionsResult Validate(string? name, TaqnyatOptions options)
    {
        var errors = new ValidationErrors();

        errors.Require(
            OptionRules.IsSecureOrLoopbackUrl(options.BaseUrl, out _),
            $"{TaqnyatOptions.SectionName}:{nameof(options.BaseUrl)}",
            "must be an absolute https URL (http is only allowed for localhost).");

        errors.Require(
            options.Http.TimeoutSeconds is >= 1 and <= 600,
            $"{TaqnyatOptions.SectionName}:Http:{nameof(options.Http.TimeoutSeconds)}",
            "must be between 1 and 600.");

        errors.Require(
            options.Http.Retry.MaxAttempts is >= 1 and <= 10,
            $"{TaqnyatOptions.SectionName}:Http:Retry:{nameof(options.Http.Retry.MaxAttempts)}",
            "must be between 1 and 10.");

        errors.Require(
            options.Http.Retry.BaseDelayMs is >= 0 and <= 60_000,
            $"{TaqnyatOptions.SectionName}:Http:Retry:{nameof(options.Http.Retry.BaseDelayMs)}",
            "must be between 0 and 60000.");

        var phone = options.Phone;
        errors.Require(
            OptionRules.IsDigitsOnly(phone.DefaultCountryCode) && phone.DefaultCountryCode.Length <= 3 && phone.DefaultCountryCode[0] != '0',
            $"{TaqnyatOptions.SectionName}:Phone:{nameof(phone.DefaultCountryCode)}",
            "must be 1-3 digits without a leading 0 or '+'.");

        errors.Require(
            string.IsNullOrEmpty(phone.TrunkPrefix) || OptionRules.IsDigitsOnly(phone.TrunkPrefix),
            $"{TaqnyatOptions.SectionName}:Phone:{nameof(phone.TrunkPrefix)}",
            "must be empty or digits only.");

        errors.Require(
            phone.MinDigits >= 5 && phone.MaxDigits <= 15 && phone.MinDigits <= phone.MaxDigits,
            $"{TaqnyatOptions.SectionName}:Phone:{nameof(phone.MinDigits)}/{nameof(phone.MaxDigits)}",
            "must satisfy 5 <= MinDigits <= MaxDigits <= 15.");

        return errors.ToOptionsResult();
    }
}
