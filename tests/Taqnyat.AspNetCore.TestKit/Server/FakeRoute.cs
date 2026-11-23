namespace Taqnyat.AspNetCore.TestKit.Server;

/// <summary>The operations the fake server can answer; used to target scripted responses.</summary>
public enum FakeRoute
{
    SystemStatus,
    AccountBalance,
    SendMessages,
    CancelScheduled,
    Senders,
    Otp,
}
