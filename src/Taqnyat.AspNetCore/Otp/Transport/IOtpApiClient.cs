using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.Otp.Transport;

/// <summary>
/// The Taqnyat Verify API as seen by the services. A successful result means "Taqnyat answered with a result code" -
/// even when that code is an error code; interpreting it is the services' job. Failures are transport problems
/// (network, timeout, HTTP errors, unreadable answers).
/// </summary>
internal interface IOtpApiClient
{
    Task<TaqnyatResult<OtpApiResponse>> SendCodeAsync(OtpSendCommand command, CancellationToken cancellationToken);

    Task<TaqnyatResult<OtpApiResponse>> CheckCodeAsync(OtpCheckCommand command, CancellationToken cancellationToken);
}
