using System.Text.Json;

namespace Taqnyat.AspNetCore.LiveTests;

/// <summary>Collects sanitised request/response pairs of a live run into a JSON-lines file.</summary>
internal sealed class RecordingSink(string directory, IReadOnlyList<string?> secrets, IReadOnlyList<string?> phoneNumbers)
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };
    private readonly object _gate = new();
    private readonly string _file = Path.Combine(directory, $"live-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.jsonl");

    public string File => _file;

    public void Record(HttpMethod method, Uri? uri, string? requestBody, int status, string? responseBody)
    {
        var entry = new
        {
            capturedAt = DateTimeOffset.UtcNow,
            method = method.Method,
            path = uri?.PathAndQuery,
            requestBody = ResponseSanitizer.Sanitize(requestBody, secrets, phoneNumbers),
            status,
            responseBody = ResponseSanitizer.Sanitize(responseBody, secrets, phoneNumbers),
        };

        lock (_gate)
        {
            Directory.CreateDirectory(directory);
            System.IO.File.AppendAllText(_file, JsonSerializer.Serialize(entry, Json) + Environment.NewLine);
        }
    }
}

/// <summary>Observes every exchange without changing it.</summary>
internal sealed class RecordingHandler(RecordingSink sink) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var requestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        var response = await base.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        sink.Record(request.Method, request.RequestUri, requestBody, (int)response.StatusCode, responseBody);
        return response;
    }
}
