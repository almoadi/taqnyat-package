using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Common.Validation;
using Taqnyat.AspNetCore.Otp.Contracts;
using Taqnyat.AspNetCore.Otp.Transport;

namespace Taqnyat.AspNetCore.Otp.Services;

/// <summary>Validate → normalise number → apply defaults → request id → call → interpret.</summary>
internal sealed class OtpSender(
    IRequestValidator<SendOtpRequest> validator,
    OtpPhonePreparer phones,
    OtpRules rules,
    IOtpRequestIdGenerator requestIds,
    IOtpApiClient api,
    OtpResultInterpreter interpreter) : IOtpSender
{
    public async Task<TaqnyatResult<SendOtpResult>> SendAsync(SendOtpRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var problems = validator.Validate(request);
        if (problems.Any)
        {
            return TaqnyatResult<SendOtpResult>.Failure(problems.ToError());
        }

        var phone = phones.Prepare(request.PhoneNumber);
        if (!phone.IsSuccess)
        {
            return TaqnyatResult<SendOtpResult>.Failure(phone.Error);
        }

        var requestId = request.RequestId?.Trim() ?? requestIds.NextId();
        var command = new OtpSendCommand(phone.Value, rules.ResolveSender(request.Sender)!, rules.ResolveLanguage(request.Language), requestId, request.Note);

        var response = await api.SendCodeAsync(command, cancellationToken).ConfigureAwait(false);
        return response
            .Bind(interpreter.ForSend)
            .Map(message => new SendOtpResult(requestId, message));
    }
}
