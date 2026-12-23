namespace MdViewer.App;

/// <summary>Guards CLI and GUI output paths against accidental overwrites.</summary>
public static class OutputGuard
{
    public static int ValidateExport(string source, string output, bool force)
    {
        string src = Path.GetFullPath(source);
        string dst = Path.GetFullPath(output);
        if (string.Equals(src, dst, StringComparison.OrdinalIgnoreCase))
        {
            return 2;
        }

        return File.Exists(dst) && !force ? 3 : 0;
    }

    public static bool CanWrite(string path, bool force)
    {
        try
        {
            return force || !File.Exists(Path.GetFullPath(path));
        }
        catch
        {
            return false;
        }
    }
}
