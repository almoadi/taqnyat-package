using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Common.Validation;
using Taqnyat.AspNetCore.Sms.Contracts;
using Taqnyat.AspNetCore.Sms.Transport;

namespace Taqnyat.AspNetCore.Sms.Services;

/// <summary>Immediate sending: validate → normalise recipients → apply default sender → call the API.</summary>
internal sealed class SmsSender(
    IRequestValidator<SendSmsRequest> sendValidator,
    IRequestValidator<SendTemplateSmsRequest> templateValidator,
    SmsRequestNormalizer normalizer,
    SmsRules rules,
    ISmsApiClient api) : ISmsSender
{
    public async Task<TaqnyatResult<SendSmsResult>> SendAsync(SendSmsRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var problems = sendValidator.Validate(request);
        if (problems.Any)
        {
            return TaqnyatResult<SendSmsResult>.Failure(problems.ToError());
        }

        var recipients = normalizer.NormalizeRecipients(request.Recipients);
        if (!recipients.IsSuccess)
        {
            return TaqnyatResult<SendSmsResult>.Failure(recipients.Error);
        }

        var prepared = request with { Recipients = recipients.Value, Sender = rules.ResolveSender(request.Sender) };
        return await api.SendAsync(prepared, cancellationToken).ConfigureAwait(false);
    }

    public async Task<TaqnyatResult<SendSmsResult>> SendTemplateAsync(SendTemplateSmsRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var problems = templateValidator.Validate(request);
        if (problems.Any)
        {
            return TaqnyatResult<SendSmsResult>.Failure(problems.ToError());
        }

        var recipients = normalizer.NormalizeRecipients(request.Recipients);
        if (!recipients.IsSuccess)
        {
            return TaqnyatResult<SendSmsResult>.Failure(recipients.Error);
        }

        var prepared = request with { Recipients = recipients.Value, Sender = rules.ResolveSender(request.Sender) };
        return await api.SendTemplateAsync(prepared, cancellationToken).ConfigureAwait(false);
    }
}
