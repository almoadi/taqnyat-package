using Microsoft.Extensions.Configuration;

namespace Taqnyat.AspNetCore.TestKit.Support;

/// <summary>An in-memory configuration whose values can be changed at run time, raising a reload like a JSON file would.</summary>
public sealed class ReloadableConfiguration : ConfigurationProvider, IConfigurationSource
{
    public ReloadableConfiguration(IDictionary<string, string?> initial)
    {
        foreach (var (key, value) in initial)
        {
            Data[key] = value;
        }
    }

    public IConfigurationProvider Build(IConfigurationBuilder builder) => this;

    public void Update(string key, string? value)
    {
        Data[key] = value;
        OnReload();
    }
}
