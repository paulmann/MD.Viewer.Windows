using MdViewer.Core.Text;

namespace MdViewer.App;

/// <summary>
/// What a document link is allowed to do. Web schemes are restricted to the
/// four the viewer opens; local and SMB (UNC) targets are resolved against the
/// document folder, executables are never launched, device paths are refused,
/// and anything outside the document folder or not on the readable list asks
/// the user first.
/// </summary>
public static class LinkPolicy
{
    private static readonly HashSet<string> ExecutableExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".bat", ".cmd", ".com", ".scr", ".pif", ".hta", ".js", ".jse", ".vbs", ".vbe",
        ".wsf", ".wsh", ".ps1", ".psd1", ".msi", ".msp", ".mst", ".chm", ".jar", ".lnk", ".url",
        ".appx", ".msix", ".appxbundle", ".diagcab", ".gadget",
        // The wider 2.5 block list stays in force for backwards compatibility.
        ".psm1", ".reg", ".cpl", ".dll", ".msc", ".application", ".scf", ".inf", ".appref-ms",
        ".xbap", ".deploy", ".vsto", ".py", ".rb", ".pl", ".sh",
    };

    private static readonly HashSet<string> DocumentExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".md", ".markdown", ".mdown", ".txt",
    };

    private static readonly HashSet<string> OpenableExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".md", ".markdown", ".mdown", ".txt", ".png", ".jpg", ".jpeg", ".gif", ".webp", ".pdf",
    };

    public static bool IsAllowedWebUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        string value = url.Trim();
        foreach (char c in value)
        {
            if (char.IsControl(c) || char.IsWhiteSpace(c))
            {
                return false;
            }
        }

        if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            // No embedded credentials, empty hosts or over-long URLs.
            return DocumentSource.IsWebUrl(value);
        }

        return value.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("ftp://", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsDocumentExtension(string? path) =>
        DocumentExtensions.Contains(Path.GetExtension(path ?? string.Empty));

    public static bool IsExecutableExtension(string? path) =>
        ExecutableExtensions.Contains(Path.GetExtension(path ?? string.Empty));

    /// <summary>Kept as the old name; every dangerous extension is an executable one.</summary>
    public static bool IsDangerousExtension(string? path) => IsExecutableExtension(path);

    /// <summary>Types that may open via the viewer or the system association without a prompt.</summary>
    public static bool IsOpenableDocument(string? path) =>
        OpenableExtensions.Contains(Path.GetExtension(path ?? string.Empty));

    public static bool IsInsideDirectory(string fullPath, string baseDirectory)
    {
        if (string.IsNullOrWhiteSpace(baseDirectory))
        {
            return false;
        }

        try
        {
            string dir = Path.GetFullPath(baseDirectory);
            if (!dir.EndsWith(Path.DirectorySeparatorChar))
            {
                dir += Path.DirectorySeparatorChar;
            }

            string file = Path.GetFullPath(fullPath);
            return file.StartsWith(dir, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>True when a link target is outside the document folder or not on the readable list.</summary>
    public static bool RequiresConfirmation(string fullPath, string baseDirectory) =>
        !IsInsideDirectory(fullPath, baseDirectory) || !IsOpenableDocument(fullPath);

    /// <summary>
    /// Resolves a non-web link against the document directory (or UNC share directory).
    /// Returns false and a reason when the target is a device path or cannot be parsed.
    /// </summary>
    public static bool TryResolveLocal(string? url, string baseDirectory, out string fullPath, out string? reason)
    {
        fullPath = string.Empty;
        reason = null;
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        string raw = url.Trim();
        if (PathGuard.IsDevicePath(raw))
        {
            reason = "device path";
            return false;
        }

        if (raw.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        {
            if (Uri.TryCreate(raw, UriKind.Absolute, out Uri? uri) && uri.IsFile)
            {
                if (!DocumentSource.TryFileUriToPath(uri, out raw))
                {
                    reason = "file URI";
                    return false;
                }
            }
            else
            {
                string rest = raw[5..];
                if (rest.Length >= 3 && char.IsLetter(rest[0]) && rest[1] == ':' && (rest[2] == '/' || rest[2] == '\\'))
                {
                    raw = rest;
                }
                else
                {
                    reason = "file URI";
                    return false;
                }
            }
        }

        if (PathGuard.IsDevicePath(raw))
        {
            reason = "device path";
            return false;
        }

        try
        {
            fullPath = Path.GetFullPath(raw.Replace('/', Path.DirectorySeparatorChar), baseDirectory);
        }
        catch (Exception)
        {
            return false;
        }

        if (PathGuard.IsDevicePath(fullPath))
        {
            reason = "device path";
            fullPath = string.Empty;
            return false;
        }

        return true;
    }
}
