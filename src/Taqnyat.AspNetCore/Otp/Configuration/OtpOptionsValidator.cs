using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Configuration;
using Taqnyat.AspNetCore.Common.Validation;

namespace Taqnyat.AspNetCore.Otp.Configuration;

/// <summary>Fails application start-up when the OTP settings (or the token it needs) are unusable.</summary>
internal sealed class OtpOptionsValidator(IOptionsMonitor<TaqnyatOptions> sharedOptions) : IValidateOptions<OtpOptions>
{
    private const string Prefix = $"{TaqnyatOptions.SectionName}:{OtpOptions.SectionName}";
    private static readonly string[] GuidFormats = ["N", "D", "B", "P", "X"];

    public ValidateOptionsResult Validate(string? name, OtpOptions options)
    {
        var errors = new ValidationErrors();

        errors.Require(
            !string.IsNullOrWhiteSpace(options.ApiToken) || !string.IsNullOrWhiteSpace(sharedOptions.CurrentValue.ApiToken),
            $"{Prefix}:{nameof(options.ApiToken)}",
            $"no API token: set '{TaqnyatOptions.SectionName}:ApiToken' or '{Prefix}:ApiToken'.");

        errors.Require(OptionRules.IsRelativePath(options.Endpoint), $"{Prefix}:{nameof(options.Endpoint)}", "must be a relative path such as 'verify.php'.");
        errors.Require(!string.IsNullOrWhiteSpace(options.Method), $"{Prefix}:{nameof(options.Method)}", "must not be blank.");
        errors.Require(Enum.IsDefined(options.DefaultLanguage), $"{Prefix}:{nameof(options.DefaultLanguage)}", "must be Arabic or English.");
        errors.Require(GuidFormats.Contains(options.RequestIdFormat), $"{Prefix}:{nameof(options.RequestIdFormat)}", "must be one of N, D, B, P, X.");
        errors.Require(
            string.IsNullOrEmpty(options.RequiredNumberPrefix) || OptionRules.IsDigitsOnly(options.RequiredNumberPrefix),
            $"{Prefix}:{nameof(options.RequiredNumberPrefix)}",
            "must be empty or digits only.");

        RequireNames(errors, options.ResponseCodeProperties, nameof(options.ResponseCodeProperties));
        RequireNames(errors, options.ResponseMessageProperties, nameof(options.ResponseMessageProperties));
        RequireNames(errors, options.ResponseRetryAfterProperties, nameof(options.ResponseRetryAfterProperties));

        foreach (var (code, message) in options.ErrorMessages)
        {
            errors.Require(!string.IsNullOrWhiteSpace(message), $"{Prefix}:{nameof(options.ErrorMessages)}:{code}", "must not be blank.");
        }

        return errors.ToOptionsResult();
    }

    private static void RequireNames(ValidationErrors errors, string? names, string field) =>
        errors.Require(
            NameList.Parse(names).Count > 0,
            $"{Prefix}:{field}",
            "must list at least one property name, separated by commas.");
}
