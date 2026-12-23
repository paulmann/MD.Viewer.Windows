namespace MdViewer.App;

/// <summary>Limits and sanity checks applied before reading a document.</summary>
public static class FileGuard
{
    public const long MaxOpenFileBytes = 64L * 1024 * 1024;

    public static bool CanOpen(long length) => length >= 0 && length <= MaxOpenFileBytes;

    public static bool CanOpen(string path, long length) =>
        !MdViewer.Core.Text.PathGuard.IsNetworkPath(path) && CanOpen(length);

    public static bool LooksBinary(ReadOnlySpan<byte> head)
    {
        foreach (byte b in head)
        {
            if (b == 0)
            {
                return true;
            }
        }

        return false;
    }

    public static byte[] ReadHead(string path, int count = 4096)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        int size = (int)Math.Min(Math.Max(0, count), stream.Length);
        byte[] buffer = new byte[size];
        int read = 0;
        while (read < size)
        {
            int n = stream.Read(buffer, read, size - read);
            if (n <= 0)
            {
                break;
            }

            read += n;
        }

        return read == size ? buffer : buffer[..read];
    }
}
