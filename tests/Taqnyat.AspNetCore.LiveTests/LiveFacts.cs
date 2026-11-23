namespace Taqnyat.AspNetCore.LiveTests;

/// <summary>A test against the real Taqnyat API; skipped unless <c>TAQNYAT_LIVE=1</c> and <c>TAQNYAT_TOKEN</c> are set.</summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class LiveFactAttribute : FactAttribute
{
    public LiveFactAttribute()
    {
        if (!LiveSettings.ReadOnlyEnabled)
        {
            Skip = "Live test: set TAQNYAT_LIVE=1 and TAQNYAT_TOKEN to run against the real API (see tests/Taqnyat.AspNetCore.LiveTests/README.md).";
        }
    }
}

/// <summary>Schedules a real SMS days ahead and cancels it; needs <c>TAQNYAT_LIVE_SCHEDULE=1</c>, sender and recipient too.</summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class LiveScheduleFactAttribute : FactAttribute
{
    public LiveScheduleFactAttribute()
    {
        if (!LiveSettings.ScheduleEnabled)
        {
            Skip = "Live schedule test: also set TAQNYAT_LIVE_SCHEDULE=1, TAQNYAT_SENDER and TAQNYAT_TEST_RECIPIENT.";
        }
    }
}

/// <summary>Sends real messages that cost money; needs <c>TAQNYAT_LIVE_SEND=1</c>, sender and recipient too.</summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class LiveSendFactAttribute : FactAttribute
{
    public LiveSendFactAttribute()
    {
        if (!LiveSettings.SendEnabled)
        {
            Skip = "Live send test (costs money): also set TAQNYAT_LIVE_SEND=1, TAQNYAT_SENDER and TAQNYAT_TEST_RECIPIENT.";
        }
    }
}
