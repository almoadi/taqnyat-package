using Taqnyat.AspNetCore.Common.Validation;
using Taqnyat.AspNetCore.Sms.Contracts;

namespace Taqnyat.AspNetCore.Sms.Services;

internal sealed class SendSmsRequestValidator(SmsRules rules) : IRequestValidator<SendSmsRequest>
{
    public ValidationErrors Validate(SendSmsRequest request)
    {
        var errors = new ValidationErrors();
        rules.CheckRecipients(errors, request.Recipients);
        errors.Require(!string.IsNullOrWhiteSpace(request.Body), "body", "the message text is required.");
        rules.CheckSender(errors, request.Sender);
        return errors;
    }
}
