using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace MdViewer.Core.Text;

/// <summary>Where a document comes from: a local file, an SMB (UNC) share or an http(s) URL.</summary>
public enum DocumentSourceKind
{
    LocalFile,
    NetworkFile,
    Web,
}

/// <summary>
/// Address handling shared by the window, the CLI, the layout engine and the image cache:
/// normalising what the user typed (local path, UNC path, file URI or http/https URL),
/// deriving a display name/location and resolving references against the document base.
/// </summary>
public static class DocumentSource
{
    public const int MaxUrlLength = 8192;
    public const int MaxFileNameLength = 120;

    private const int HostCacheMaxEntries = 256;
    private const int HostLookupTimeoutSeconds = 2;

    private static readonly ConcurrentDictionary<string, HostResolution> ResolvedHosts = new(StringComparer.OrdinalIgnoreCase);
    private static readonly TimeSpan HostCacheTtl = TimeSpan.FromSeconds(30);

    private readonly record struct HostResolution(IPAddress[] Addresses, DateTime ExpiresUtc);

    private static readonly HashSet<string> ReservedDeviceNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <summary>
    /// True only for a bounded absolute http:// or https:// address with a host, without
    /// control characters, whitespace or embedded credentials (user:password@).
    /// </summary>
    public static bool IsWebUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        string text = value.Trim();
        if (text.Length > MaxUrlLength)
        {
            return false;
        }

        foreach (char c in text)
        {
            if (char.IsControl(c) || char.IsWhiteSpace(c))
            {
                return false;
            }
        }

        if (!Uri.TryCreate(text, UriKind.Absolute, out Uri? uri))
        {
            return false;
        }

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        if (string.IsNullOrEmpty(uri.Host) || !string.IsNullOrEmpty(uri.UserInfo))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Normalises user input into a canonical document address. Local paths and UNC paths
    /// become full paths; http/https URLs lose the fragment; file: URIs become paths.
    /// </summary>
    public static bool TryNormalize(string? raw, out string address, out string? error)
    {
        address = string.Empty;
        error = null;
        if (string.IsNullOrWhiteSpace(raw))
        {
            error = "empty address";
            return false;
        }

        string text = raw.Trim();
        foreach (char c in text)
        {
            if (char.IsControl(c))
            {
                error = "control character in address";
                return false;
            }
        }

        int colon = text.IndexOf(':');
        if (colon > 0)
        {
            bool driveLetter = colon == 1 && char.IsLetter(text[0]);
            if (!driveLetter)
            {
                int slash = text.IndexOfAny(['/', '\\']);
                if (slash < 0 || colon < slash)
                {
                    string scheme = text[..colon].ToLowerInvariant();
                    if (scheme is "http" or "https")
                    {
                        if (!IsWebUrl(text))
                        {
                            error = "invalid URL";
                            return false;
                        }

                        address = StripFragment(new Uri(text, UriKind.Absolute).AbsoluteUri);
                        return true;
                    }

                    if (scheme == "file")
                    {
                        if (!Uri.TryCreate(text, UriKind.Absolute, out Uri? fileUri)
                            || !TryFileUriToPath(fileUri, out string filePath))
                        {
                            error = "invalid file URI";
                            return false;
                        }

                        text = filePath;
                    }
                    else
                    {
                        error = $"unsupported URL scheme '{scheme}'";
                        return false;
                    }
                }
            }
        }

        if (PathGuard.IsDevicePath(text))
        {
            error = "device path";
            return false;
        }

        try
        {
            address = Path.GetFullPath(text);
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    public static DocumentSourceKind KindOf(string? address)
    {
        if (IsWebUrl(address))
        {
            return DocumentSourceKind.Web;
        }

        return PathGuard.IsNetworkPath(address) ? DocumentSourceKind.NetworkFile : DocumentSourceKind.LocalFile;
    }

    public static bool IsRemote(string? address) => KindOf(address) != DocumentSourceKind.LocalFile;

    /// <summary>File name for a local path or the last URL segment; safe for dialogs and titles.</summary>
    public static string DisplayName(string? address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return "untitled.md";
        }

        string value = address.Trim();
        if (IsWebUrl(value) && Uri.TryCreate(value, UriKind.Absolute, out Uri? uri))
        {
            string path = uri.AbsolutePath;
            int slash = path.LastIndexOf('/');
            string segment = slash >= 0 ? path[(slash + 1)..] : path;
            try
            {
                segment = Uri.UnescapeDataString(segment);
            }
            catch
            {
                // keep the raw segment when the escape sequence is malformed
            }

            segment = SanitizeFileName(segment);
            if (segment.Length > 0)
            {
                return segment;
            }

            string host = SanitizeFileName(uri.Host);
            return host.Length > 0 ? host : "untitled.md";
        }

        string name = Path.GetFileName(value);
        return name.Length > 0 ? name : value;
    }

    /// <summary>
    /// Converts a file: URI to a local or UNC path. localhost/empty host drive paths are local;
    /// a non-empty host other than localhost is an SMB share.
    /// </summary>
    public static bool TryFileUriToPath(Uri uri, out string path)
    {
        path = string.Empty;
        if (uri is null || !uri.IsFile)
        {
            return false;
        }

        if (string.IsNullOrEmpty(uri.Host) || uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
        {
            string local = uri.AbsolutePath;
            try
            {
                local = Uri.UnescapeDataString(local);
            }
            catch
            {
                return false;
            }

            if (local.Length >= 3 && local[0] == '/' && char.IsLetter(local[1]) && local[2] == ':')
            {
                local = local[1..];
            }

            if (local.Length == 0 || local.StartsWith('/') || local.StartsWith('\\'))
            {
                return false;
            }

            path = local;
            return true;
        }

        path = uri.LocalPath;
        return path.StartsWith(@"\\", StringComparison.Ordinal);
    }

    /// <summary>Directory of a local/UNC document, or the URL path directory (used as subtitle).</summary>
    public static string Location(string? address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return string.Empty;
        }

        string value = address.Trim();
        if (IsWebUrl(value) && Uri.TryCreate(value, UriKind.Absolute, out Uri? uri))
        {
            string path = uri.AbsolutePath;
            int slash = path.LastIndexOf('/');
            string dir = slash > 0 ? path[..slash] : string.Empty;
            string host = uri.Authority;
            return host + dir;
        }

        return Path.GetDirectoryName(value) ?? string.Empty;
    }

    /// <summary>
    /// Base for relative references: a directory for files and UNC paths, the document URL itself
    /// for web documents (so <see cref="Uri"/> can resolve relative references against it).
    /// </summary>
    public static string BaseDirectoryOrUrl(string? address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return Directory.GetCurrentDirectory();
        }

        string value = address.Trim();
        if (IsWebUrl(value))
        {
            return StripFragment(value);
        }

        return Path.GetDirectoryName(value) ?? Directory.GetCurrentDirectory();
    }

    /// <summary>Resolves a relative reference against an http(s) document URL.</summary>
    public static bool TryResolveWebReference(string baseUrl, string reference, out string resolved)
    {
        resolved = string.Empty;
        if (!IsWebUrl(baseUrl) || string.IsNullOrWhiteSpace(reference))
        {
            return false;
        }

        string raw = reference.Trim();
        foreach (char c in raw)
        {
            if (char.IsControl(c))
            {
                return false;
            }
        }

        if (!Uri.TryCreate(new Uri(baseUrl, UriKind.Absolute), raw, out Uri? uri))
        {
            return false;
        }

        string candidate = StripFragment(uri.AbsoluteUri);
        if (!IsWebUrl(candidate))
        {
            return false;
        }

        resolved = candidate;
        return true;
    }

    /// <summary>
    /// True when the host is loopback, link-local, a private/CGNAT range, multicast/reserved or a
    /// well-known local-only suffix. Used to keep automatic image loads from probing the local
    /// network on behalf of an untrusted document.
    /// </summary>
    private static string NormalizeHost(string? host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return string.Empty;
        }

        return host.Trim().TrimStart('[').TrimEnd(']').TrimEnd('.');
    }

    public static bool IsPrivateHost(string? host)
    {
        string value = NormalizeHost(host);
        if (value.Length == 0)
        {
            return true;
        }

        if (value.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || value.Equals("ip6-localhost", StringComparison.OrdinalIgnoreCase)
            || value.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase)
            || value.EndsWith(".local", StringComparison.OrdinalIgnoreCase)
            || value.EndsWith(".internal", StringComparison.OrdinalIgnoreCase)
            || value.EndsWith(".home.arpa", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!IPAddress.TryParse(value, out IPAddress? address))
        {
            return false;
        }

        return IsPrivateAddress(address);
    }

    /// <summary>
    /// Classification for a parsed address: loopback, private, CGNAT, link-local, multicast and
    /// reserved ranges are private; IPv4-mapped IPv6 addresses are mapped first.
    /// </summary>
    public static bool IsPrivateAddress(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            byte[] b = address.GetAddressBytes();
            return b[0] == 0
                || b[0] == 10
                || b[0] == 127
                || (b[0] == 100 && b[1] >= 64 && b[1] <= 127)
                || (b[0] == 169 && b[1] == 254)
                || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
                || (b[0] == 192 && b[1] == 168)
                || (b[0] == 192 && b[1] == 0 && b[2] == 0)
                || (b[0] == 192 && b[1] == 0 && b[2] == 2)
                || (b[0] == 198 && (b[1] == 18 || b[1] == 19))
                || (b[0] == 198 && b[1] == 51 && b[2] == 100)
                || (b[0] == 203 && b[1] == 0 && b[2] == 113)
                || b[0] >= 224;
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            byte[] v6 = address.GetAddressBytes();
            bool linkLocal = v6[0] == 0xFE && (v6[1] & 0xC0) == 0x80;
            bool siteLocal = v6[0] == 0xFE && (v6[1] & 0xC0) == 0xC0;
            bool uniqueLocal = (v6[0] & 0xFE) == 0xFC;
            if (linkLocal || siteLocal || uniqueLocal || v6[0] == 0xFF
                || address.Equals(IPAddress.IPv6Loopback) || address.Equals(IPAddress.IPv6Any))
            {
                return true;
            }

            bool zeroPrefix = true;
            for (int i = 0; i < 12; i++)
            {
                if (v6[i] != 0)
                {
                    zeroPrefix = false;
                    break;
                }
            }

            if (zeroPrefix)
            {
                // IPv4-compatible ::a.b.c.d addresses are interpreted as their embedded IPv4.
                return IsPrivateAddress(new IPAddress(v6[12..16]));
            }

            // NAT64 64:ff9b::/96 carries an IPv4 address in the last 32 bits.
            if (v6[0] == 0x00 && v6[1] == 0x64 && v6[2] == 0xFF && v6[3] == 0x9B)
            {
                bool natPrefix = true;
                for (int i = 4; i < 12; i++)
                {
                    if (v6[i] != 0)
                    {
                        natPrefix = false;
                        break;
                    }
                }

                if (natPrefix)
                {
                    return IsPrivateAddress(new IPAddress(v6[12..16]));
                }
            }

            return false;
        }

        return true;
    }

    /// <summary>
    /// Resolves a host name to addresses using a bounded, short-lived cache. Literal addresses
    /// (including IPv6 forms) are returned directly. Returns false on an empty or failed lookup.
    /// </summary>
    public static bool TryResolveHostAddresses(string? host, out IPAddress[] addresses, TimeSpan? timeout = null)
    {
        addresses = [];
        string value = NormalizeHost(host);
        if (value.Length == 0)
        {
            return false;
        }

        if (IPAddress.TryParse(value, out IPAddress? literal))
        {
            addresses = [literal];
            return true;
        }

        DateTime now = DateTime.UtcNow;
        if (ResolvedHosts.TryGetValue(value, out HostResolution cached) && cached.ExpiresUtc > now)
        {
            addresses = cached.Addresses;
            return true;
        }

        try
        {
            Task<IPAddress[]> lookup = Dns.GetHostAddressesAsync(value);
            TimeSpan wait = timeout ?? TimeSpan.FromSeconds(HostLookupTimeoutSeconds);
            if (!lookup.Wait(wait))
            {
                return false;
            }

            IPAddress[] resolved = lookup.Result;
            if (resolved.Length == 0)
            {
                return false;
            }

            if (ResolvedHosts.Count >= HostCacheMaxEntries)
            {
                ResolvedHosts.Clear();
            }

            ResolvedHosts[value] = new HostResolution(resolved, now.Add(HostCacheTtl));
            addresses = resolved;
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Test hook: forget cached host lookups.</summary>
    public static void ClearHostCache() => ResolvedHosts.Clear();

    /// <summary>
    /// True when a host name is private locally or resolves to any private address. Resolution
    /// failures fail closed (treated as private) so a name that cannot be verified is never
    /// assumed to be public.
    /// </summary>
    public static bool ResolvesToPrivateHost(string? host)
    {
        string value = NormalizeHost(host);
        if (value.Length == 0)
        {
            return true;
        }

        if (IsPrivateHost(value))
        {
            return true;
        }

        if (!TryResolveHostAddresses(value, out IPAddress[] addresses))
        {
            return true;
        }

        return addresses.Any(IsPrivateAddress);
    }

    /// <summary>Returns /server/share for a UNC path (forward or backslash form).</summary>
    public static bool TryGetUncShareRoot(string? path, out string shareRoot)
    {
        shareRoot = string.Empty;
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        string value = path.Trim().Replace('/', '\\');
        if (!value.StartsWith(@"\\", StringComparison.Ordinal))
        {
            return false;
        }

        string rest = value[2..];
        int first = rest.IndexOf('\\');
        if (first <= 0)
        {
            return false;
        }

        string server = rest[..first];
        string tail = rest[(first + 1)..];
        int second = tail.IndexOf('\\');
        string share = second >= 0 ? tail[..second] : tail;
        if (server.Length == 0 || share.Length == 0)
        {
            return false;
        }

        shareRoot = @"\\" + server + @"\" + share;
        return true;
    }

    /// <summary>Canonical string for a fetched response URL (fragment removed).</summary>
    public static string NormalizeWebUri(Uri uri) => StripFragment(uri.AbsoluteUri);

    /// <summary>Resolves a relative path against a local or UNC directory.</summary>
    public static bool TryResolveFileReference(string baseDirectory, string reference, out string fullPath, out string? error)
    {
        fullPath = string.Empty;
        error = null;
        string raw = reference.Trim();
        if (raw.Length == 0)
        {
            error = "empty path";
            return false;
        }

        if (PathGuard.IsDevicePath(raw))
        {
            error = "device path";
            return false;
        }

        try
        {
            fullPath = Path.GetFullPath(raw.Replace('/', Path.DirectorySeparatorChar), baseDirectory);
            if (PathGuard.IsDevicePath(fullPath))
            {
                error = "device path";
                fullPath = string.Empty;
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    private static string StripFragment(string url)
    {
        int hash = url.IndexOf('#');
        return hash >= 0 ? url[..hash] : url;
    }

    private static string SanitizeFileName(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        char[] invalid = Path.GetInvalidFileNameChars();
        var sb = new StringBuilder(value.Length);
        foreach (char c in value)
        {
            if (char.IsControl(c) || Array.IndexOf(invalid, c) >= 0)
            {
                sb.Append('_');
            }
            else
            {
                sb.Append(c);
            }
        }

        string clean = sb.ToString().Trim().TrimEnd('.');
        if (clean.Length > MaxFileNameLength)
        {
            clean = clean[..MaxFileNameLength].TrimEnd(' ', '.');
        }

        if (clean.Length == 0 || clean is "." or "..")
        {
            return string.Empty;
        }

        int dot = clean.IndexOf('.');
        string stem = dot >= 0 ? clean[..dot] : clean;
        if (ReservedDeviceNames.Contains(stem))
        {
            clean = "_" + clean;
        }

        return clean;
    }
}
