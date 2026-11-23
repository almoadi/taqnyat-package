using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Taqnyat.AspNetCore.DependencyInjection;

/// <summary>
/// Returned by <c>AddTaqnyat</c>; features (<c>AddSms</c>, <c>AddOtp</c>, ...) hang off it so an application
/// only registers what it uses.
/// </summary>
public interface ITaqnyatBuilder
{
    /// <summary>The service collection being configured.</summary>
    IServiceCollection Services { get; }

    /// <summary>The <c>Taqnyat</c> configuration section, or <see langword="null"/> when configured in code only.</summary>
    IConfiguration? Configuration { get; }
}
