using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MdViewer.App;

/// <summary>
/// W06: crash-safe drafts and a bounded snapshot history. Documents are keyed by the
/// SHA-256 of their normalized full path, so no file name leaks into the store and two
/// paths can never collide. Text longer than <see cref="MaxTextChars"/> is not saved.
/// </summary>
public sealed class AutosaveStore
{
    public const int MaxSnapshots = 20;
    public const int MaxTextChars = 2_000_000;

    private readonly System.Threading.Lock _gate = new();

    public AutosaveStore(string? directory = null)
    {
        Directory = directory ?? Path.Combine(AppSettings.SettingsDirectory, "autosave");
    }

    public string Directory { get; }

    public static string KeyFor(string path)
    {
        string normalized = Path.GetFullPath(path).TrimEnd('\\', '/').ToLowerInvariant();
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public bool Save(string path, string text)
    {
        if (string.IsNullOrWhiteSpace(path) || text is null || text.Length > MaxTextChars)
        {
            return false;
        }

        lock (_gate)
        {
            try
            {
                System.IO.Directory.CreateDirectory(Directory);
                string key = KeyFor(path);
                string payload = JsonSerializer.Serialize(new DraftRecord(path, text, DateTime.UtcNow.ToString("O")));
                string target = Path.Combine(Directory, key + ".json");
                string temp = target + ".tmp";
                File.WriteAllText(temp, payload, new UTF8Encoding(false));
                File.Move(temp, target, overwrite: true);

                // bounded history: keep the newest MaxSnapshots files for this key
                string[] snapshots = System.IO.Directory.GetFiles(Directory, key + ".*.snap")
                    .OrderBy(f => f, StringComparer.Ordinal)
                    .ToArray();
                string snapshotPath = Path.Combine(Directory, $"{key}.{DateTime.UtcNow.Ticks:D20}.snap");
                File.WriteAllText(snapshotPath, payload, new UTF8Encoding(false));
                string[] all = [.. System.IO.Directory.GetFiles(Directory, key + ".*.snap").OrderBy(f => f, StringComparer.Ordinal)];
                for (int i = 0; i < all.Length - MaxSnapshots; i++)
                {
                    try
                    {
                        File.Delete(all[i]);
                    }
                    catch { /* best effort */ }
                }

                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    public bool TryLoad(string path, out string text)
    {
        text = string.Empty;
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        lock (_gate)
        {
            try
            {
                string file = DraftPath(path);
                if (!File.Exists(file))
                {
                    return false;
                }

                DraftRecord? record = JsonSerializer.Deserialize<DraftRecord>(File.ReadAllText(file));
                if (record?.Text is null || record.Text.Length > MaxTextChars)
                {
                    return false;
                }

                text = record.Text;
                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    public void Delete(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        lock (_gate)
        {
            try
            {
                string key = KeyFor(path);
                string draft = Path.Combine(Directory, key + ".json");
                if (File.Exists(draft))
                {
                    File.Delete(draft);
                }

                foreach (string snapshot in System.IO.Directory.GetFiles(Directory, key + ".*.snap"))
                {
                    File.Delete(snapshot);
                }
            }
            catch
            {
                // best effort
            }
        }
    }

    public IReadOnlyList<string> Snapshots(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return [];
        }

        lock (_gate)
        {
            try
            {
                string key = KeyFor(path);
                if (!System.IO.Directory.Exists(Directory))
                {
                    return [];
                }

                return [
                    .. System.IO.Directory.GetFiles(Directory, key + ".*.snap")
                    .OrderByDescending(f => f, StringComparer.Ordinal)
                    .Select(Path.GetFileName)
                    .Where(n => n is not null)!,
                ];
            }
            catch
            {
                return [];
            }
        }
    }

    private string DraftPath(string path) => Path.Combine(Directory, KeyFor(path) + ".json");

    private sealed record DraftRecord(string Path, string Text, string SavedAt);
}
