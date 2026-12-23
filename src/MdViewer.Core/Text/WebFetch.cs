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
            // Redirects are followed manually so every hop is validated (scheme, host,
            // credentials, no https -> http downgrade) and counted.
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.All,
            UseCookies = false,
            ConnectTimeout = TimeSpan.FromSeconds(8),
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        };

        var client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("MDViewer/1.6 (+https://github.com/paulmann/MD.Viewer.Windows)");
        return client;
    }

    /// <summary>
    /// Validates one redirect hop: only http/https targets with a host and without embedded
    /// credentials, no https -> http downgrade, and the resolved URL stays within the length bound.
    /// </summary>
    public static bool TryResolveRedirect(Uri current, string? location, out Uri next, out string? error)
    {
        next = current;
        error = null;
        if (current is null)
        {
            error = "invalid redirect base";
            return false;
        }

        if (string.IsNullOrWhiteSpace(location))
        {
            error = "redirect without a location";
            return false;
        }

        string text = location.Trim();
        if (text.Length > DocumentSource.MaxUrlLength)
        {
            error = "redirect URL is too long";
            return false;
        }

        foreach (char c in text)
        {
            if (char.IsControl(c) || char.IsWhiteSpace(c))
            {
                error = "invalid redirect URL";
                return false;
            }
        }

        if (!Uri.TryCreate(current, text, out Uri? resolved))
        {
            error = "invalid redirect URL";
            return false;
        }

        string candidate = DocumentSource.NormalizeWebUri(resolved);
        if (!DocumentSource.IsWebUrl(candidate))
        {
            error = "redirect to an unsupported URL";
            return false;
        }

        if (current.Scheme == Uri.UriSchemeHttps && resolved.Scheme == Uri.UriSchemeHttp)
        {
            error = "redirect downgrades https to http";
            return false;
        }

        next = resolved;
        return true;
    }

    /// <summary>
    /// Downloads an http(s) resource synchronously, refusing more than <paramref name="maxBytes"/>.
    /// <paramref name="redirectPolicy"/> may reject individual redirect targets (for example the
    /// image loader's private-network policy); additionally, a public start URL never redirects to
    /// a private/loopback host.
    /// </summary>
    public static WebFetchResult Fetch(
        string url,
        int maxBytes,
        TimeSpan? timeout = null,
        Func<Uri, bool>? redirectPolicy = null)
    {
        if (!DocumentSource.IsWebUrl(url) || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out Uri? uri))
        {
            throw new InvalidOperationException("only http and https URLs are supported");
        }

        using var cts = new CancellationTokenSource(timeout ?? TimeSpan.FromSeconds(DefaultTimeoutSeconds));
        try
        {
            return FetchAsync(uri, maxBytes, redirectPolicy, cts.Token).GetAwaiter().GetResult();
        }
        catch (OperationCanceledException)
        {
            throw new TimeoutException("the request timed out");
        }
    }

    private static async Task<WebFetchResult> FetchAsync(
        Uri uri,
        int maxBytes,
        Func<Uri, bool>? redirectPolicy,
        CancellationToken token)
    {
        Uri start = new(DocumentSource.NormalizeWebUri(uri), UriKind.Absolute);
        Uri current = start;
        int redirects = 0;
        bool? startPrivate = null;

        while (true)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, current);
            using HttpResponseMessage response = await Client
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token)
                .ConfigureAwait(false);

            if (IsRedirect(response.StatusCode) && response.Headers.Location is not null)
            {
                if (redirects >= MaxRedirects)
                {
                    throw new InvalidOperationException("too many redirects");
                }

                if (!TryResolveRedirect(current, response.Headers.Location.OriginalString, out Uri next, out string? redirectError))
                {
                    throw new InvalidOperationException(redirectError ?? "invalid redirect");
                }

                if (redirectPolicy is not null && !redirectPolicy(next))
                {
                    throw new InvalidOperationException("redirect to a blocked address");
                }

                startPrivate ??= DocumentSource.IsPrivateHost(start.Host) || DocumentSource.ResolvesToPrivateHost(start.Host);
                if (!startPrivate.Value
                    && (DocumentSource.IsPrivateHost(next.Host) || DocumentSource.ResolvesToPrivateHost(next.Host)))
                {
                    throw new InvalidOperationException("redirect to a private network is blocked");
                }

                redirects++;
                current = next;
                continue;
            }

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
            if (!IsValidCharsetName(charset))
            {
                charset = null;
            }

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

            return new WebFetchResult(buffer.ToArray(), current, charset);
        }
    }

    private static bool IsRedirect(HttpStatusCode status) =>
        status is HttpStatusCode.MovedPermanently
            or HttpStatusCode.Found
            or HttpStatusCode.SeeOther
            or HttpStatusCode.TemporaryRedirect
            or HttpStatusCode.PermanentRedirect;

    private static bool IsValidCharsetName(string? charset)
    {
        if (string.IsNullOrEmpty(charset) || charset.Length > 64)
        {
            return false;
        }

        foreach (char c in charset)
        {
            if (!(char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.' or ':'))
            {
                return false;
            }
        }

        return true;
    }
}
