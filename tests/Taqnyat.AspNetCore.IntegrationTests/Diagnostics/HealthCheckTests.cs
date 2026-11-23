using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

using Taqnyat.AspNetCore.DependencyInjection;
using Taqnyat.AspNetCore.TestKit.Scenarios;
using Taqnyat.AspNetCore.TestKit.Server;

namespace Taqnyat.AspNetCore.IntegrationTests.Diagnostics;

public class HealthCheckTests
{
    private static async Task<(FakeTaqnyatServer Fake, ServiceProvider Services)> Start(Action<IHealthChecksBuilder> registerCheck)
    {
        var fake = await FakeTaqnyatServer.StartAsync();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTaqnyat(o => { o.ApiToken = "test-token"; o.Http.Retry.BaseDelayMs = 1; }).AddSms();
        registerCheck(services.AddHealthChecks());
        services.ConfigureHttpClientDefaults(client => client.ConfigurePrimaryHttpMessageHandler(fake.CreateHandler));
        return (fake, services.BuildServiceProvider());
    }

    [Fact]
    public async Task Healthy_when_taqnyat_reports_all_services_operational()
    {
        var (fake, services) = await Start(b => b.AddTaqnyatCheck());
        await using var _ = services;
        await using var __ = fake;

        var report = await services.GetRequiredService<HealthCheckService>().CheckHealthAsync();

        report.Status.ShouldBe(HealthStatus.Healthy);
        report.Entries["taqnyat"].Description.ShouldBe("All Services are Operational");
    }

    [Fact]
    public async Task Degraded_during_announced_maintenance()
    {
        var (fake, services) = await Start(b => b.AddTaqnyatCheck());
        await using var _ = services;
        await using var __ = fake;
        fake.State.Always(FakeRoute.SystemStatus, SmsScenarios.Maintenance());

        var entry = (await services.GetRequiredService<HealthCheckService>().CheckHealthAsync()).Entries["taqnyat"];

        entry.Status.ShouldBe(HealthStatus.Degraded);
        entry.Description.ShouldBe("Service is down for maintenance");
        entry.Data["service"].ShouldBe("SMS");
    }

    [Fact]
    public async Task Unhealthy_when_the_status_cannot_be_read()
    {
        var (fake, services) = await Start(b => b.AddTaqnyatCheck());
        await using var _ = services;
        await using var __ = fake;
        fake.State.Always(FakeRoute.SystemStatus, SmsScenarios.ServerError(503));

        var entry = (await services.GetRequiredService<HealthCheckService>().CheckHealthAsync()).Entries["taqnyat"];

        entry.Status.ShouldBe(HealthStatus.Unhealthy);
        entry.Data["errorKind"].ShouldBe("ServiceUnavailable");
    }

    [Fact]
    public async Task The_failure_status_name_and_tags_are_configurable()
    {
        var (fake, services) = await Start(b => b.AddTaqnyatCheck("sms-gateway", HealthStatus.Degraded, ["ready"]));
        await using var _ = services;
        await using var __ = fake;
        fake.State.Always(FakeRoute.SystemStatus, SmsScenarios.ServerError(500));

        var report = await services.GetRequiredService<HealthCheckService>().CheckHealthAsync(r => r.Tags.Contains("ready"));

        report.Entries["sms-gateway"].Status.ShouldBe(HealthStatus.Degraded);
    }

    [Fact]
    public async Task The_check_does_not_need_a_valid_token()
    {
        var (fake, services) = await Start(b => b.AddTaqnyatCheck());
        await using var _ = services;
        await using var __ = fake;
        fake.State.ExpectedToken = "something-else";

        (await services.GetRequiredService<HealthCheckService>().CheckHealthAsync()).Status.ShouldBe(HealthStatus.Healthy);
    }
}
