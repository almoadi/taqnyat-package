namespace Taqnyat.AspNetCore.Otp.Services;

/// <summary>
/// Produces the <c>requestId</c> that ties a code to its verification. Replace it to derive ids from your own
/// keys (for example a login-attempt id).
/// </summary>
public interface IOtpRequestIdGenerator
{
    /// <summary>Returns a unique id.</summary>
    string NextId();
}
