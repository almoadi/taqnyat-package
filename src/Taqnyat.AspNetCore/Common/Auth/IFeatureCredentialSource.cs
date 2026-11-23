namespace Taqnyat.AspNetCore.Common.Auth;

/// <summary>
/// Lets a feature (SMS, OTP) contribute its own token override without the shared layer knowing the feature.
/// </summary>
internal interface IFeatureCredentialSource
{
    TaqnyatApi Api { get; }

    /// <summary>The feature-specific token, or <see langword="null"/> to fall back to the shared one.</summary>
    string? TokenOverride { get; }
}
