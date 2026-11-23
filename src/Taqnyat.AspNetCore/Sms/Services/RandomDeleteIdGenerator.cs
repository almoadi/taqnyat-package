using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Sms.Configuration;

namespace Taqnyat.AspNetCore.Sms.Services;

/// <summary>Default <see cref="IDeleteIdGenerator"/>: a random id in <c>[1, GeneratedDeleteIdMaxValue]</c>.</summary>
internal sealed class RandomDeleteIdGenerator(IOptionsMonitor<SmsOptions> options) : IDeleteIdGenerator
{
    public long NextId() => Random.Shared.NextInt64(1, options.CurrentValue.GeneratedDeleteIdMaxValue + 1);
}
