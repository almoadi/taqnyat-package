using Microsoft.Extensions.DependencyInjection;

using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Sms.Contracts;
using Taqnyat.AspNetCore.TestKit.Server;

namespace Taqnyat.AspNetCore.IntegrationTests.Sms;

/// <summary>Every public SMS operation, invocable uniformly so the status matrix can run against all of them.</summary>
internal static class SmsOperations
{
    internal sealed record Operation(string Name, FakeRoute Route, Func<IServiceProvider, Task<TaqnyatError?>> Invoke);

    public static IReadOnlyList<Operation> All { get; } =
    [
        new("send", FakeRoute.SendMessages, async sp =>
            (await sp.GetRequiredService<ISmsSender>().SendAsync(new SendSmsRequest { Recipients = ["0500000000"], Body = "hi" })).Error),
        new("send-template", FakeRoute.SendMessages, async sp =>
            (await sp.GetRequiredService<ISmsSender>().SendTemplateAsync(new SendTemplateSmsRequest { Recipients = ["0500000000"], TemplateName = "Welcome" })).Error),
        new("schedule", FakeRoute.SendMessages, async sp =>
            (await sp.GetRequiredService<ISmsScheduler>().ScheduleAsync(new ScheduleSmsRequest { Recipients = ["0500000000"], Body = "hi", ScheduledAt = DateTimeOffset.UtcNow.AddDays(1) })).Error),
        new("cancel", FakeRoute.CancelScheduled, async sp =>
            (await sp.GetRequiredService<ISmsScheduler>().CancelAsync(new CancelScheduledSmsRequest(1))).Error),
        new("senders", FakeRoute.Senders, async sp =>
            (await sp.GetRequiredService<ISenderNameProvider>().GetSendersAsync()).Error),
        new("balance", FakeRoute.AccountBalance, async sp =>
            (await sp.GetRequiredService<IAccountBalanceProvider>().GetBalanceAsync()).Error),
        new("status", FakeRoute.SystemStatus, async sp =>
            (await sp.GetRequiredService<IServiceStatusProvider>().GetStatusAsync()).Error),
    ];

    public static Operation Named(string name) => All.Single(o => o.Name == name);
}
