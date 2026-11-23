using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.Otp.Contracts;

/// <summary>Checks a code entered by the user.</summary>
public interface IOtpVerifier
{
    /// <summary>
    /// Checks a code. A wrong code is a <i>successful</i> call whose result has
    /// <see cref="OtpVerificationStatus.InvalidCode"/>; only operational problems are failures.
    /// </summary>
    Task<TaqnyatResult<VerifyOtpResult>> VerifyAsync(VerifyOtpRequest request, CancellationToken cancellationToken = default);
}
