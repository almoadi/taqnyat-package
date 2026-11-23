namespace Taqnyat.AspNetCore.Common.Auth;

/// <summary>The Taqnyat APIs that need credentials.</summary>
public enum TaqnyatApi
{
    /// <summary>The SMS API (<c>/v1/messages</c>, balance, senders ...). The token travels in the Authorization header.</summary>
    Sms,

    /// <summary>The OTP / Verify API (<c>/verify.php</c>). The token travels in the request body as <c>apiKey</c>.</summary>
    Otp,
}
