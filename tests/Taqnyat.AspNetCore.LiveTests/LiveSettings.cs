namespace Taqnyat.AspNetCore.LiveTests;

/// <summary>
/// What the live tests are allowed to do, read from environment variables. Everything is opt-in:
/// <list type="bullet">
/// <item><c>TAQNYAT_LIVE=1</c> + <c>TAQNYAT_TOKEN</c> - free, read-only calls and calls the API rejects before sending.</item>
/// <item><c>TAQNYAT_LIVE_SCHEDULE=1</c> (+ sender + recipient) - schedules an SMS days ahead and cancels it again.</item>
/// <item><c>TAQNYAT_LIVE_SEND=1</c> (+ sender + recipient) - sends real messages that cost money.</item>
/// </list>
/// </summary>
internal static class LiveSettings
{
    public static string? Token => Env("TAQNYAT_TOKEN");

    public static string? Sender => Env("TAQNYAT_SENDER");

    public static string? Recipient => Env("TAQNYAT_TEST_RECIPIENT");

    public static string? BaseUrl => Env("TAQNYAT_BASE_URL");

    public static string RecordDirectory => Env("TAQNYAT_RECORD_DIR") ?? Path.Combine(AppContext.BaseDirectory, "live-recordings");

    public static bool ReadOnlyEnabled => Flag("TAQNYAT_LIVE") && Token is not null;

    public static bool ScheduleEnabled => ReadOnlyEnabled && Flag("TAQNYAT_LIVE_SCHEDULE") && Sender is not null && Recipient is not null;

    public static bool SendEnabled => ReadOnlyEnabled && Flag("TAQNYAT_LIVE_SEND") && Sender is not null && Recipient is not null;

    private static string? Env(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value : null;

    private static bool Flag(string name) => Env(name) is "1" or "true" or "TRUE" or "True";
}
