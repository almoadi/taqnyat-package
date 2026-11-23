using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Common.Validation;
using Taqnyat.AspNetCore.Sms.Contracts;
using Taqnyat.AspNetCore.Sms.Transport;

namespace Taqnyat.AspNetCore.Sms.Services;

/// <summary>Scheduling and cancelling: same preparation as sending, plus the cancel id.</summary>
internal sealed class SmsScheduler(
    IRequestValidator<ScheduleSmsRequest> scheduleValidator,
    IRequestValidator<CancelScheduledSmsRequest> cancelValidator,
    SmsRequestNormalizer normalizer,
    SmsRules rules,
    IDeleteIdGenerator deleteIds,
    ISmsApiClient api) : ISmsScheduler
{
    public async Task<TaqnyatResult<ScheduleSmsResult>> ScheduleAsync(ScheduleSmsRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var problems = scheduleValidator.Validate(request);
        if (problems.Any)
        {
            return TaqnyatResult<ScheduleSmsResult>.Failure(problems.ToError());
        }

        var recipients = normalizer.NormalizeRecipients(request.Recipients);
        if (!recipients.IsSuccess)
        {
            return TaqnyatResult<ScheduleSmsResult>.Failure(recipients.Error);
        }

        var prepared = request with { Recipients = recipients.Value, Sender = rules.ResolveSender(request.Sender) };
        var deleteId = request.DeleteId ?? deleteIds.NextId();
        return await api.ScheduleAsync(prepared, deleteId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<TaqnyatResult<CancelScheduledSmsResult>> CancelAsync(CancelScheduledSmsRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var problems = cancelValidator.Validate(request);
        return problems.Any
            ? TaqnyatResult<CancelScheduledSmsResult>.Failure(problems.ToError())
            : await api.CancelScheduledAsync(request, cancellationToken).ConfigureAwait(false);
    }
}
