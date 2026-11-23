using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Configuration;
using Taqnyat.AspNetCore.Common.Validation;

namespace Taqnyat.AspNetCore.Sms.Configuration;

/// <summary>Fails application start-up when the SMS settings (or the token it needs) are unusable.</summary>
internal sealed class SmsOptionsValidator(IOptionsMonitor<TaqnyatOptions> sharedOptions) : IValidateOptions<SmsOptions>
{
    private const string Prefix = $"{TaqnyatOptions.SectionName}:{SmsOptions.SectionName}";

    public ValidateOptionsResult Validate(string? name, SmsOptions options)
    {
        var errors = new ValidationErrors();

        errors.Require(
            !string.IsNullOrWhiteSpace(options.ApiToken) || !string.IsNullOrWhiteSpace(sharedOptions.CurrentValue.ApiToken),
            $"{Prefix}:{nameof(options.ApiToken)}",
            $"no API token: set '{TaqnyatOptions.SectionName}:ApiToken' or '{Prefix}:ApiToken'.");

        errors.Require(options.MaxRecipientsPerRequest >= 1, $"{Prefix}:{nameof(options.MaxRecipientsPerRequest)}", "must be at least 1.");
        errors.Require(options.MinScheduleLeadMinutes >= 0, $"{Prefix}:{nameof(options.MinScheduleLeadMinutes)}", "must not be negative.");
        errors.Require(options.GeneratedDeleteIdMaxValue >= 1, $"{Prefix}:{nameof(options.GeneratedDeleteIdMaxValue)}", "must be at least 1.");
        errors.Require(OptionRules.IsValidDateTimeFormat(options.ScheduleDateTimeFormat), $"{Prefix}:{nameof(options.ScheduleDateTimeFormat)}", "is not a valid date/time format.");
        errors.Require(OptionRules.IsValidDateTimeFormat(options.ExpiryDateFormat), $"{Prefix}:{nameof(options.ExpiryDateFormat)}", "is not a valid date/time format.");
        errors.Require(Enum.IsDefined(options.CancelScheduledMode), $"{Prefix}:{nameof(options.CancelScheduledMode)}", "is not a valid mode.");
        errors.Require(TryFindTimeZone(options.ScheduleTimeZone), $"{Prefix}:{nameof(options.ScheduleTimeZone)}", "is not a known time zone id.");

        var endpoints = options.Endpoints;
        RequirePath(errors, endpoints.Send, nameof(endpoints.Send));
        RequirePath(errors, endpoints.CancelScheduled, nameof(endpoints.CancelScheduled));
        RequirePath(errors, endpoints.CancelScheduledQuery, nameof(endpoints.CancelScheduledQuery));
        RequirePath(errors, endpoints.Senders, nameof(endpoints.Senders));
        RequirePath(errors, endpoints.Balance, nameof(endpoints.Balance));
        RequirePath(errors, endpoints.Status, nameof(endpoints.Status));

        foreach (var (code, message) in options.ErrorMessages)
        {
            errors.Require(!string.IsNullOrWhiteSpace(message), $"{Prefix}:{nameof(options.ErrorMessages)}:{code}", "must not be blank.");
        }

        return errors.ToOptionsResult();
    }

    private static void RequirePath(ValidationErrors errors, string? path, string name) =>
        errors.Require(OptionRules.IsRelativePath(path), $"{Prefix}:Endpoints:{name}", "must be a relative path such as 'v1/messages'.");

    private static bool TryFindTimeZone(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return false;
        }

        try
        {
            TimeZoneInfo.FindSystemTimeZoneById(id);
            return true;
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return false;
        }
    }
}
