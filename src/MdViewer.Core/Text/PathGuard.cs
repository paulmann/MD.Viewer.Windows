namespace MdViewer.Core.Text;

/// <summary>
/// Path classification helpers. Network paths (UNC, forward-slash UNC, or a file URI with a
/// host) are detected so callers can apply their policy: documents opened from an SMB share
/// may resolve relative images/links, while a local document never triggers an SMB probe just
/// by being rendered. Device namespaces (\\.\ and \\?\) are always refused.
/// </summary>
public static class PathGuard
{
    public static bool IsNetworkPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        string value = path.Trim();
        if (IsDevicePath(value))
        {
            return false;
        }

        if (value.StartsWith(@"\\", StringComparison.Ordinal) || value.StartsWith("//", StringComparison.Ordinal))
        {
            return true;
        }

        if (Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) && uri.IsFile && uri.IsUnc)
        {
            return true;
        }

        return value.Replace('/', Path.DirectorySeparatorChar).StartsWith(@"\\", StringComparison.Ordinal);
    }

    /// <summary>True for the \\.\ and \\?\ device namespaces (pipes, physical drives, long-path escape).</summary>
    public static bool IsDevicePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        string value = path.Trim().Replace('/', '\\');
        return value.StartsWith(@"\\.\", StringComparison.Ordinal)
            || value.StartsWith(@"\\?\", StringComparison.Ordinal);
    }

    public static bool IsLocalPath(string? path) => !IsNetworkPath(path);

    public static List<string> FilterLocal(IEnumerable<string>? paths)
    {
        var result = new List<string>();
        if (paths is null)
        {
            return result;
        }

        foreach (string path in paths)
        {
            if (!IsNetworkPath(path))
            {
                result.Add(path);
            }
        }

        return result;
    }
}
