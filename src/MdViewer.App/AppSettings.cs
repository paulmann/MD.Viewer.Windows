using System.Drawing;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MdViewer.App;

/// <summary>Persisted preferences and session (one JSON file in %APPDATA%).</summary>
public sealed class AppSettings
{
    public string Theme { get; set; } = "auto";

    public string Mode { get; set; } = "render";

    public float Zoom { get; set; } = 1f;

    /// <summary>Rendered width: <c>full</c> (100 % of the pane), <c>75</c> or <c>50</c>.</summary>
    public string WidthMode { get; set; } = "full";

    /// <summary>Open files in a new window instead of a tab (tabs are the default).</summary>
    public bool OpenInNewWindow { get; set; }

    public float ReadingWidth { get; set; } = 720f;

    /// <summary>Pinned reading column width in dip chosen in the View menu; 0 = automatic (width mode).</summary>
    public float ColumnWidth { get; set; }

    /// <summary>Reader body text size in dip (12…28, default 16).</summary>
    public float ReadingFontSize { get; set; } = 16f;

    /// <summary>Reader line-height multiplier (1.2…2.4, default 1.62).</summary>
    public float ReadingLineHeight { get; set; } = 1.62f;

    /// <summary>Reader body font family; empty keeps the theme default.</summary>
    public string ReadingFont { get; set; } = string.Empty;

    /// <summary>User palette as JSON: {"Surface":"#rrggbb", ...} over the active theme.</summary>
    public string PaletteJson { get; set; } = string.Empty;

    /// <summary>Dim everything except the block in the middle of the viewport.</summary>
    public bool FocusMode { get; set; }

    public bool Serif { get; set; }

    public bool Outline { get; set; } = true;

    public bool LineNumbers { get; set; }

    public bool WrapCode { get; set; } = true;

    /// <summary>Long code blocks collapse to a preview with a "show all" bar.</summary>
    public bool CollapseCode { get; set; }

    public bool Numbering { get; set; }

    /// <summary>A single newline inside a paragraph starts a new line (MD.Viewer legacy).</summary>
    public bool LineBreaks { get; set; } = true;

    /// <summary>Dashes, ellipsis and (c)/(r)/(tm) become typographic symbols.</summary>
    public bool SmartPunctuation { get; set; }

    public bool EditorPreview { get; set; }

    /// <summary>Open files in the last used view mode instead of always Rendered.</summary>
    public bool RememberMode { get; set; }

    public bool Watch { get; set; } = true;

    public string Language { get; set; } = "auto";

    /// <summary>Markdown compatibility profile: full, commonmark, github or obsidian.</summary>
    public string MarkdownProfile { get; set; } = "full";

    /// <summary>Draft autosave interval in seconds (5..300, default 15).</summary>
    public int AutosaveSeconds { get; set; } = 15;

    /// <summary>Clamped autosave interval actually used by the timer.</summary>
    [JsonIgnore]
    public int EffectiveAutosaveSeconds => Math.Clamp(AutosaveSeconds, 5, 300);

    /// <summary>Empty means the system .md association; otherwise an executable path.</summary>
    public string ExternalEditor { get; set; } = string.Empty;

    public int WindowX { get; set; } = int.MinValue;

    public int WindowY { get; set; } = int.MinValue;

    public int WindowWidth { get; set; } = 1120;

    public int WindowHeight { get; set; } = 820;

    public bool Maximized { get; set; }

    public List<string> Recent { get; set; } = [];

    public List<string> Session { get; set; } = [];

    /// <summary>Non-empty session entries: local files, SMB paths and http/https URLs.</summary>
    public IReadOnlyList<string> SessionPaths() =>
        Session.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p.Trim()).ToList();

    /// <summary>Kept for older callers: session entries that are local paths.</summary>
    public IReadOnlyList<string> LocalSessionPaths() =>
        MdViewer.Core.Text.PathGuard.FilterLocal(Session);

    public string? LastFile { get; set; }

    [JsonIgnore]
    public string Directory { get; private set; } = string.Empty;

    [JsonIgnore]
    public string FilePath { get; private set; } = string.Empty;

    /// <summary>Test hook: keeps integration runs out of the real profile.</summary>
    public static string? DirectoryOverride { get; set; }

    /// <summary>Marker file next to mdview.exe that switches the portable mode on automatically.</summary>
    public const string PortableMarkerName = "mdview.portable";

    public static bool Portable { get; private set; }

    /// <summary>Where the settings actually come from (shown by <c>--diagnostics</c>).</summary>
    public static string SettingsSource { get; private set; } = "user profile";

    public static string PortableMarkerPath => Path.Combine(AppContext.BaseDirectory, PortableMarkerName);

    /// <summary>
    /// <c>--portable</c> or a marker file beside the executable keeps settings.json next to the exe.
    /// Never touches the user profile in that case.
    /// </summary>
    public static void ConfigurePortable(bool force)
    {
        Portable = false;
        DirectoryOverride = null;
        SettingsSource = "user profile";
        if (force)
        {
            Portable = true;
            DirectoryOverride = AppContext.BaseDirectory;
            SettingsSource = "portable (--portable)";
        }
        else if (File.Exists(PortableMarkerPath))
        {
            Portable = true;
            DirectoryOverride = AppContext.BaseDirectory;
            SettingsSource = "portable (marker)";
        }
    }

    public static string SettingsDirectory
    {
        get
        {
            if (!string.IsNullOrEmpty(DirectoryOverride))
            {
                return DirectoryOverride;
            }

            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrEmpty(appData))
            {
                appData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "Roaming");
            }

            return Path.Combine(appData, "MD.Viewer");
        }
    }

    public static AppSettings Load()
    {
        string directory = SettingsDirectory;
        string path = Path.Combine(directory, "settings.json");
        var settings = new AppSettings { Directory = directory, FilePath = path };

        try
        {
            if (File.Exists(path) && new FileInfo(path).Length <= 1024 * 1024)
            {
                string json = File.ReadAllText(path);
                AppSettings? loaded = JsonSerializer.Deserialize<AppSettings>(json, SerializerOptions);
                if (loaded is not null)
                {
                    loaded.Directory = directory;
                    loaded.FilePath = path;
                    return loaded;
                }
            }
        }
        catch
        {
            // a broken settings file must never stop the viewer from starting
        }

        return settings;
    }

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public void Save()
    {
        string temp = FilePath + ".tmp";
        try
        {
            System.IO.Directory.CreateDirectory(Directory);
            string json = JsonSerializer.Serialize(this, SerializerOptions);
            File.WriteAllText(temp, json, new System.Text.UTF8Encoding(false));
            File.Move(temp, FilePath, overwrite: true);
        }
        catch
        {
            // ignore: preferences are a convenience, not a requirement
        }
        finally
        {
            try
            {
                if (File.Exists(temp))
                {
                    File.Delete(temp);
                }
            }
            catch
            {
                // best-effort temp cleanup
            }
        }
    }

    public void AddRecent(string path)
    {
        Recent.RemoveAll(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase));
        Recent.Insert(0, path);
        while (Recent.Count > RecentFiles.Max)
        {
            Recent.RemoveAt(Recent.Count - 1);
        }

        LastFile = path;
    }

    public void Reset()
    {
        Theme = "auto";
        Language = "auto";
        MarkdownProfile = "full";
        AutosaveSeconds = 15;
        Mode = "render";
        Zoom = 1f;
        WidthMode = "full";
        OpenInNewWindow = false;
        ReadingWidth = 720f;
        ColumnWidth = 0f;
        ReadingFontSize = 16f;
        ReadingLineHeight = 1.62f;
        ReadingFont = string.Empty;
        PaletteJson = string.Empty;
        FocusMode = false;
        Serif = false;
        Outline = true;
        LineNumbers = false;
        WrapCode = true;
        CollapseCode = false;
        Numbering = false;
        LineBreaks = true;
        SmartPunctuation = false;
        EditorPreview = false;
        RememberMode = false;
        Watch = true;
        ExternalEditor = string.Empty;
        Recent.Clear();
        Session.Clear();
        LastFile = null;
        WindowWidth = 1120;
        WindowHeight = 820;
        WindowX = int.MinValue;
        WindowY = int.MinValue;
        Maximized = false;
    }
}




