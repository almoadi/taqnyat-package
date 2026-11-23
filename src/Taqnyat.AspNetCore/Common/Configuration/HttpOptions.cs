namespace Taqnyat.AspNetCore.Common.Configuration;

/// <summary>HTTP transport settings shared by every Taqnyat API.</summary>
public sealed class HttpOptions
{
    /// <summary>Total time budget of one call (including retries), in seconds.</summary>
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>Retry policy for idempotent calls.</summary>
    public RetryOptions Retry { get; set; } = new();
}
