namespace MdViewer.Core.Text;

/// <summary>
/// Offline-path policy: a network path (UNC, forward-slash UNC, or a file URI
/// with a host) would make Windows open an SMB connection before any content is
/// shown, so the viewer refuses it before touching the file system.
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
