using System.Net;
using System.Net.Http;

namespace MdViewer.Core.Text;

/// <summary>Raw bytes of a fetched http(s) resource together with its final URL and charset.</summary>
public sealed record WebFetchResult(byte[] Bytes, Uri FinalUri, string? Charset);

/// <summary>
/// Minimal http/https fetcher for documents and images. It follows a bounded number of
/// redirects, decompresses gzip/deflate/brotli, sends no cookies, trusts the system proxy,
/// validates TLS normally and stops reading once the caller's byte cap is exceeded.
/// </summary>
public static class WebFetch
{
    public const int DefaultTimeoutSeconds = 20;
    public const int MaxRedirects = 5;
    public const int MaxDocumentBytes = 64 * 1024 * 1024;

    private static readonly HttpClient Client = CreateClient();

    private static HttpClient CreateClient()
    {
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = true,
            MaxAutomaticRedirections = MaxRedirects,
            AutomaticDecompression = DecompressionMethods.All,
            UseCookies = false,
            ConnectTimeout = TimeSpan.FromSeconds(8),
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        };

        var client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("MDViewer/1.6 (+https://github.com/paulmann/MD.Viewer.Windows)");
        return client;
    }

    /// <summary>Downloads an http(s) resource synchronously, refusing more than <paramref name="maxBytes"/>.</summary>
    public static WebFetchResult Fetch(string url, int maxBytes, TimeSpan? timeout = null)
    {
        if (!DocumentSource.IsWebUrl(url) || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out Uri? uri))
        {
            throw new InvalidOperationException("only http and https URLs are supported");
        }

        using var cts = new CancellationTokenSource(timeout ?? TimeSpan.FromSeconds(DefaultTimeoutSeconds));
        try
        {
            return FetchAsync(uri, maxBytes, cts.Token).GetAwaiter().GetResult();
        }
        catch (OperationCanceledException)
        {
            throw new TimeoutException("the request timed out");
        }
    }

    private static async Task<WebFetchResult> FetchAsync(Uri uri, int maxBytes, CancellationToken token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        using HttpResponseMessage response = await Client
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token)
            .ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"HTTP {(int)response.StatusCode} {response.ReasonPhrase}".Trim());
        }

        long? declared = response.Content.Headers.ContentLength;
        if (declared is > 0 && declared.Value > maxBytes)
        {
            throw new InvalidOperationException("response is too large");
        }

        string? charset = response.Content.Headers.ContentType?.CharSet?.Trim().Trim('"');
        using Stream stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        using var buffer = new MemoryStream();
        byte[] chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk, token).ConfigureAwait(false)) > 0)
        {
            if (buffer.Length + read > maxBytes)
            {
                throw new InvalidOperationException("response is too large");
            }

            buffer.Write(chunk, 0, read);
        }

        Uri final = response.RequestMessage?.RequestUri ?? uri;
        return new WebFetchResult(buffer.ToArray(), final, charset);
    }
}
