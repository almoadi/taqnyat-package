using System.Text.Json.Nodes;

namespace Taqnyat.AspNetCore.TestKit.Server;

/// <summary>What the fake server received.</summary>
public sealed record CapturedRequest(string Method, string Path, string Query, string? Authorization, string? Body)
{
    /// <summary>The body parsed as JSON, or <see langword="null"/> when absent or not JSON.</summary>
    public JsonNode? Json
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Body))
            {
                return null;
            }

            try
            {
                return JsonNode.Parse(Body);
            }
            catch (System.Text.Json.JsonException)
            {
                return null;
            }
        }
    }
}
