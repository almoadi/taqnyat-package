using Taqnyat.AspNetCore.Common.Validation;
using Taqnyat.AspNetCore.Sms.Contracts;

namespace Taqnyat.AspNetCore.Sms.Services;

internal sealed class SendTemplateSmsRequestValidator(SmsRules rules) : IRequestValidator<SendTemplateSmsRequest>
{
    public ValidationErrors Validate(SendTemplateSmsRequest request)
    {
        var errors = new ValidationErrors();
        rules.CheckRecipients(errors, request.Recipients);
        errors.Require(!string.IsNullOrWhiteSpace(request.TemplateName), "templateName", "the template name is required.");
        rules.CheckSender(errors, request.Sender);

        if (request.Variables is { } variables)
        {
            foreach (var (name, value) in variables)
            {
                errors.Require(!string.IsNullOrWhiteSpace(name), "variables", "variable names must not be blank.");
                errors.Require(value is not null, $"variables.{name}", "the value must not be null.");
            }
        }

        return errors;
    }
}
