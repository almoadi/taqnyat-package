using System.Globalization;

using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Common.Validation;
using Taqnyat.AspNetCore.Sms.Configuration;
using Taqnyat.AspNetCore.Sms.Contracts;

namespace Taqnyat.AspNetCore.Sms.Services;

internal sealed class ScheduleSmsRequestValidator(
    SmsRules rules,
    IOptionsMonitor<SmsOptions> options,
    TimeProvider clock) : IRequestValidator<ScheduleSmsRequest>
{
    public ValidationErrors Validate(ScheduleSmsRequest request)
    {
        var errors = new ValidationErrors();
        rules.CheckRecipients(errors, request.Recipients);
        errors.Require(!string.IsNullOrWhiteSpace(request.Body), "body", "the message text is required.");
        rules.CheckSender(errors, request.Sender);

        var lead = options.CurrentValue.MinScheduleLeadMinutes;
        errors.Require(
            request.ScheduledAt >= clock.GetUtcNow().AddMinutes(lead),
            "scheduledAt",
            string.Create(CultureInfo.InvariantCulture, $"must be at least {lead} minute(s) in the future."));

        errors.Require(request.DeleteId is null or > 0, "deleteId", "must be a positive number when provided.");
        return errors;
    }
}
