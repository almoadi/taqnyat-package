using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Taqnyat.AspNetCore.DependencyInjection;

internal sealed class TaqnyatBuilder(IServiceCollection services, IConfiguration? configuration) : ITaqnyatBuilder
{
    public IServiceCollection Services { get; } = services;

    public IConfiguration? Configuration { get; } = configuration;
}
