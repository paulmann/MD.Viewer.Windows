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
    /// <summary>True only for an absolute http:// or https:// address without control characters.</summary>
    public static bool IsWebUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        string text = value.Trim();
        foreach (char c in text)
        {
            if (char.IsControl(c) || char.IsWhiteSpace(c))
            {
                return false;
            }
        }

        return Uri.TryCreate(text, UriKind.Absolute, out Uri? uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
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
                        if (!Uri.TryCreate(text, UriKind.Absolute, out Uri? fileUri) || !fileUri.IsFile)
                        {
                            error = "invalid file URI";
                            return false;
                        }

                        text = fileUri.LocalPath;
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
            return segment.Length > 0 ? segment : (string.IsNullOrEmpty(uri.Host) ? "untitled.md" : uri.Host);
        }

        string name = Path.GetFileName(value);
        return name.Length > 0 ? name : value;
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

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        resolved = StripFragment(uri.AbsoluteUri);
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
        var chars = value.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            if (Array.IndexOf(invalid, chars[i]) >= 0)
            {
                chars[i] = '_';
            }
        }

        return new string(chars).Trim().TrimEnd('.');
    }
}
