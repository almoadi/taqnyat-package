using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Common.Validation;
using Taqnyat.AspNetCore.Otp.Contracts;
using Taqnyat.AspNetCore.Otp.Transport;

namespace Taqnyat.AspNetCore.Otp.Services;

/// <summary>Validate → normalise number → apply defaults → call → interpret (a wrong code is an outcome, not an error).</summary>
internal sealed class OtpVerifier(
    IRequestValidator<VerifyOtpRequest> validator,
    OtpPhonePreparer phones,
    OtpRules rules,
    IOtpApiClient api,
    OtpResultInterpreter interpreter) : IOtpVerifier
{
    public async Task<TaqnyatResult<VerifyOtpResult>> VerifyAsync(VerifyOtpRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var problems = validator.Validate(request);
        if (problems.Any)
        {
            return TaqnyatResult<VerifyOtpResult>.Failure(problems.ToError());
        }

        var phone = phones.Prepare(request.PhoneNumber);
        if (!phone.IsSuccess)
        {
            return TaqnyatResult<VerifyOtpResult>.Failure(phone.Error);
        }

        var command = new OtpCheckCommand(
            phone.Value,
            rules.ResolveSender(request.Sender)!,
            rules.ResolveLanguage(request.Language),
            request.RequestId.Trim(),
            request.Code.Trim());

        var response = await api.CheckCodeAsync(command, cancellationToken).ConfigureAwait(false);
        return response.Bind(interpreter.ForVerify);
    }
}
