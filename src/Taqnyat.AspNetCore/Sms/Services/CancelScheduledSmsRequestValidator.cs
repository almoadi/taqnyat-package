using Taqnyat.AspNetCore.Common.Validation;
using Taqnyat.AspNetCore.Sms.Contracts;

namespace Taqnyat.AspNetCore.Sms.Services;

internal sealed class CancelScheduledSmsRequestValidator : IRequestValidator<CancelScheduledSmsRequest>
{
    public ValidationErrors Validate(CancelScheduledSmsRequest request) =>
        new ValidationErrors().Require(request.DeleteId > 0, "deleteId", "must be a positive number.");
}
