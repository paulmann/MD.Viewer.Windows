using MdViewer.Core.Text;

namespace MdViewer.App;

/// <summary>
/// What a document link is allowed to do. Web schemes are restricted to the
/// four the viewer opens; local and SMB (UNC) targets are resolved against the
/// document folder, executables are never launched, device paths are refused,
/// and anything outside the document folder or not on the readable list asks
/// the user first. Unknown file types are never handed to ShellExecute: only
/// the explicit image/PDF allowlist may be opened with the system association.
/// </summary>
public static class LinkPolicy
{
    private static readonly HashSet<string> ExecutableExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".bat", ".cmd", ".com", ".scr", ".pif", ".hta", ".js", ".jse", ".vbs", ".vbe",
        ".wsf", ".wsh", ".ps1", ".psd1", ".msi", ".msp", ".mst", ".chm", ".jar", ".lnk", ".url",
        ".appx", ".msix", ".msixbundle", ".appxbundle", ".appinstaller", ".diagcab", ".gadget",
        ".search-ms", ".settingcontent-ms", ".website", ".library-ms", ".contact", ".diagpkg",

        // The wider 2.5 block list stays in force for backwards compatibility.
        ".psm1", ".reg", ".cpl", ".dll", ".msc", ".application", ".scf", ".inf", ".appref-ms",
        ".xbap", ".deploy", ".vsto", ".py", ".rb", ".pl", ".sh",
    };

    private static readonly HashSet<string> DocumentExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".md", ".markdown", ".mdown", ".txt", ".csv", ".tsv", ".ipynb", ".rst", ".adoc", ".asciidoc", ".tex", ".latex", ".rmd", ".qmd",
    };

    /// <summary>Types that may open via the viewer or the system association without a prompt.</summary>
    private static readonly HashSet<string> OpenableExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".md", ".markdown", ".mdown", ".txt", ".csv", ".tsv", ".ipynb", ".rst", ".adoc", ".asciidoc", ".tex", ".latex", ".rmd", ".qmd", ".png", ".jpg", ".jpeg", ".gif", ".webp", ".pdf",
    };

    /// <summary>
    /// Allowlist for ShellExecute: only images and PDF ever reach the system default
    /// application directly. Documents are opened by the viewer itself; every other type
    /// (scripts, installers, .search-ms, .settingcontent-ms, .msixbundle, HTML, …) is only
    /// revealed in Explorer.
    /// </summary>
    private static readonly HashSet<string> ShellOpenExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".gif", ".webp", ".pdf",
    };

    public static bool IsAllowedWebUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        string value = url.Trim();
        if (value.Length > DocumentSource.MaxUrlLength)
        {
            return false;
        }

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

    /// <summary>True only for the image/PDF allowlist that may be passed to ShellExecute.</summary>
    public static bool IsShellOpenAllowed(string? path) =>
        ShellOpenExtensions.Contains(Path.GetExtension(path ?? string.Empty));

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
    /// True when the resolved target of a link passes the network policy: a local document must
    /// never open a UNC/file-share target, and an SMB document may only link to its own share
    /// (never to another server or share, which would trigger NTLM authentication there).
    /// </summary>
    public static bool IsNetworkLinkAllowed(string? documentPath, string? candidate, out string? reason)
    {
        reason = null;
        if (string.IsNullOrWhiteSpace(candidate))
        {
            reason = "empty target";
            return false;
        }

        if (!PathGuard.IsNetworkPath(candidate))
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(documentPath) || !PathGuard.IsNetworkPath(documentPath))
        {
            reason = "network links are disabled from local documents";
            return false;
        }

        if (!DocumentSource.TryGetUncShareRoot(documentPath, out string documentShare)
            || !DocumentSource.TryGetUncShareRoot(candidate, out string targetShare)
            || !string.Equals(documentShare, targetShare, StringComparison.OrdinalIgnoreCase))
        {
            reason = "network links to another share are blocked";
            return false;
        }

        return true;
    }

    /// <summary>
    /// Resolves a non-web link against the document directory (or UNC share directory).
    /// Returns false and a reason when the target is a device path or cannot be parsed.
    /// </summary>
    public static bool TryResolveLocal(string? url, string baseDirectory, out string fullPath, out string? reason) =>
        TryResolveLocal(url, baseDirectory, out fullPath, out reason, out _);

    /// <summary>
    /// Same as <see cref="TryResolveLocal(string?, string, out string, out string?)"/> and also
    /// reports whether the target is a network (UNC/SMB) path. Callers must not probe such a
    /// path (File.Exists or any other I/O) before an explicit user confirmation.
    /// </summary>
    public static bool TryResolveLocal(
        string? url,
        string baseDirectory,
        out string fullPath,
        out string? reason,
        out bool isNetwork)
    {
        fullPath = string.Empty;
        reason = null;
        isNetwork = false;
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

        if (PathGuard.IsNetworkPath(raw))
        {
            isNetwork = true;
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

        if (PathGuard.IsNetworkPath(raw))
        {
            isNetwork = true;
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

        if (PathGuard.IsNetworkPath(fullPath))
        {
            isNetwork = true;
        }

        return true;
    }
}
