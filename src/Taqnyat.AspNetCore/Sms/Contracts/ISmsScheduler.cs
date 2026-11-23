using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.Sms.Contracts;

/// <summary>Schedules SMS messages for later delivery and cancels them.</summary>
public interface ISmsScheduler
{
    /// <summary>Schedules an SMS.</summary>
    Task<TaqnyatResult<ScheduleSmsResult>> ScheduleAsync(ScheduleSmsRequest request, CancellationToken cancellationToken = default);

    /// <summary>Cancels a scheduled SMS.</summary>
    Task<TaqnyatResult<CancelScheduledSmsResult>> CancelAsync(CancelScheduledSmsRequest request, CancellationToken cancellationToken = default);
}
