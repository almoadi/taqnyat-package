using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Globalization;

using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.Diagnostics;

/// <summary>
/// Traces and metrics of every Taqnyat call. Add them to OpenTelemetry with
/// <c>.AddSource(TaqnyatTelemetry.Name)</c> and <c>.AddMeter(TaqnyatTelemetry.Name)</c>.
/// Instruments: <c>taqnyat.client.requests</c> (counter) and <c>taqnyat.client.duration</c> (histogram, ms), tagged with
/// <c>taqnyat.api</c>, <c>taqnyat.operation</c>, <c>taqnyat.outcome</c> and, on failure, <c>taqnyat.error.kind</c> /
/// <c>taqnyat.error.code</c>. Phone numbers, tokens and message text are never recorded.
/// </summary>
public static class TaqnyatTelemetry
{
    /// <summary>Name of the <see cref="ActivitySource"/> and the <see cref="Meter"/>.</summary>
    public const string Name = "Taqnyat.AspNetCore";

    private static readonly string Version = typeof(TaqnyatTelemetry).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
    private static readonly ActivitySource Source = new(Name, Version);
    private static readonly Meter Meter = new(Name, Version);
    private static readonly Counter<long> Requests = Meter.CreateCounter<long>(
        "taqnyat.client.requests", unit: "{request}", description: "Calls made to the Taqnyat API.");

    private static readonly Histogram<double> Duration = Meter.CreateHistogram<double>(
        "taqnyat.client.duration", unit: "ms", description: "Duration of calls to the Taqnyat API.");

    internal static async Task<TaqnyatResult<T>> MeasureAsync<T>(string api, string operation, Func<Task<TaqnyatResult<T>>> call)
    {
        using var activity = Source.StartActivity($"taqnyat.{api}.{operation}", ActivityKind.Client);
        activity?.SetTag("taqnyat.api", api);
        activity?.SetTag("taqnyat.operation", operation);

        var started = Stopwatch.GetTimestamp();
        try
        {
            var result = await call().ConfigureAwait(false);
            Record(api, operation, result.IsSuccess ? null : result.Error, Stopwatch.GetElapsedTime(started));
            if (!result.IsSuccess)
            {
                activity?.SetTag("taqnyat.error.kind", result.Error.Kind.ToString());
                activity?.SetStatus(ActivityStatusCode.Error, result.Error.Kind.ToString());
            }

            return result;
        }
        catch (OperationCanceledException)
        {
            activity?.SetStatus(ActivityStatusCode.Unset);
            throw;
        }
    }

    private static void Record(string api, string operation, TaqnyatError? error, TimeSpan elapsed)
    {
        var tags = new TagList
        {
            { "taqnyat.api", api },
            { "taqnyat.operation", operation },
            { "taqnyat.outcome", error is null ? "success" : "failure" },
        };

        if (error is not null)
        {
            tags.Add("taqnyat.error.kind", error.Kind.ToString());
            if (error.VendorCode is { } code)
            {
                tags.Add("taqnyat.error.code", code.ToString(CultureInfo.InvariantCulture));
            }
        }

        Requests.Add(1, tags);
        Duration.Record(elapsed.TotalMilliseconds, tags);
    }
}
