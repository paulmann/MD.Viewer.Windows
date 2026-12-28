using System.Net;
using System.Net.Http;
using System.Net.Sockets;

namespace MdViewer.Core.Text;

/// <summary>Raw bytes of a fetched http(s) resource together with its final URL and charset.</summary>
public sealed record WebFetchResult(byte[] Bytes, Uri FinalUri, string? Charset);

/// <summary>
/// Minimal http/https fetcher for documents and images. It follows a bounded number of
/// redirects, decompresses gzip/deflate/brotli, sends no cookies, trusts the system proxy,
/// validates TLS normally and stops reading once the caller's byte cap is exceeded. Every
/// hop resolves its host once, validates all returned addresses and connects the socket to
/// that pinned address so a later DNS answer cannot redirect the connection to a private
/// host (DNS rebinding/TOCTOU).
/// </summary>
public static class WebFetch
{
    public const int DefaultTimeoutSeconds = 20;
    public const int MaxRedirects = 5;
    public const int MaxDocumentBytes = 64 * 1024 * 1024;

    private const string UserAgent = "MDViewer/1.6 (+https://github.com/paulmann/MD.Viewer.Windows)";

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
    /// a private/loopback host. <paramref name="allowPrivateAddresses"/> decides per request
    /// whether a host resolving to a private address may be connected to; when omitted, only a
    /// start URL that is itself private may use private addresses.
    /// </summary>
    public static WebFetchResult Fetch(
        string url,
        int maxBytes,
        TimeSpan? timeout = null,
        Func<Uri, bool>? redirectPolicy = null,
        Func<Uri, bool>? allowPrivateAddresses = null)
    {
        if (!DocumentSource.IsWebUrl(url) || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out Uri? uri))
        {
            throw new InvalidOperationException("only http and https URLs are supported");
        }

        using var cts = new CancellationTokenSource(timeout ?? TimeSpan.FromSeconds(DefaultTimeoutSeconds));
        try
        {
            return FetchAsync(uri, maxBytes, redirectPolicy, allowPrivateAddresses, cts.Token).GetAwaiter().GetResult();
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
        Func<Uri, bool>? allowPrivateAddresses,
        CancellationToken token)
    {
        Uri start = new(DocumentSource.NormalizeWebUri(uri), UriKind.Absolute);
        Uri current = start;
        int redirects = 0;
        bool? startPrivate = null;

        while (true)
        {
            bool privateAllowed = allowPrivateAddresses is not null
                ? allowPrivateAddresses(current)
                : (startPrivate ??= StartAllowsPrivate(start));

            IPAddress pinned = await ResolvePinnedAddressAsync(current, privateAllowed, token).ConfigureAwait(false);

            using var handler = CreateHandler(pinned, current.DnsSafeHost);
            using var client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
            client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
            using var request = new HttpRequestMessage(HttpMethod.Get, current);
            using HttpResponseMessage response = await client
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

                startPrivate ??= StartAllowsPrivate(start);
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

                await buffer.WriteAsync(chunk.AsMemory(0, read), token).ConfigureAwait(false);
            }

            return new WebFetchResult(buffer.ToArray(), current, charset);
        }
    }

    /// <summary>
    /// Whether the start URL itself is local/private. A resolution failure is not treated as
    /// private here (the initial pinned lookup fails separately); this keeps a public start URL
    /// public-only for redirect validation.
    /// </summary>
    private static bool StartAllowsPrivate(Uri start)
    {
        if (DocumentSource.IsPrivateHost(start.Host))
        {
            return true;
        }

        return DocumentSource.TryResolveHostAddresses(start.Host, out IPAddress[] addresses)
            && addresses.Any(DocumentSource.IsPrivateAddress);
    }

    /// <summary>
    /// Resolves the request host once, validates every returned address and returns the address
    /// the socket must connect to. The handler's ConnectCallback uses this exact address, so a
    /// second DNS answer cannot move the connection to another (private) target.
    /// </summary>
    private static async Task<IPAddress> ResolvePinnedAddressAsync(Uri uri, bool allowPrivate, CancellationToken token)
    {
        string host = uri.DnsSafeHost;
        if (string.IsNullOrWhiteSpace(host))
        {
            host = uri.Host.Trim('[', ']');
        }

        IPAddress[] addresses;
        if (IPAddress.TryParse(host, out IPAddress? literal))
        {
            addresses = [literal];
        }
        else
        {
            addresses = await Dns.GetHostAddressesAsync(host, token).ConfigureAwait(false);
        }

        if (addresses.Length == 0)
        {
            throw new InvalidOperationException("host did not resolve");
        }

        if (!allowPrivate && addresses.Any(DocumentSource.IsPrivateAddress))
        {
            throw new InvalidOperationException("address resolves to a private network");
        }

        return addresses.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork) ?? addresses[0];
    }

    private static SocketsHttpHandler CreateHandler(IPAddress pinned, string host)
    {
        return new SocketsHttpHandler
        {
            // Redirects are followed manually so every hop is validated (scheme, host,
            // credentials, no https -> http downgrade), resolved and counted.
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.All,
            UseCookies = false,
            ConnectTimeout = TimeSpan.FromSeconds(8),
            ConnectCallback = async (context, cancellationToken) =>
            {
                bool direct = string.Equals(context.DnsEndPoint.Host, host, StringComparison.OrdinalIgnoreCase);
                Socket socket = direct
                    ? new Socket(pinned.AddressFamily, SocketType.Stream, ProtocolType.Tcp)
                    : new Socket(SocketType.Stream, ProtocolType.Tcp);
                try
                {
                    socket.NoDelay = true;
                    if (direct)
                    {
                        await socket
                            .ConnectAsync(new IPEndPoint(pinned, context.DnsEndPoint.Port), cancellationToken)
                            .ConfigureAwait(false);
                    }
                    else
                    {
                        // A system proxy endpoint is resolved normally; the target host was
                        // validated before the request and the proxy performs its own resolution.
                        await socket.ConnectAsync(context.DnsEndPoint, cancellationToken).ConfigureAwait(false);
                    }

                    return new NetworkStream(socket, ownsSocket: true);
                }
                catch
                {
                    socket.Dispose();
                    throw;
                }
            },
        };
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
