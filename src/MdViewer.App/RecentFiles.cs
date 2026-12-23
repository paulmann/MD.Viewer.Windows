namespace MdViewer.App;

/// <summary>Recent-file list helpers: newest first, at most ten, missing paths hidden.</summary>
public static class RecentFiles
{
    public const int Max = 10;

    public static List<string> Visible(IEnumerable<string>? recent)
    {
        var result = new List<string>();
        if (recent is null)
        {
            return result;
        }

        foreach (string path in recent)
        {
            if (result.Count >= Max)
            {
                break;
            }

            if (string.IsNullOrWhiteSpace(path))
            {
                continue;
            }

            // Web URLs and SMB paths stay visible without probing: probing an offline share
            // while building a menu would stall the window, and opening reports the error.
            if (MdViewer.Core.Text.DocumentSource.IsWebUrl(path) || MdViewer.Core.Text.PathGuard.IsNetworkPath(path))
            {
                result.Add(path.Trim());
                continue;
            }

            try
            {
                if (File.Exists(path))
                {
                    result.Add(path);
                }
            }
            catch
            {
                // an unreachable path is treated like a missing one
            }
        }

        return result;
    }
}
