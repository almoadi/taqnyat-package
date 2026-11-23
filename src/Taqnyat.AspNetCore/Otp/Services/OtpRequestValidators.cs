using Taqnyat.AspNetCore.Common.Validation;
using Taqnyat.AspNetCore.Otp.Contracts;

namespace Taqnyat.AspNetCore.Otp.Services;

internal sealed class SendOtpRequestValidator(OtpRules rules) : IRequestValidator<SendOtpRequest>
{
    public ValidationErrors Validate(SendOtpRequest request)
    {
        var errors = new ValidationErrors();
        OtpRules.CheckPhone(errors, request.PhoneNumber);
        rules.CheckSender(errors, request.Sender);
        OtpRules.CheckLanguage(errors, request.Language);
        errors.Require(
            request.RequestId is null || (!string.IsNullOrWhiteSpace(request.RequestId) && !request.RequestId.Trim().Any(char.IsWhiteSpace)),
            "requestId",
            "must not be blank or contain whitespace when provided.");
        return errors;
    }
}

internal sealed class VerifyOtpRequestValidator(OtpRules rules) : IRequestValidator<VerifyOtpRequest>
{
    public ValidationErrors Validate(VerifyOtpRequest request)
    {
        var errors = new ValidationErrors();
        OtpRules.CheckPhone(errors, request.PhoneNumber);
        rules.CheckSender(errors, request.Sender);
        OtpRules.CheckLanguage(errors, request.Language);
        errors.Require(!string.IsNullOrWhiteSpace(request.RequestId), "requestId", "the request id returned when the code was sent is required.");
        errors.Require(
            !string.IsNullOrWhiteSpace(request.Code) && !request.Code.Trim().Any(char.IsWhiteSpace),
            "code",
            "the code is required and must not contain spaces.");
        return errors;
    }
}
