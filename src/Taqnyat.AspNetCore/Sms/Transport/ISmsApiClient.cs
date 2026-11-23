using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Sms.Contracts;

namespace Taqnyat.AspNetCore.Sms.Transport;

/// <summary>
/// The Taqnyat SMS API as seen by the services: prepared (validated, normalised) requests in, results out.
/// Implementations own HTTP, JSON and error classification; they never apply business rules.
/// </summary>
internal interface ISmsApiClient
{
    Task<TaqnyatResult<SendSmsResult>> SendAsync(SendSmsRequest request, CancellationToken cancellationToken);

    Task<TaqnyatResult<SendSmsResult>> SendTemplateAsync(SendTemplateSmsRequest request, CancellationToken cancellationToken);

    Task<TaqnyatResult<ScheduleSmsResult>> ScheduleAsync(ScheduleSmsRequest request, long deleteId, CancellationToken cancellationToken);

    Task<TaqnyatResult<CancelScheduledSmsResult>> CancelScheduledAsync(CancelScheduledSmsRequest request, CancellationToken cancellationToken);

    Task<TaqnyatResult<IReadOnlyList<SenderInfo>>> GetSendersAsync(CancellationToken cancellationToken);

    Task<TaqnyatResult<AccountBalance>> GetBalanceAsync(CancellationToken cancellationToken);

    Task<TaqnyatResult<ServiceStatus>> GetStatusAsync(CancellationToken cancellationToken);
}
