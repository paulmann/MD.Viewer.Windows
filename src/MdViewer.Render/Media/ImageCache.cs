using System.Drawing;
using System.Drawing.Imaging;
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
/// never triggers an SMB connection through an absolute UNC image. Bitmaps are cached by
/// path + write time (URL for remote images) so live reloads pick up replaced files.
/// </summary>
public sealed class ImageCache : IDisposable
{
    public const int MaxImageBytes = 64 * 1024 * 1024;
    public const int MaxDataUriLength = 10 * 1024 * 1024;
    public const long MaxImagePixels = 100_000_000;
    public const int MaxImageSide = 32_000;

    private readonly Dictionary<string, (DateTime Stamp, ImageAsset Asset)> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _warned = new(StringComparer.OrdinalIgnoreCase);

    public static bool ExceedsLimits(int width, int height) =>
        width <= 0 || height <= 0 || width > MaxImageSide || height > MaxImageSide || (long)width * height > MaxImagePixels;

    public string? BaseDirectory { get; set; }

    public bool ShowMissingPlaceholder { get; set; } = true;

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
        if (DocumentSource.IsWebUrl(url))
        {
            return ResolveWeb(url);
        }

        if (webBase)
        {
            if (DocumentSource.TryResolveWebReference(directory, url, out string webUrl))
            {
                return ResolveWeb(webUrl);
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

        if (_cache.TryGetValue(path, out var cached) && cached.Stamp == stamp)
        {
            return cached.Asset;
        }

        ImageAsset asset;
        try
        {
            // Read into memory so the file is never locked on disk.
            byte[] bytes = File.ReadAllBytes(path);
            asset = DecodeBytes(bytes, Path.GetFileName(path), path);
        }
        catch (Exception ex)
        {
            asset = new ImageAsset { Error = ex.Message, DisplayName = Path.GetFileName(path) };
        }

        _cache[path] = (stamp, asset);
        return asset;
    }

    private ImageAsset ResolveWeb(string url)
    {
        string key = "web:" + url;
        if (_cache.TryGetValue(key, out var cached))
        {
            return cached.Asset;
        }

        ImageAsset asset;
        try
        {
            WebFetchResult fetched = WebFetch.Fetch(url, MaxImageBytes, TimeSpan.FromSeconds(15));
            asset = DecodeBytes(fetched.Bytes, DocumentSource.DisplayName(url), url);
        }
        catch (Exception ex)
        {
            asset = new ImageAsset { Error = ex.Message, DisplayName = DocumentSource.DisplayName(url) };
        }

        _cache[key] = (DateTime.MinValue, asset);
        return asset;
    }

    private static ImageAsset DecodeBytes(byte[] bytes, string displayName, string resolvedPath)
    {
        try
        {
            using var stream = new MemoryStream(bytes);
            using var source = Image.FromStream(stream, useEmbeddedColorManagement: false, validateImageData: true);
            if (ExceedsLimits(source.Width, source.Height))
            {
                return new ImageAsset { Error = "image dimensions are too large", DisplayName = displayName, ResolvedPath = resolvedPath };
            }

            var bitmap = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppPArgb);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                graphics.DrawImage(source, 0, 0, bitmap.Width, bitmap.Height);
            }

            return new ImageAsset
            {
                Bitmap = bitmap,
                PixelSize = new Size(source.Width, source.Height),
                DisplayName = displayName,
                ResolvedPath = resolvedPath,
            };
        }
        catch (Exception ex)
        {
            return new ImageAsset { Error = ex.Message, DisplayName = displayName };
        }
    }

    private ImageAsset ResolveDataUri(string url)
    {
        string key = "data:" + url.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + url.GetHashCode().ToString("x8", System.Globalization.CultureInfo.InvariantCulture);
        if (_cache.TryGetValue(key, out var cached))
        {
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
            using var stream = new MemoryStream(bytes);
            using var source = Image.FromStream(stream, useEmbeddedColorManagement: false, validateImageData: true);
            if (ExceedsLimits(source.Width, source.Height))
            {
                return new ImageAsset { Error = "image dimensions are too large" };
            }

            var bitmap = new Bitmap(source);
            var asset = new ImageAsset { Bitmap = bitmap, PixelSize = source.Size, DisplayName = "embedded image" };
            _cache[key] = (DateTime.MinValue, asset);
            return asset;
        }
        catch (Exception ex)
        {
            return new ImageAsset { Error = ex.Message };
        }
    }

    public void Clear()
    {
        foreach (var entry in _cache.Values)
        {
            entry.Asset.Bitmap?.Dispose();
        }

        _cache.Clear();
        _warned.Clear();
    }

    public void Dispose() => Clear();
}

