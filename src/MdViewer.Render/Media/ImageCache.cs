using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using MdViewer.Core.Text;

namespace MdViewer.Render.Media;

/// <summary>A resolved image: bitmap when loadable, otherwise a diagnostic.</summary>
public sealed class ImageAsset
{
    public Bitmap? Bitmap { get; init; }

    public Size PixelSize { get; init; }

    public string? Error { get; init; }

    public string DisplayName { get; init; } = string.Empty;

    /// <summary>Absolute path for local images (used to open them on click).</summary>
    public string? ResolvedPath { get; init; }

    public bool IsUsable => Bitmap is not null;
}

/// <summary>
/// Loads images relative to the document: local files, files on the document's SMB share,
/// data URIs and http/https images (from web documents or absolute URLs). A local document
/// never triggers an SMB connection through an absolute UNC image. Bitmaps are cached in a
/// bounded LRU cache by path + write time (URL for remote images) so live reloads pick up
/// replaced files without letting the cache grow without limit.
/// </summary>
public sealed class ImageCache : IDisposable
{
    public const int MaxImageBytes = 64 * 1024 * 1024;
    public const int MaxDataUriLength = 10 * 1024 * 1024;
    public const long MaxImagePixels = 100_000_000;
    public const int MaxImageSide = 32_000;
    public const int MaxRemoteRequestsPerLayout = 24;

    /// <summary>Decoded bitmaps are downscaled to at most this pixel count (64 MB at 4 B/px).</summary>
    public const long MaxDecodedPixels = 16_000_000;

    public const int MaxCacheEntries = 32;
    public const long MaxCacheBytes = 96L * 1024 * 1024;

    public static readonly TimeSpan RemoteRequestTimeout = TimeSpan.FromSeconds(8);

    private readonly Dictionary<string, CacheEntry> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly Stopwatch _layoutClock = Stopwatch.StartNew();
    private readonly HashSet<string> _warned = new(StringComparer.OrdinalIgnoreCase);
    private long _cacheBytes;
    private long _useClock;
    private int _remoteRequests;

    /// <summary>Total time a single layout pass may spend fetching remote images.</summary>
    public TimeSpan RemoteLayoutTimeBudget { get; set; } = TimeSpan.FromSeconds(10);

    public int CachedEntryCount => _cache.Count;

    public long CachedBytes => _cacheBytes;

    public string? BaseDirectory { get; set; }

    public bool ShowMissingPlaceholder { get; set; } = true;

    /// <summary>
    /// External http/https images stay off until the user explicitly allows them for the open
    /// document (the window shows an "Allow external images" bar when the document uses them).
    /// </summary>
    public bool AllowRemoteImages { get; set; }

    public static bool ExceedsLimits(int width, int height) =>
        width <= 0 || height <= 0 || width > MaxImageSide || height > MaxImageSide || (long)width * height > MaxImagePixels;

    /// <summary>
    /// True for the image formats the viewer accepts (PNG, JPEG, GIF, WebP). The signature is
    /// checked before GDI+ sees the bytes, keeping parsers such as WMF/EMF/TIFF out of reach.
    /// </summary>
    public static bool IsSupportedImageSignature(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 8
            && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47
            && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A)
        {
            return true;
        }

        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
        {
            return true;
        }

        if (bytes.Length >= 6
            && bytes[0] == (byte)'G' && bytes[1] == (byte)'I' && bytes[2] == (byte)'F'
            && bytes[3] == (byte)'8' && (bytes[4] == (byte)'7' || bytes[4] == (byte)'9') && bytes[5] == (byte)'a')
        {
            return true;
        }

        if (bytes.Length >= 12
            && bytes[0] == (byte)'R' && bytes[1] == (byte)'I' && bytes[2] == (byte)'F' && bytes[3] == (byte)'F'
            && bytes[8] == (byte)'W' && bytes[9] == (byte)'E' && bytes[10] == (byte)'B' && bytes[11] == (byte)'P')
        {
            return true;
        }

        return false;
    }

    /// <summary>Resets the per-layout remote image budget and the total layout time budget.</summary>
    public void BeginLayout()
    {
        _remoteRequests = 0;
        _layoutClock.Restart();
    }

    public ImageAsset Resolve(string url, string? baseDirectory = null)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return new ImageAsset { Error = "empty image source" };
        }

        if (url.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
        {
            return ResolveDataUri(url);
        }

        string directory = baseDirectory ?? BaseDirectory ?? Directory.GetCurrentDirectory();
        bool webBase = DocumentSource.IsWebUrl(directory);
        bool httpPrefix = url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
        if (httpPrefix)
        {
            if (!DocumentSource.IsWebUrl(url))
            {
                return new ImageAsset { Error = "invalid URL", DisplayName = url };
            }

            if (!AllowRemoteImages)
            {
                return new ImageAsset { Error = "external images are disabled", DisplayName = DocumentSource.DisplayName(url) };
            }

            string absolute = DocumentSource.NormalizeWebUri(new Uri(url, UriKind.Absolute));
            if (!IsRemoteImageAllowed(absolute, directory, webBase, out string? denied))
            {
                return new ImageAsset { Error = denied ?? "remote image blocked", DisplayName = DocumentSource.DisplayName(absolute) };
            }

            return ResolveWeb(absolute, directory, webBase);
        }

        if (webBase)
        {
            if (DocumentSource.TryResolveWebReference(directory, url, out string webUrl))
            {
                if (!AllowRemoteImages)
                {
                    return new ImageAsset { Error = "external images are disabled", DisplayName = DocumentSource.DisplayName(webUrl) };
                }

                if (!IsRemoteImageAllowed(webUrl, directory, webBase: true, out string? denied))
                {
                    return new ImageAsset { Error = denied ?? "remote image blocked", DisplayName = DocumentSource.DisplayName(webUrl) };
                }

                return ResolveWeb(webUrl, directory, webBase: true);
            }

            return new ImageAsset { Error = "unsupported image address", DisplayName = url };
        }

        if (url.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        {
            // Local file URIs are resolved by the link policy; images use plain paths.
            return new ImageAsset { Error = "file URI image not loaded", DisplayName = url };
        }

        if (url.StartsWith("//", StringComparison.Ordinal))
        {
            // Protocol-relative image inside a local document: refuse rather than turn it into SMB.
            return new ImageAsset { Error = "network images are disabled from local documents", DisplayName = url };
        }

        if (PathGuard.IsDevicePath(url))
        {
            return new ImageAsset { Error = "device path", DisplayName = url };
        }

        string path;
        try
        {
            path = Path.GetFullPath(url.Replace('/', Path.DirectorySeparatorChar), directory);
        }
        catch (Exception ex)
        {
            return new ImageAsset { Error = ex.Message, DisplayName = url };
        }

        bool networkBase = PathGuard.IsNetworkPath(directory);
        if (PathGuard.IsDevicePath(path) || (!networkBase && PathGuard.IsNetworkPath(path)))
        {
            // An absolute UNC image in a local document would make Windows open an SMB connection
            // before the user asked for one; relative images of an SMB document are allowed.
            return new ImageAsset { Error = "network images are disabled from local documents", DisplayName = url };
        }

        if (networkBase)
        {
            // Stay on the document's own SMB share: an untrusted document must not trigger
            // NTLM authentication against another server or share.
            if (!DocumentSource.TryGetUncShareRoot(directory, out string baseShare)
                || !DocumentSource.TryGetUncShareRoot(path, out string imageShare)
                || !string.Equals(baseShare, imageShare, StringComparison.OrdinalIgnoreCase))
            {
                return new ImageAsset { Error = "network images from another share are blocked", DisplayName = url };
            }
        }

        if (!File.Exists(path))
        {
            return new ImageAsset { Error = "file not found", DisplayName = Path.GetFileName(path), ResolvedPath = path };
        }

        try
        {
            if (new FileInfo(path).Length > MaxImageBytes)
            {
                return new ImageAsset { Error = "image is too large", DisplayName = Path.GetFileName(path), ResolvedPath = path };
            }
        }
        catch
        {
            // an unreadable size falls through to the normal read error path
        }

        DateTime stamp;
        try
        {
            stamp = File.GetLastWriteTimeUtc(path);
        }
        catch
        {
            stamp = DateTime.MinValue;
        }

        if (_cache.TryGetValue(path, out CacheEntry? cached))
        {
            if (cached.Stamp == stamp)
            {
                cached.LastUsed = ++_useClock;
                return cached.Asset;
            }

            RemoveEntry(path);
        }

        ImageAsset asset;
        byte[]? bytes = ReadFileBytes(path, out string? readError);
        if (bytes is null)
        {
            asset = new ImageAsset { Error = readError ?? "cannot read image", DisplayName = Path.GetFileName(path), ResolvedPath = path };
        }
        else
        {
            asset = DecodeBytes(bytes, Path.GetFileName(path), path);
        }

        PutCache(path, stamp, asset);
        return asset;
    }

    public void Clear()
    {
        foreach (CacheEntry entry in _cache.Values)
        {
            entry.Asset.Bitmap?.Dispose();
        }

        _cache.Clear();
        _cacheBytes = 0;
        _warned.Clear();
    }

    public void Dispose() => Clear();

    /// <summary>Reads an image file with the byte limit enforced while streaming.</summary>
    private static byte[]? ReadFileBytes(string path, out string? error)
    {
        error = null;
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            if (stream.Length > MaxImageBytes)
            {
                error = "image is too large";
                return null;
            }

            using var memory = new MemoryStream((int)Math.Min(stream.Length, int.MaxValue));
            byte[] buffer = new byte[81920];
            int read;
            while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
            {
                if (memory.Length + read > MaxImageBytes)
                {
                    error = "image is too large";
                    return null;
                }

                memory.Write(buffer, 0, read);
            }

            return memory.ToArray();
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return null;
        }
    }

    /// <summary>
    /// Remote image policy: loopback/private/link-local targets are only allowed when the document
    /// itself is served from a private host on the same host name; an https document may not load
    /// http images. A public host is checked against fresh DNS answers by the fetcher too.
    /// </summary>
    private static bool IsRemoteImageAllowed(string targetUrl, string baseLocation, bool webBase, out string? reason)
    {
        reason = null;
        if (!DocumentSource.IsWebUrl(targetUrl) || !Uri.TryCreate(targetUrl, UriKind.Absolute, out Uri? target))
        {
            reason = "invalid URL";
            return false;
        }

        Uri? baseUri = null;
        if (webBase && DocumentSource.IsWebUrl(baseLocation) && Uri.TryCreate(baseLocation, UriKind.Absolute, out Uri? parsedBase))
        {
            baseUri = parsedBase;
        }

        if (baseUri is not null && baseUri.Scheme == Uri.UriSchemeHttps && target.Scheme == Uri.UriSchemeHttp)
        {
            reason = "insecure image URL";
            return false;
        }

        bool sameHost = baseUri is not null
            && string.Equals(baseUri.DnsSafeHost, target.DnsSafeHost, StringComparison.OrdinalIgnoreCase);
        if (sameHost && IsPrivateDocumentHost(baseUri!))
        {
            // Same-host images of a document on a private host/loopback are expected (local dev
            // servers, intranets); other private targets are blocked to prevent SSRF/CSRF probes.
            return true;
        }

        if (DocumentSource.IsPrivateHost(target.Host) || DocumentSource.ResolvesToPrivateHost(target.Host))
        {
            reason = "remote image on a private network is blocked";
            return false;
        }

        return true;
    }

    private static bool IsPrivateDocumentHost(Uri baseUri)
    {
        if (DocumentSource.IsPrivateHost(baseUri.Host))
        {
            return true;
        }

        // Unlike the fail-closed policy check, a DNS failure here must not turn an unknown
        // public host into a private one; the fetch itself will fail in that case.
        return DocumentSource.TryResolveHostAddresses(baseUri.Host, out IPAddress[] addresses)
            && addresses.Any(DocumentSource.IsPrivateAddress);
    }

    /// <summary>
    /// Decides whether a request for <paramref name="target"/> may connect to a private IP.
    /// This is only the case for a same-host image of a document that is itself served from a
    /// private host; public documents and local documents may only reach public addresses.
    /// </summary>
    private static bool AllowsPrivateAddress(Uri target, string baseLocation, bool webBase)
    {
        if (!webBase || !DocumentSource.IsWebUrl(baseLocation) || !Uri.TryCreate(baseLocation, UriKind.Absolute, out Uri? baseUri))
        {
            return false;
        }

        return string.Equals(baseUri.DnsSafeHost, target.DnsSafeHost, StringComparison.OrdinalIgnoreCase)
            && IsPrivateDocumentHost(baseUri);
    }

    private static ImageAsset DecodeBytes(byte[] bytes, string displayName, string? resolvedPath)
    {
        if (!IsSupportedImageSignature(bytes))
        {
            return new ImageAsset { Error = "unsupported image format", DisplayName = displayName, ResolvedPath = resolvedPath };
        }

        try
        {
            using var stream = new MemoryStream(bytes);
            using var source = Image.FromStream(stream, useEmbeddedColorManagement: false, validateImageData: true);
            return CreateAsset(source, displayName, resolvedPath);
        }
        catch (Exception ex)
        {
            return new ImageAsset { Error = ex.Message, DisplayName = displayName, ResolvedPath = resolvedPath };
        }
    }

    /// <summary>
    /// Copies a decoded image into a 32bpp bitmap. Images above <see cref="MaxDecodedPixels"/>
    /// are downscaled for display while <see cref="ImageAsset.PixelSize"/> keeps the source
    /// dimensions, so a single 100 MP image cannot allocate ~400 MB for the whole session.
    /// </summary>
    private static ImageAsset CreateAsset(Image source, string displayName, string? resolvedPath)
    {
        int sourceWidth = source.Width;
        int sourceHeight = source.Height;
        if (ExceedsLimits(sourceWidth, sourceHeight))
        {
            return new ImageAsset { Error = "image dimensions are too large", DisplayName = displayName, ResolvedPath = resolvedPath };
        }

        double scale = 1.0;
        long pixels = (long)sourceWidth * sourceHeight;
        if (pixels > MaxDecodedPixels)
        {
            scale = Math.Sqrt((double)MaxDecodedPixels / pixels);
        }

        int targetWidth = Math.Max(1, (int)Math.Floor(sourceWidth * scale));
        int targetHeight = Math.Max(1, (int)Math.Floor(sourceHeight * scale));
        Bitmap? bitmap = null;
        try
        {
            bitmap = new Bitmap(targetWidth, targetHeight, PixelFormat.Format32bppPArgb);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                graphics.DrawImage(source, 0, 0, targetWidth, targetHeight);
            }

            return new ImageAsset
            {
                Bitmap = bitmap,
                PixelSize = new Size(sourceWidth, sourceHeight),
                DisplayName = displayName,
                ResolvedPath = resolvedPath,
            };
        }
        catch (Exception ex)
        {
            bitmap?.Dispose();
            return new ImageAsset { Error = ex.Message, DisplayName = displayName, ResolvedPath = resolvedPath };
        }
    }

    /// <summary>Content-addressed key: unlike length + GetHashCode it cannot collide on distinct images.</summary>
    private static string DataUriKey(string url)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(url));
        return "data:" + Convert.ToHexString(hash);
    }

    private static long EstimateBytes(ImageAsset asset) =>
        asset.Bitmap is { } bitmap ? ((long)bitmap.Width * bitmap.Height * 4) + 4096 : 1024;

    private ImageAsset ResolveWeb(string url, string baseLocation, bool webBase)
    {
        string key = "web:" + url;
        if (_cache.TryGetValue(key, out CacheEntry? cached))
        {
            cached.LastUsed = ++_useClock;
            return cached.Asset;
        }

        if (_remoteRequests >= MaxRemoteRequestsPerLayout)
        {
            return new ImageAsset { Error = "remote image limit reached", DisplayName = DocumentSource.DisplayName(url) };
        }

        TimeSpan remaining = RemoteLayoutTimeBudget - _layoutClock.Elapsed;
        if (remaining <= TimeSpan.Zero)
        {
            return new ImageAsset { Error = "remote image time budget reached", DisplayName = DocumentSource.DisplayName(url) };
        }

        _remoteRequests++;
        TimeSpan timeout = remaining < RemoteRequestTimeout ? remaining : RemoteRequestTimeout;
        ImageAsset asset;
        try
        {
            WebFetchResult fetched = WebFetch.Fetch(
                url,
                MaxImageBytes,
                timeout,
                redirectPolicy: next => IsRemoteImageAllowed(next.AbsoluteUri, baseLocation, webBase, out _),
                allowPrivateAddresses: next => AllowsPrivateAddress(next, baseLocation, webBase));
            asset = DecodeBytes(fetched.Bytes, DocumentSource.DisplayName(url), url);
        }
        catch (Exception ex)
        {
            asset = new ImageAsset { Error = ex.Message, DisplayName = DocumentSource.DisplayName(url) };
        }

        PutCache(key, DateTime.MinValue, asset);
        return asset;
    }

    private ImageAsset ResolveDataUri(string url)
    {
        string key = DataUriKey(url);
        if (_cache.TryGetValue(key, out CacheEntry? cached))
        {
            cached.LastUsed = ++_useClock;
            return cached.Asset;
        }

        try
        {
            if (url.Length > MaxDataUriLength)
            {
                return new ImageAsset { Error = "embedded image too large" };
            }

            int comma = url.IndexOf(',');
            if (comma < 0)
            {
                return new ImageAsset { Error = "unsupported data URI" };
            }

            string header = url[5..comma];
            if (!header.Contains("base64", StringComparison.OrdinalIgnoreCase))
            {
                return new ImageAsset { Error = "unsupported data URI" };
            }

            byte[] bytes = Convert.FromBase64String(url[(comma + 1)..]);
            ImageAsset asset = DecodeBytes(bytes, "embedded image", null);
            if (asset.IsUsable)
            {
                PutCache(key, DateTime.MinValue, asset);
            }

            return asset;
        }
        catch (Exception ex)
        {
            return new ImageAsset { Error = ex.Message };
        }
    }

    private void PutCache(string key, DateTime stamp, ImageAsset asset)
    {
        RemoveEntry(key);
        long bytes = EstimateBytes(asset);
        _cache[key] = new CacheEntry { Stamp = stamp, Asset = asset, Bytes = bytes, LastUsed = ++_useClock };
        _cacheBytes += bytes;

        // Evict least-recently-used entries, but never the entry just inserted: a single large
        // bitmap may exceed the soft cap and is still needed by the layout currently being built.
        while ((_cache.Count > MaxCacheEntries || _cacheBytes > MaxCacheBytes) && _cache.Count > 1)
        {
            string? oldestKey = null;
            long oldestUse = long.MaxValue;
            foreach ((string candidateKey, CacheEntry entry) in _cache)
            {
                if (candidateKey == key || entry.LastUsed >= oldestUse)
                {
                    continue;
                }

                oldestUse = entry.LastUsed;
                oldestKey = candidateKey;
            }

            if (oldestKey is null)
            {
                break;
            }

            RemoveEntry(oldestKey);
        }
    }

    /// <summary>
    /// Drops a cache entry. The bitmap is not disposed immediately because the layout currently
    /// being built may still reference it; the GDI+ Image finalizer releases it once unreachable.
    /// </summary>
    private void RemoveEntry(string key)
    {
        if (_cache.Remove(key, out CacheEntry? entry))
        {
            _cacheBytes = Math.Max(0, _cacheBytes - entry.Bytes);
        }
    }

    private sealed class CacheEntry
    {
        public required DateTime Stamp { get; init; }

        public required ImageAsset Asset { get; init; }

        public required long Bytes { get; init; }

        public long LastUsed { get; set; }
    }
}
