using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Configuration;
using Taqnyat.AspNetCore.Common.Validation;

namespace Taqnyat.AspNetCore.Webhooks;

/// <summary>Fails application start-up when the webhook is enabled but unsafe or unusable.</summary>
internal sealed class WebhookOptionsValidator : IValidateOptions<WebhookOptions>
{
    private const string Prefix = $"{TaqnyatOptions.SectionName}:{WebhookOptions.SectionName}";

    public ValidateOptionsResult Validate(string? name, WebhookOptions options)
    {
        var errors = new ValidationErrors();

        errors.Require(
            !string.IsNullOrWhiteSpace(options.Path) && options.Path.StartsWith('/'),
            $"{Prefix}:{nameof(options.Path)}",
            "must start with '/'.");
        errors.Require(options.MaxBodyBytes >= 1, $"{Prefix}:{nameof(options.MaxBodyBytes)}", "must be at least 1.");
        errors.Require(
            !options.Enabled || !string.IsNullOrWhiteSpace(options.Passphrase),
            $"{Prefix}:{nameof(options.Passphrase)}",
            "is required when the webhook is enabled (it is the acknowledgement Taqnyat waits for).");

        foreach (var entry in CallerFilter.Split(options.AllowedIpRanges))
        {
            errors.Require(
                CallerFilter.TryParse(entry, out _),
                $"{Prefix}:{nameof(options.AllowedIpRanges)}",
                $"'{entry}' is not a valid IP address or CIDR range.");
        }

        RequireNames(errors, options.MessageIdProperties, nameof(options.MessageIdProperties));
        RequireNames(errors, options.StatusProperties, nameof(options.StatusProperties));
        RequireNames(errors, options.RecipientProperties, nameof(options.RecipientProperties));
        return errors.ToOptionsResult();
    }

    private static void RequireNames(ValidationErrors errors, string? names, string field) =>
        errors.Require(
            PropertyNames.Parse(names).Count > 0,
            $"{Prefix}:{field}",
            "must list at least one name, separated by commas.");
}
