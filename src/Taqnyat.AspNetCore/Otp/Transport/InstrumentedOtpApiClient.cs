using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Diagnostics;

namespace Taqnyat.AspNetCore.Otp.Transport;

/// <summary>Decorator that adds traces and metrics to every OTP API call without touching the client itself.</summary>
internal sealed class InstrumentedOtpApiClient(IOtpApiClient inner) : IOtpApiClient
{
    private const string Api = "otp";

    public Task<TaqnyatResult<OtpApiResponse>> SendCodeAsync(OtpSendCommand command, CancellationToken cancellationToken) =>
        TaqnyatTelemetry.MeasureAsync(Api, "send", () => inner.SendCodeAsync(command, cancellationToken));

    public Task<TaqnyatResult<OtpApiResponse>> CheckCodeAsync(OtpCheckCommand command, CancellationToken cancellationToken) =>
        TaqnyatTelemetry.MeasureAsync(Api, "check", () => inner.CheckCodeAsync(command, cancellationToken));
}
