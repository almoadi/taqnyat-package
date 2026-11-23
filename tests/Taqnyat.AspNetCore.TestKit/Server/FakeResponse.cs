namespace Taqnyat.AspNetCore.TestKit.Server;

/// <summary>A scripted HTTP response.</summary>
/// <param name="StatusCode">HTTP status.</param>
/// <param name="Body">Response body.</param>
/// <param name="ContentType">Content-Type header.</param>
/// <param name="Delay">Wait this long before answering (to provoke client timeouts).</param>
public sealed record FakeResponse(int StatusCode, string Body, string ContentType = "application/json", TimeSpan? Delay = null);
