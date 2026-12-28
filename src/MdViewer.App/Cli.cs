using System.Drawing;
using System.Globalization;

namespace MdViewer.App;

public enum ViewMode
{
    Rendered,
    Source,
    Editor,
}

public enum ThemeMode
{
    Auto,
    Light,
    Dark,
}

/// <summary>Everything the command line can say, parsed once at start-up.</summary>
public sealed class LaunchOptions
{
    public string? FilePath { get; set; }

    public List<string> ExtraFiles { get; } = [];

    public ViewMode? Mode { get; set; }

    public ThemeMode? Theme { get; set; }

    public float? Zoom { get; set; }

    public float? ReadingWidth { get; set; }

    public bool? ToggleOutline { get; set; }

    public bool? LineNumbers { get; set; }

    public bool? WrapCode { get; set; }

    public bool? CollapseCode { get; set; }

    public float? ReadingFontSize { get; set; }

    public float? ReadingLineHeight { get; set; }

    public string? ReadingFont { get; set; }

    public string? PaletteJson { get; set; }

    public bool? FocusMode { get; set; }

    public bool? Serif { get; set; }

    public bool? Numbering { get; set; }

    public int? Line { get; set; }

    public string? Anchor { get; set; }

    public bool Maximized { get; set; }

    public bool FullScreen { get; set; }

    public bool Print { get; set; }

    public bool Watch { get; set; }

    public string? ExportFormat { get; set; }

    public string? ExportPath { get; set; }

    /// <summary>W12: run the offline link checker on FilePath and exit.</summary>
    public bool CheckLinks { get; set; }

    /// <summary>Output scale for HTML/PNG/PDF/EPUB/SVG exports (0.5…4).</summary>
    public float? ExportScale { get; set; }

    /// <summary>Paper preset for PDF export: <c>a4</c> or <c>letter</c>.</summary>
    public string? Paper { get; set; }

    public bool ReadOnlySource { get; set; }

    /// <summary>Markdown compatibility profile: full, commonmark, github or obsidian.</summary>
    public string? Profile { get; set; }

    public string? Language { get; set; }

    public bool NoSession { get; set; }

    /// <summary>Keep settings and session next to mdview.exe (also enabled by the marker file).</summary>
    public bool Portable { get; set; }

    /// <summary>Overwrite an existing output file (export, screenshots, icon/dialog captures).</summary>
    public bool Force { get; set; }

    /// <summary>Let headless exports fetch external http/https images (off by default).</summary>
    public bool AllowRemoteImages { get; set; }

    public bool ResetSettings { get; set; }

    public bool Help { get; set; }

    public bool Version { get; set; }

    public bool Diagnostics { get; set; }

    /// <summary>Path for a headless window screenshot (development / CI).</summary>
    public string? ScreenshotPath { get; set; }

    /// <summary>Print the live control tree and geometry (development).</summary>
    public bool UiDump { get; set; }

    /// <summary>Development: capture the About dialog and exit.</summary>
    public string? AboutShot { get; set; }

    /// <summary>Development: capture the Settings dialog and exit.</summary>
    public string? PrefsShot { get; set; }

    /// <summary>Development: capture the print preview dialog and exit.</summary>
    public string? PreviewShot { get; set; }

    /// <summary>Development: write the application .ico and exit.</summary>
    public string? SaveIcon { get; set; }

    /// <summary>Development: scroll the rendered view by N pixels before a screenshot.</summary>
    public float? ScrollPixels { get; set; }

    /// <summary>Development: press the theme button N times before a screenshot.</summary>
    public int? ThemeClicks { get; set; }

    /// <summary>Development: press the width button N times before a screenshot.</summary>
    public int? WidthClicks { get; set; }

    /// <summary>Development: show the File menu, print its geometry and exit.</summary>
    public bool MenuDump { get; set; }

    /// <summary>Window position in screen coordinates (used when a tab is dragged to another screen).</summary>
    public Point? Position { get; set; }

    public int ScreenshotDelay { get; set; } = 700;

    public List<string> Errors { get; } = [];

    public static LaunchOptions Parse(string[] args)
    {
        var options = new LaunchOptions();
        int i = 0;

        while (i < args.Length)
        {
            string arg = args[i];
            string? NextValue()
            {
                if (i + 1 >= args.Length)
                {
                    options.Errors.Add($"missing value for {arg}");
                    return null;
                }

                i++;
                return args[i];
            }

            switch (arg.ToLowerInvariant())
            {
                case "-h" or "--help" or "-?" or "/?":
                    options.Help = true;
                    break;

                case "--version" or "-v":
                    options.Version = true;
                    break;

                case "--mode" or "--view" or "-m":
                    {
                        string? value = NextValue();
                        if (value is null)
                        {
                            break;
                        }

                        switch (value.ToLowerInvariant())
                        {
                            case "render" or "rendered" or "view" or "preview":
                                options.Mode = ViewMode.Rendered;
                                break;
                            case "source" or "raw" or "text" or "md":
                                options.Mode = ViewMode.Source;
                                break;
                            case "edit" or "editor" or "write":
                                options.Mode = ViewMode.Editor;
                                break;
                            default:
                                options.Errors.Add($"unknown mode '{value}' (render | source | editor)");
                                break;
                        }

                        break;
                    }

                case "--theme" or "-t":
                    {
                        string? value = NextValue();
                        if (value is null)
                        {
                            break;
                        }

                        switch (value.ToLowerInvariant())
                        {
                            case "light" or "day" or "светлая":
                                options.Theme = ThemeMode.Light;
                                break;
                            case "dark" or "night" or "тёмная" or "темная":
                                options.Theme = ThemeMode.Dark;
                                break;
                            case "auto" or "system" or "авто":
                                options.Theme = ThemeMode.Auto;
                                break;
                            default:
                                options.Errors.Add($"unknown theme '{value}' (light | dark | auto)");
                                break;
                        }

                        break;
                    }

                case "--zoom" or "-z":
                    {
                        string? value = NextValue();
                        if (value is null)
                        {
                            break;
                        }

                        options.Zoom = ParseZoom(value, options);
                        break;
                    }

                case "--width" or "-w":
                    {
                        string? value = NextValue();
                        if (value is null)
                        {
                            break;
                        }

                        if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float width) && width is >= 380 and <= 2400)
                        {
                            options.ReadingWidth = width;
                        }
                        else
                        {
                            options.Errors.Add($"bad width '{value}' (380..2400)");
                        }

                        break;
                    }

                case "--line" or "-l":
                    {
                        string? value = NextValue();
                        if (value is not null && int.TryParse(value, out int line) && line > 0)
                        {
                            options.Line = line;
                        }
                        else
                        {
                            options.Errors.Add($"bad line number '{value}'");
                        }

                        break;
                    }

                case "--anchor" or "-a":
                    options.Anchor = NextValue();
                    break;

                case "--toc" or "--outline" or "--sidebar":
                    options.ToggleOutline = true;
                    break;

                case "--no-toc" or "--no-outline" or "--no-sidebar":
                    options.ToggleOutline = false;
                    break;

                case "--line-numbers":
                    options.LineNumbers = true;
                    break;

                case "--no-line-numbers":
                    options.LineNumbers = false;
                    break;

                case "--wrap":
                    options.WrapCode = true;
                    break;

                case "--no-wrap":
                    options.WrapCode = false;
                    break;

                case "--collapse-code":
                    options.CollapseCode = true;
                    break;

                case "--no-collapse-code":
                    options.CollapseCode = false;
                    break;

                case "--font-size":
                    {
                        string? value = NextValue();
                        if (value is not null && float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float size) && size is >= 12 and <= 28)
                        {
                            options.ReadingFontSize = size;
                        }
                        else
                        {
                            options.Errors.Add($"bad font size '{value}' (12..28)");
                        }

                        break;
                    }

                case "--line-height":
                    {
                        string? value = NextValue();
                        if (value is not null && float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float height) && height is >= 1.2f and <= 2.4f)
                        {
                            options.ReadingLineHeight = height;
                        }
                        else
                        {
                            options.Errors.Add($"bad line height '{value}' (1.2..2.4)");
                        }

                        break;
                    }

                case "--reading-font":
                    options.ReadingFont = NextValue() ?? string.Empty;
                    break;

                case "--palette":
                    options.PaletteJson = NextValue() ?? string.Empty;
                    break;

                case "--focus":
                    options.FocusMode = true;
                    break;

                case "--no-focus":
                    options.FocusMode = false;
                    break;

                case "--serif":
                    options.Serif = true;
                    break;

                case "--sans":
                    options.Serif = false;
                    break;

                case "--numbering":
                    options.Numbering = true;
                    break;

                case "--no-numbering":
                    options.Numbering = false;
                    break;

                case "--maximized" or "--max":
                    options.Maximized = true;
                    break;

                case "--fullscreen":
                    options.FullScreen = true;
                    break;

                case "--print" or "-p":
                    options.Print = true;
                    break;

                case "--watch":
                    options.Watch = true;
                    break;

                case "--no-watch":
                    options.Watch = false;
                    break;

                case "--export" or "-e":
                    options.ExportFormat = NextValue()?.ToLowerInvariant();
                    break;

                case "--out" or "-o":
                    options.ExportPath = NextValue();
                    break;

                case "--export-scale":
                    {
                        string? value = NextValue();
                        if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float scale) && scale is >= 0.5f and <= 4f)
                        {
                            options.ExportScale = scale;
                        }
                        else
                        {
                            options.Errors.Add($"bad export scale '{value}' (0.5..4)");
                        }

                        break;
                    }

                case "--paper":
                    {
                        string? value = NextValue()?.ToLowerInvariant();
                        if (value is "a4" or "letter")
                        {
                            options.Paper = value;
                        }
                        else
                        {
                            options.Errors.Add($"bad paper '{value}' (a4 | letter)");
                        }

                        break;
                    }

                case "--read-only":
                    options.ReadOnlySource = true;
                    break;

                case "--check-links":
                    options.CheckLinks = true;
                    break;

                case "--profile":
                    {
                        string? profile = NextValue();
                        if (profile is not null && MdViewer.Core.Markdown.MarkdownProfiles.IsKnown(profile))
                        {
                            options.Profile = MdViewer.Core.Markdown.MarkdownProfiles.Normalize(profile);
                        }
                        else
                        {
                            options.Errors.Add($"bad profile '{profile}' (full | commonmark | github | obsidian)");
                        }

                        break;
                    }

                case "--lang":
                    {
                        string? language = NextValue();
                        if (language is not null && !L.IsSupportedLanguage(language))
                        {
                            options.Errors.Add($"bad language '{language}'");
                        }
                        else if (language is not null)
                        {
                            options.Language = language;
                        }

                        break;
                    }

                case "--no-session":
                    options.NoSession = true;
                    break;

                case "--portable":
                    options.Portable = true;
                    break;

                case "--force":
                    options.Force = true;
                    break;

                case "--allow-remote-images":
                    options.AllowRemoteImages = true;
                    break;

                case "--reset-settings":
                    options.ResetSettings = true;
                    break;

                case "--diagnostics" or "--info":
                    options.Diagnostics = true;
                    break;

                case "--ui-dump":
                    options.UiDump = true;
                    break;

                case "--theme-clicks":
                    if (int.TryParse(NextValue(), out int themeClicks) && themeClicks is >= 0 and <= 1000)
                    {
                        options.ThemeClicks = themeClicks;
                    }

                    break;

                case "--width-clicks":
                    if (int.TryParse(NextValue(), out int widthClicks) && widthClicks is >= 0 and <= 1000)
                    {
                        options.WidthClicks = widthClicks;
                    }

                    break;

                case "--menu-dump":
                    options.MenuDump = true;
                    break;

                case "--position":
                    {
                        string[] parts = (NextValue() ?? string.Empty).Split(',');
                        if (parts.Length == 2
                            && int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int px)
                            && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int py))
                        {
                            options.Position = new Point(px, py);
                        }

                        break;
                    }

                case "--scroll":
                    if (float.TryParse(NextValue(), NumberStyles.Float, CultureInfo.InvariantCulture, out float scrollPixels) && float.IsFinite(scrollPixels))
                    {
                        options.ScrollPixels = scrollPixels;
                    }

                    break;

                case "--save-icon":
                    options.SaveIcon = NextValue();
                    break;

                case "--about-shot":
                    options.AboutShot = NextValue();
                    break;

                case "--prefs-shot":
                    options.PrefsShot = NextValue();
                    break;

                case "--print-preview-shot":
                    options.PreviewShot = NextValue();
                    break;

                case "--screenshot":
                    options.ScreenshotPath = NextValue();
                    break;

                case "--screenshot-delay":
                    if (int.TryParse(NextValue(), out int delay) && delay is >= 0 and <= 60000)
                    {
                        options.ScreenshotDelay = delay;
                    }

                    break;

                default:
                    if (arg.StartsWith('-'))
                    {
                        options.Errors.Add($"unknown option '{arg}'");
                    }
                    else if (options.FilePath is null)
                    {
                        options.FilePath = arg;
                    }
                    else
                    {
                        options.ExtraFiles.Add(arg);
                    }

                    break;
            }

            i++;
        }

        return options;
    }

    public static string HelpText()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("MD Viewer — a native Markdown viewer and editor for Windows");
        sb.AppendLine();
        sb.AppendLine("USAGE");
        sb.AppendLine("  mdview [file.md | http(s)://… | \\\\server\\share\\file.md] [options]");
        sb.AppendLine();
        sb.AppendLine("SOURCES");
        sb.AppendLine("  local files, SMB/UNC paths and http/https URLs are accepted as the first argument");
        sb.AppendLine("  Ctrl+L opens an http/https URL from the window; --export accepts them too");
        sb.AppendLine();
        sb.AppendLine("APPEARANCE");
        sb.AppendLine("  --mode <render|source|editor>  start in a specific view mode");
        sb.AppendLine("  --theme <light|dark|auto>      colour theme (auto follows Windows)");
        sb.AppendLine("  --zoom <1.25|125%|+10%>        zoom factor");
        sb.AppendLine("  --width <px>                   reading column width (380..2400)");
        sb.AppendLine("  --serif | --sans               reading font family");
        sb.AppendLine("  --numbering                    number the headings");
        sb.AppendLine("  --toc | --no-toc               show or hide the outline sidebar");
        sb.AppendLine("  --line-numbers                 line numbers in source/editor");
        sb.AppendLine("  --wrap | --no-wrap             wrap long code lines");
        sb.AppendLine("  --collapse-code | --no-collapse-code");
        sb.AppendLine("                                 collapse long code blocks to a preview");
        sb.AppendLine("  --font-size N                   reading text size 12..28 dip (default 16)");
        sb.AppendLine("  --line-height X                 line-height multiplier 1.2..2.4 (default 1.62)");
        sb.AppendLine("  --reading-font NAME             body font family (empty = theme default)");
        sb.AppendLine("  --palette JSON                  palette overrides, e.g. {\"Surface\":\"#fdf6e3\"}");
        sb.AppendLine("  --focus | --no-focus            focus mode: dim blocks outside the viewport centre");
        sb.AppendLine("  --maximized | --fullscreen     window state");
        sb.AppendLine();
        sb.AppendLine("NAVIGATION");
        sb.AppendLine("  --line <n>                     jump to line n");
        sb.AppendLine("  --anchor <id>                  jump to a heading anchor");
        sb.AppendLine();
        sb.AppendLine("OUTPUT");
        sb.AppendLine("  --export <html|text|png|pdf|epub|svg|docx|md> export instead of showing a window");
        sb.AppendLine("  --out <file>                   export target (default: next to the source)");
        sb.AppendLine("  --export-scale <0.5..4>        output scale (PNG/PDF/HTML/EPUB/SVG)");
        sb.AppendLine("  --paper <a4|letter>            PDF paper preset (default: a4)");
        sb.AppendLine("  --force                        overwrite an existing output file");
        sb.AppendLine("  --allow-remote-images          let headless exports load external http(s) images");
        sb.AppendLine("                                 (private/loopback hosts stay blocked even then)");
        sb.AppendLine("  --print                        open the print preview");
        sb.AppendLine();
        sb.AppendLine("OTHER");
        sb.AppendLine("  --watch                        reload the file when it changes on disk");
        sb.AppendLine("  --lang <auto|en|ru|de|es|zh|hi> interface language (default: settings)");
        sb.AppendLine("  --profile <full|commonmark|github|obsidian> Markdown compatibility profile");
        sb.AppendLine("  --check-links                  offline link check (0 ok, 1 broken, 2 error)");
        sb.AppendLine("  --no-session                   ignore the saved session");
        sb.AppendLine("  --portable                     settings next to mdview.exe (marker: mdview.portable)");
        sb.AppendLine("  --reset-settings               restore defaults and exit");
        sb.AppendLine("  --diagnostics                  print environment information");
        sb.AppendLine("  --version, --help");
        return sb.ToString();
    }

    private static float? ParseZoom(string value, LaunchOptions options)
    {
        string text = value.Trim();
        bool percent = text.EndsWith('%');
        if (percent)
        {
            text = text[..^1];
        }

        if (text.StartsWith('+') || text.StartsWith('-'))
        {
            // relative zoom: handled by the caller relative to the saved value
            if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float delta) && float.IsFinite(delta))
            {
                return 1f + (delta / (percent ? 100f : 1f));
            }
        }

        if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed) || !float.IsFinite(parsed))
        {
            options.Errors.Add($"bad zoom '{value}'");
            return null;
        }

        if (percent || parsed > 10f)
        {
            parsed /= 100f;
        }

        return Math.Clamp(parsed, 0.6f, 3f);
    }
}
