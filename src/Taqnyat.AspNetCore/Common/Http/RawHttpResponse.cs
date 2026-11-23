using System.Net;

namespace Taqnyat.AspNetCore.Common.Http;

/// <summary>An HTTP response reduced to what the API clients need: the status and the body text.</summary>
internal sealed record RawHttpResponse(HttpStatusCode StatusCode, string Body);
