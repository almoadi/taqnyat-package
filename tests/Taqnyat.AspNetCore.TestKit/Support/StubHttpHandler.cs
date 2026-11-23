using System.Net;
using System.Text;

namespace Taqnyat.AspNetCore.TestKit.Support;

/// <summary>An <see cref="HttpMessageHandler"/> whose responses are decided by a delegate; records what it was sent.</summary>
public sealed class StubHttpHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond)
    : HttpMessageHandler
{
    private readonly List<RecordedRequest> _requests = [];

    public IReadOnlyList<RecordedRequest> Requests => _requests;

    public static StubHttpHandler Returning(HttpStatusCode status, string body = "", string mediaType = "application/json") =>
        new((_, _) => Task.FromResult(new HttpResponseMessage(status)
        {
            Content = new StringContent(body, Encoding.UTF8, mediaType),
        }));

    public static StubHttpHandler Throwing(Exception exception) =>
        new((_, _) => Task.FromException<HttpResponseMessage>(exception));

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        _requests.Add(new RecordedRequest(request.Method, request.RequestUri, request.Headers.Authorization?.ToString(), body));
        return await respond(request, cancellationToken);
    }
}

/// <summary>What a test double saw: method, URI, Authorization header and body.</summary>
public sealed record RecordedRequest(HttpMethod Method, Uri? Uri, string? Authorization, string? Body);
