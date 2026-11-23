using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.Common.Http;

/// <summary>
/// Performs one HTTP exchange and turns transport-level failures (network, timeout) into failed results.
/// Any HTTP response — including 4xx/5xx — is returned as a success here; interpreting it is the caller's job.
/// </summary>
internal static class HttpExchange
{
    public static async Task<TaqnyatResult<RawHttpResponse>> SendAsync(
        HttpClient client,
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await client
                .SendAsync(request, HttpCompletionOption.ResponseContentRead, cancellationToken)
                .ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            return TaqnyatResult<RawHttpResponse>.Success(new RawHttpResponse(response.StatusCode, body));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw; // the caller cancelled: that is not a Taqnyat failure
        }
        catch (OperationCanceledException)
        {
            return TaqnyatResult<RawHttpResponse>.Failure(
                new TaqnyatError(TaqnyatErrorKind.Timeout, "The request to Taqnyat timed out.") { IsTransient = true });
        }
        catch (HttpRequestException ex)
        {
            return TaqnyatResult<RawHttpResponse>.Failure(
                new TaqnyatError(TaqnyatErrorKind.Network, $"Could not reach Taqnyat: {ex.Message}") { IsTransient = true });
        }
    }
}
