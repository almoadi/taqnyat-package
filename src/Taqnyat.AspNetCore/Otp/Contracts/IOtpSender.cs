using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.Otp.Contracts;

/// <summary>Generates a verification code and sends it by SMS.</summary>
public interface IOtpSender
{
    /// <summary>Sends a code. Never retried automatically; see <see cref="TaqnyatError.IsTransient"/> to decide yourself.</summary>
    Task<TaqnyatResult<SendOtpResult>> SendAsync(SendOtpRequest request, CancellationToken cancellationToken = default);
}
