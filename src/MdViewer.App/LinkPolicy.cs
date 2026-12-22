namespace MdViewer.App;

/// <summary>
/// What a document link is allowed to do. Web schemes are restricted to the
/// three the viewer has always opened; local targets are resolved against the
/// document folder, UNC paths are refused (the app is offline), executables are
/// blocked, and any other file requires the user's confirmation before the shell
/// receives it.
/// </summary>
public static class LinkPolicy
{
    private static readonly HashSet<string> DangerousExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".com", ".bat", ".cmd", ".ps1", ".psm1", ".psd1", ".vbs", ".vbe", ".js", ".jse",
        ".wsf", ".wsh", ".msi", ".msp", ".scr", ".lnk", ".url", ".reg", ".hta", ".cpl", ".dll",
        ".pif", ".msc", ".gadget", ".application", ".jar", ".chm", ".scf", ".inf", ".appref-ms",
        ".xbap", ".deploy", ".vsto", ".py", ".rb", ".pl", ".sh",
    };

    private static readonly HashSet<string> DocumentExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".md", ".markdown", ".mdown", ".txt",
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

        return value.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsDocumentExtension(string path) =>
        DocumentExtensions.Contains(Path.GetExtension(path));

    public static bool IsDangerousExtension(string path) =>
        DangerousExtensions.Contains(Path.GetExtension(path));

    /// <summary>
    /// Resolves a non-web link against the document directory. Returns false and
    /// a reason when the target is a network/device path or cannot be parsed.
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
        if (raw.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        {
            string rest = raw[5..];
            if (rest.Length >= 2 && char.IsLetter(rest[0]) && rest[1] == ':')
            {
                raw = rest;
            }
            else if (rest.StartsWith("//", StringComparison.Ordinal))
            {
                if (!Uri.TryCreate(raw, UriKind.Absolute, out Uri? uri) || !uri.IsFile)
                {
                    reason = "file URI";
                    return false;
                }

                if (uri.IsUnc)
                {
                    reason = "network path";
                    return false;
                }

                raw = uri.LocalPath;
            }
            else
            {
                raw = rest.TrimStart('/');
            }
        }

        if (raw.StartsWith(@"\\", StringComparison.Ordinal) || raw.StartsWith("//", StringComparison.Ordinal))
        {
            reason = "network path";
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

        if (fullPath.StartsWith(@"\\", StringComparison.Ordinal))
        {
            reason = "network path";
            fullPath = string.Empty;
            return false;
        }

        return true;
    }
}
