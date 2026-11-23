namespace Taqnyat.AspNetCore.TestKit.Support;

/// <summary>A <see cref="TimeProvider"/> frozen at a chosen instant (movable with <see cref="Advance"/>).</summary>
public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    private DateTimeOffset _now = now;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan by) => _now += by;
}
