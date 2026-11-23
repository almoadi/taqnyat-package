using System.Diagnostics.Metrics;

using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Diagnostics;
using Taqnyat.AspNetCore.Otp.Transport;
using Taqnyat.AspNetCore.Sms.Contracts;
using Taqnyat.AspNetCore.Sms.Transport;

namespace Taqnyat.AspNetCore.UnitTests.Diagnostics;

public class TelemetryTests
{
    private sealed record Measurement(string Instrument, double Value, Dictionary<string, object?> Tags);

    private static List<Measurement> Capture(Func<Task> act, string apiFilter)
    {
        var measurements = new List<Measurement>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Meter.Name == TaqnyatTelemetry.Name)
            {
                l.EnableMeasurementEvents(instrument);
            }
        };
        listener.SetMeasurementEventCallback<long>((instrument, value, tags, _) => Add(instrument, value, tags));
        listener.SetMeasurementEventCallback<double>((instrument, value, tags, _) => Add(instrument, value, tags));
        listener.Start();

        act().GetAwaiter().GetResult();
        return measurements;

        void Add(Instrument instrument, double value, ReadOnlySpan<KeyValuePair<string, object?>> tags)
        {
            var dictionary = tags.ToArray().ToDictionary(t => t.Key, t => t.Value);
            if (Equals(dictionary.GetValueOrDefault("taqnyat.api"), apiFilter))
            {
                lock (measurements)
                {
                    measurements.Add(new Measurement(instrument.Name, value, dictionary));
                }
            }
        }
    }

    [Fact]
    public void A_successful_call_is_counted_and_timed()
    {
        var api = $"test-{Guid.NewGuid():N}";

        var measurements = Capture(
            () => TaqnyatTelemetry.MeasureAsync(api, "op", () => Task.FromResult(TaqnyatResult<int>.Success(1))),
            api);

        var counter = measurements.Single(m => m.Instrument == "taqnyat.client.requests");
        counter.Value.ShouldBe(1);
        counter.Tags["taqnyat.operation"].ShouldBe("op");
        counter.Tags["taqnyat.outcome"].ShouldBe("success");
        counter.Tags.ContainsKey("taqnyat.error.kind").ShouldBeFalse();
        measurements.Single(m => m.Instrument == "taqnyat.client.duration").Value.ShouldBeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public void A_failed_call_carries_the_error_kind_and_vendor_code()
    {
        var api = $"test-{Guid.NewGuid():N}";
        var failure = TaqnyatResult<int>.Failure(new TaqnyatError(TaqnyatErrorKind.InvalidSender, "Sender Name not active") { VendorCode = 14 });

        var measurements = Capture(() => TaqnyatTelemetry.MeasureAsync(api, "send", () => Task.FromResult(failure)), api);

        var counter = measurements.Single(m => m.Instrument == "taqnyat.client.requests");
        counter.Tags["taqnyat.outcome"].ShouldBe("failure");
        counter.Tags["taqnyat.error.kind"].ShouldBe("InvalidSender");
        counter.Tags["taqnyat.error.code"].ShouldBe("14");
    }

    [Fact]
    public void Tags_never_contain_messages_or_numbers()
    {
        var api = $"test-{Guid.NewGuid():N}";
        var failure = TaqnyatResult<int>.Failure(new TaqnyatError(TaqnyatErrorKind.InvalidRecipient, "966500000000 is bad"));

        var measurements = Capture(() => TaqnyatTelemetry.MeasureAsync(api, "send", () => Task.FromResult(failure)), api);

        measurements.SelectMany(m => m.Tags.Values).Select(v => v?.ToString()).ShouldAllBe(v => v == null || !v.Contains("966500000000"));
    }

    [Fact]
    public void Cancellation_propagates_and_is_not_counted_as_a_failure()
    {
        var api = $"test-{Guid.NewGuid():N}";

        var measurements = Capture(
            async () => await Should.ThrowAsync<OperationCanceledException>(
                () => TaqnyatTelemetry.MeasureAsync<int>(api, "op", () => throw new OperationCanceledException())),
            api);

        measurements.ShouldBeEmpty();
    }

    [Fact]
    public async Task The_sms_decorator_delegates_and_returns_the_inner_result()
    {
        var inner = Substitute.For<ISmsApiClient>();
        var expected = TaqnyatResult<AccountBalance>.Success(new AccountBalance(1m, "SAR", "active", null));
        inner.GetBalanceAsync(Arg.Any<CancellationToken>()).Returns(expected);
        var client = new InstrumentedSmsApiClient(inner);

        var result = await client.GetBalanceAsync(CancellationToken.None);

        result.ShouldBeSameAs(expected);
        await inner.Received(1).GetBalanceAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task The_otp_decorator_delegates_both_operations()
    {
        var inner = Substitute.For<IOtpApiClient>();
        var response = TaqnyatResult<OtpApiResponse>.Success(new OtpApiResponse(5, null, null));
        inner.SendCodeAsync(Arg.Any<OtpSendCommand>(), Arg.Any<CancellationToken>()).Returns(response);
        inner.CheckCodeAsync(Arg.Any<OtpCheckCommand>(), Arg.Any<CancellationToken>()).Returns(response);
        var client = new InstrumentedOtpApiClient(inner);

        (await client.SendCodeAsync(new OtpSendCommand("966500000000", "S", Taqnyat.AspNetCore.Otp.Contracts.OtpLanguage.Arabic, "r", null), CancellationToken.None)).ShouldBeSameAs(response);
        (await client.CheckCodeAsync(new OtpCheckCommand("966500000000", "S", Taqnyat.AspNetCore.Otp.Contracts.OtpLanguage.Arabic, "r", "1"), CancellationToken.None)).ShouldBeSameAs(response);
    }
}
