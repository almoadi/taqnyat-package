using Taqnyat.AspNetCore.Common.Auth;

namespace Taqnyat.AspNetCore.TestKit.Support;

/// <summary>Returns the given tokens in order (repeating the last one) and records which API asked.</summary>
public sealed class StubTokenProvider(params string[] tokens) : IApiTokenProvider
{
    private int _next;

    public List<TaqnyatApi> Requested { get; } = [];

    public ValueTask<string> GetTokenAsync(TaqnyatApi api, CancellationToken cancellationToken = default)
    {
        Requested.Add(api);
        var index = Math.Min(_next++, tokens.Length - 1);
        return ValueTask.FromResult(tokens[index]);
    }
}
