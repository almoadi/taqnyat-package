using Taqnyat.AspNetCore.DependencyInjection;
using Taqnyat.AspNetCore.Sms.Contracts;

using Xunit.Abstractions;

namespace Taqnyat.AspNetCore.LiveTests;

/// <summary>
/// The documentation's own zero-cost way to exercise sending: schedule a message days ahead, then delete it so the
/// balance is refunded. Run with <c>TAQNYAT_LIVE=1 TAQNYAT_LIVE_SCHEDULE=1 TAQNYAT_SENDER=... TAQNYAT_TEST_RECIPIENT=...</c>.
/// </summary>
public class ScheduleLiveTests(ITestOutputHelper output)
{
    [LiveScheduleFact]
    public async Task Scheduling_then_cancelling_works_and_reveals_which_cancel_form_the_api_accepts()
    {
        // Documentation ambiguity: DELETE with a JSON body, or DELETE ...?deleteId=. Try the default first.
        var deleteId = 1_000_000_000L + Random.Shared.Next(1, 900_000_000);
        var forms = new[] { "JsonBody", "QueryString" };
        var worked = new List<string>();

        foreach (var form in forms)
        {
            await using var live = LiveHarness.Create(b => b.AddSms(), new() { ["Taqnyat:Sms:CancelScheduledMode"] = form });

            var scheduled = await live.Get<ISmsScheduler>().ScheduleAsync(new ScheduleSmsRequest
            {
                Recipients = [LiveSettings.Recipient!],
                Body = "Taqnyat.AspNetCore live test - scheduled, will be deleted",
                ScheduledAt = DateTimeOffset.UtcNow.AddDays(3),
                DeleteId = deleteId++,
            });
            output.WriteLine($"[{form}] schedule: {scheduled}");
            scheduled.IsSuccess.ShouldBeTrue(scheduled.Error?.Message);

            var cancelled = await live.Get<ISmsScheduler>().CancelAsync(new CancelScheduledSmsRequest(scheduled.Value.DeleteId));
            output.WriteLine($"[{form}] cancel: {cancelled} (recorded to {live.Sink.File})");
            if (cancelled.IsSuccess)
            {
                worked.Add(form);
            }
        }

        output.WriteLine($"cancel forms that worked: {string.Join(", ", worked)}");
        worked.ShouldNotBeEmpty("at least one documented cancel form must work; scheduled messages were left in the queue otherwise");
        worked.ShouldContain("JsonBody", "JsonBody is the library default; if only QueryString works set Taqnyat:Sms:CancelScheduledMode accordingly and change the default");
    }
}
