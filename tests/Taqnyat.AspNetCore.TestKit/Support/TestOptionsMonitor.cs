using Microsoft.Extensions.Options;

namespace Taqnyat.AspNetCore.TestKit.Support;

/// <summary>A minimal <see cref="IOptionsMonitor{TOptions}"/> over a mutable value, for unit tests.</summary>
public sealed class TestOptionsMonitor<T>(T value) : IOptionsMonitor<T>
    where T : class
{
    public T CurrentValue { get; set; } = value;

    public T Get(string? name) => CurrentValue;

    public IDisposable? OnChange(Action<T, string?> listener) => null;
}
