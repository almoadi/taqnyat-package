using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Diagnostics;
using Taqnyat.AspNetCore.Sms.Contracts;

namespace Taqnyat.AspNetCore.Sms.Transport;

/// <summary>Decorator that adds traces and metrics to every SMS API call without touching the client itself.</summary>
internal sealed class InstrumentedSmsApiClient(ISmsApiClient inner) : ISmsApiClient
{
    private const string Api = "sms";

    public Task<TaqnyatResult<SendSmsResult>> SendAsync(SendSmsRequest request, CancellationToken cancellationToken) =>
        TaqnyatTelemetry.MeasureAsync(Api, "send", () => inner.SendAsync(request, cancellationToken));

    public Task<TaqnyatResult<SendSmsResult>> SendTemplateAsync(SendTemplateSmsRequest request, CancellationToken cancellationToken) =>
        TaqnyatTelemetry.MeasureAsync(Api, "send-template", () => inner.SendTemplateAsync(request, cancellationToken));

    public Task<TaqnyatResult<ScheduleSmsResult>> ScheduleAsync(ScheduleSmsRequest request, long deleteId, CancellationToken cancellationToken) =>
        TaqnyatTelemetry.MeasureAsync(Api, "schedule", () => inner.ScheduleAsync(request, deleteId, cancellationToken));

    public Task<TaqnyatResult<CancelScheduledSmsResult>> CancelScheduledAsync(CancelScheduledSmsRequest request, CancellationToken cancellationToken) =>
        TaqnyatTelemetry.MeasureAsync(Api, "cancel-scheduled", () => inner.CancelScheduledAsync(request, cancellationToken));

    public Task<TaqnyatResult<IReadOnlyList<SenderInfo>>> GetSendersAsync(CancellationToken cancellationToken) =>
        TaqnyatTelemetry.MeasureAsync(Api, "senders", () => inner.GetSendersAsync(cancellationToken));

    public Task<TaqnyatResult<AccountBalance>> GetBalanceAsync(CancellationToken cancellationToken) =>
        TaqnyatTelemetry.MeasureAsync(Api, "balance", () => inner.GetBalanceAsync(cancellationToken));

    public Task<TaqnyatResult<ServiceStatus>> GetStatusAsync(CancellationToken cancellationToken) =>
        TaqnyatTelemetry.MeasureAsync(Api, "status", () => inner.GetStatusAsync(cancellationToken));
}
