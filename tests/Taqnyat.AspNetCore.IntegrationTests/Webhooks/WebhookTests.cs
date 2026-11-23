using System.Net;
using System.Net.Http.Json;

using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.TestKit.Support;
using Taqnyat.AspNetCore.Webhooks;

namespace Taqnyat.AspNetCore.IntegrationTests.Webhooks;

public class WebhookTests
{
    private static Dictionary<string, string?> Enabled(params (string Key, string Value)[] extra)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Taqnyat:Webhook:Enabled"] = "true",
            ["Taqnyat:Webhook:Passphrase"] = "open-sesame",
        };
        foreach (var (key, value) in extra)
        {
            settings[key] = value;
        }

        return settings;
    }

    [Fact]
    public async Task The_endpoint_is_off_by_default_even_when_mapped()
    {
        await using var host = await WebhookHost.StartAsync([]);

        var response = await host.Client.PostAsJsonAsync("/taqnyat/callback", new { status = "delivered" });

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        host.Log.Updates.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_json_callback_is_handled_and_acknowledged_with_the_pass_phrase()
    {
        await using var host = await WebhookHost.StartAsync(Enabled());

        var response = await host.Client.PostAsJsonAsync("/taqnyat/callback", new { messageId = 5452899970, status = "delivered", number = "966500000000" });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldBe("open-sesame");
        response.Content.Headers.ContentType!.MediaType.ShouldBe("text/plain");
        var update = host.Log.Updates.Single();
        update.MessageId.ShouldBe("5452899970");
        update.Status.ShouldBe("delivered");
        update.Recipient.ShouldBe("966500000000");
    }

    [Fact]
    public async Task A_form_callback_is_handled()
    {
        await using var host = await WebhookHost.StartAsync(Enabled());

        var response = await host.Client.PostAsync(
            "/taqnyat/callback",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["messageId"] = "9", ["status"] = "failed" }));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        host.Log.Updates.Single().Status.ShouldBe("failed");
    }

    [Fact]
    public async Task A_batch_of_statuses_reaches_the_handler_one_by_one()
    {
        await using var host = await WebhookHost.StartAsync(Enabled());

        var response = await host.Client.PostAsJsonAsync("/taqnyat/callback", new[] { new { messageId = 1, status = "delivered" }, new { messageId = 2, status = "failed" } });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        host.Log.Updates.Select(u => u.MessageId).ShouldBe(["1", "2"]);
    }

    [Fact]
    public async Task A_failing_handler_withholds_the_acknowledgement_so_taqnyat_retries()
    {
        await using var host = await WebhookHost.StartAsync(Enabled());
        host.Log.Fail = true;

        var response = await host.Client.PostAsJsonAsync("/taqnyat/callback", new { status = "delivered" });

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        (await response.Content.ReadAsStringAsync()).ShouldNotContain("open-sesame");
    }

    [Fact]
    public async Task Handlers_are_resolved_per_request_so_they_can_use_scoped_services()
    {
        await using var host = await WebhookHost.StartAsync(Enabled());

        (await host.Client.PostAsJsonAsync("/taqnyat/callback", new { status = "a" })).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await host.Client.PostAsJsonAsync("/taqnyat/callback", new { status = "b" })).StatusCode.ShouldBe(HttpStatusCode.OK);

        host.Log.Updates.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Callers_outside_the_allow_list_get_403_and_never_see_the_pass_phrase()
    {
        await using var host = await WebhookHost.StartAsync(Enabled(("Taqnyat:Webhook:AllowedIpRanges", "203.0.113.0/24")));

        using var stranger = new HttpRequestMessage(HttpMethod.Post, "/taqnyat/callback") { Content = JsonContent.Create(new { status = "x" }) };
        stranger.Headers.Add("X-Test-Caller", "198.51.100.9");
        var denied = await host.Client.SendAsync(stranger);

        using var friend = new HttpRequestMessage(HttpMethod.Post, "/taqnyat/callback") { Content = JsonContent.Create(new { status = "ok" }) };
        friend.Headers.Add("X-Test-Caller", "203.0.113.77");
        var allowed = await host.Client.SendAsync(friend);

        denied.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await denied.Content.ReadAsStringAsync()).ShouldNotContain("open-sesame");
        allowed.StatusCode.ShouldBe(HttpStatusCode.OK);
        host.Log.Updates.Single().Status.ShouldBe("ok");
    }

    [Fact]
    public async Task Oversized_bodies_are_refused()
    {
        await using var host = await WebhookHost.StartAsync(Enabled(("Taqnyat:Webhook:MaxBodyBytes", "20")));

        var response = await host.Client.PostAsync("/taqnyat/callback", new StringContent("""{"status":"this body is far too long"}""", System.Text.Encoding.UTF8, "application/json"));

        response.StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
        host.Log.Updates.ShouldBeEmpty();
    }

    [Fact]
    public async Task Only_post_is_accepted()
    {
        await using var host = await WebhookHost.StartAsync(Enabled());

        (await host.Client.GetAsync("/taqnyat/callback")).StatusCode.ShouldBe(HttpStatusCode.MethodNotAllowed);
    }

    [Fact]
    public async Task The_path_comes_from_settings()
    {
        await using var host = await WebhookHost.StartAsync(Enabled(("Taqnyat:Webhook:Path", "/hooks/t-7f3a")));

        (await host.Client.PostAsJsonAsync("/hooks/t-7f3a", new { status = "x" })).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await host.Client.PostAsJsonAsync("/taqnyat/callback", new { status = "x" })).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task The_endpoint_can_be_switched_on_and_the_pass_phrase_rotated_without_a_restart()
    {
        await using var host = await WebhookHost.StartAsync(new() { ["Taqnyat:Webhook:Passphrase"] = "first" });
        (await host.Client.PostAsJsonAsync("/taqnyat/callback", new { status = "x" })).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        host.Configuration.Update("Taqnyat:Webhook:Enabled", "true");
        var on = await host.Client.PostAsJsonAsync("/taqnyat/callback", new { status = "x" });
        host.Configuration.Update("Taqnyat:Webhook:Passphrase", "second");
        var rotated = await host.Client.PostAsJsonAsync("/taqnyat/callback", new { status = "x" });

        (await on.Content.ReadAsStringAsync()).ShouldBe("first");
        (await rotated.Content.ReadAsStringAsync()).ShouldBe("second");
    }

    [Fact]
    public async Task Enabling_without_a_pass_phrase_stops_the_application_at_start_up()
    {
        var ex = await Should.ThrowAsync<OptionsValidationException>(
            () => WebhookHost.StartAsync(new() { ["Taqnyat:Webhook:Enabled"] = "true" }));

        ex.Message.ShouldContain("Taqnyat:Webhook:Passphrase");
    }

    [Fact]
    public async Task Logs_never_contain_the_pass_phrase_or_the_payload()
    {
        var logs = new CollectingLoggerProvider();
        await using var host = await WebhookHost.StartAsync(Enabled(("Taqnyat:Webhook:AllowedIpRanges", "203.0.113.0/24")), logs);

        using var stranger = new HttpRequestMessage(HttpMethod.Post, "/taqnyat/callback") { Content = JsonContent.Create(new { number = "966500000000" }) };
        stranger.Headers.Add("X-Test-Caller", "198.51.100.9");
        await host.Client.SendAsync(stranger);
        using var friend = new HttpRequestMessage(HttpMethod.Post, "/taqnyat/callback") { Content = JsonContent.Create(new { messageId = 5, status = "delivered", number = "966500000000" }) };
        friend.Headers.Add("X-Test-Caller", "203.0.113.5");
        await host.Client.SendAsync(friend);

        logs.Messages.ShouldNotBeEmpty();
        logs.Messages.ShouldAllBe(m => !m.Contains("open-sesame") && !m.Contains("966500000000"));
    }
}
