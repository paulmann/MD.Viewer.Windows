using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using MdViewer.Core.Markdown;
using MdViewer.Render;
using MdViewer.Render.Theming;

namespace MdViewer.App;

internal static partial class Program
{
    private const uint LoadLibrarySearchDefaultDirs = 0x00001000;

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetDefaultDllDirectories(uint directoryFlags);

    [STAThread]
    private static int Main(string[] args)
    {
        // Do not search the current directory for native DLLs when started from an untrusted folder.
        SetDefaultDllDirectories(LoadLibrarySearchDefaultDirs);
        LaunchOptions options = LaunchOptions.Parse(args);
        L.Use(options.Language);
        AppSettings.ConfigurePortable(options.Portable);

        if (options.Help || options.Errors.Count > 0)
        {
            using var bridge = new ConsoleBridge();
            foreach (string error in options.Errors)
            {
                Console.Error.WriteLine("error: " + error);
            }

            Console.WriteLine(LaunchOptions.HelpText());
            return options.Errors.Count > 0 ? 2 : 0;
        }

        if (options.Version)
        {
            using var bridge = new ConsoleBridge();
            Console.WriteLine("MD Viewer " + (typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "1.2.1"));

            // A single-file bundle has no assembly path; a plain build does, and that
            // build needs .NET 11 on the machine — say so instead of claiming otherwise.
            // IL3000 fires because the trim analyser assumes the path is wanted; the empty
            // string is exactly the signal.
#pragma warning disable IL3000
            bool bundled = string.IsNullOrEmpty(typeof(Program).Assembly.Location);
#pragma warning restore IL3000
            Console.WriteLine(RuntimeInformation.FrameworkDescription + (bundled
                ? "  (embedded in this file; no .NET installation required)"
                : "  (development build: needs the .NET 11 runtime, use artifacts/publish/mdview.exe)"));
            return 0;
        }

        if (options.Diagnostics)
        {
            using var bridge = new ConsoleBridge();
            PrintDiagnostics();
            return 0;
        }

        if (options.ResetSettings)
        {
            AppSettings fresh = AppSettings.Load();
            fresh.Reset();
            fresh.Save();
            using var bridge = new ConsoleBridge();
            Console.WriteLine("settings reset: " + fresh.FilePath);
            return 0;
        }

        if (options.CheckLinks)
        {
            using var checkBridge = new ConsoleBridge();
            int checkCode = LinkCheckCommand.Run(options.FilePath, out string linkReport);
            if (linkReport.Length > 0)
            {
                if (checkCode == 2)
                {
                    Console.Error.WriteLine(linkReport);
                }
                else
                {
                    Console.WriteLine(linkReport);
                }
            }

            return checkCode;
        }

        if (options.ExportFormat is { } format)
        {
            using var bridge = new ConsoleBridge();
            return ExportHeadless(options, format);
        }

        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => ShowFatal(e.Exception);

        // Command-line switches are session-only: they are handed to the form instead of
        // being written into the saved preferences (a `--theme light` run must not pin the
        // theme for every later launch).
        AppSettings settings = AppSettings.Load();
        L.Use(options.Language ?? settings.Language);

        using var form = new MainForm(settings, options);

        if (options.FullScreen)
        {
            form.FormBorderStyle = FormBorderStyle.None;
            form.WindowState = FormWindowState.Maximized;
        }
        else if (options.Maximized)
        {
            form.WindowState = FormWindowState.Maximized;
        }

        if (options.Position is Point position)
        {
            // A tab dragged to another screen starts a window where it was dropped.
            form.StartPosition = FormStartPosition.Manual;
            form.Location = ClampToScreen(position, form.Size);
        }

        List<string> files = [];
        if (options.FilePath is not null)
        {
            files.Add(options.FilePath);
        }

        files.AddRange(options.ExtraFiles);

        if (!options.NoSession && files.Count == 0 && settings.Session.Count > 0)
        {
            foreach (string path in settings.SessionPaths().Take(8))
            {
                if (MdViewer.Core.Text.DocumentSource.IsWebUrl(path))
                {
                    files.Add(path);
                }
                else if (!MdViewer.Core.Text.PathGuard.IsDevicePath(path) && File.Exists(path))
                {
                    files.Add(path);
                }
            }
        }

        foreach (string file in files)
        {
            form.OpenFile(file, options.Mode, options.Anchor, options.Line);
        }

        if (form.SessionCount == 0)
        {
            form.OpenUntitled(WelcomeText(), "welcome.md");
        }

        if (options.Print)
        {
            form.Shown += (_, _) => form.BeginInvoke(form.PrintCurrentDocument);
        }

        if (options.SaveIcon is { Length: > 0 } iconPath)
        {
            if (!EnsureWritableOrReport(iconPath, options.Force))
            {
                return 3;
            }

            using var bridge = new ConsoleBridge();
            AppIcon.Save(iconPath);
            Console.WriteLine("icon: " + iconPath + " (" + new FileInfo(iconPath).Length + " bytes)");
            return 0;
        }

        if (options.AboutShot is { Length: > 0 } aboutShot)
        {
            if (!EnsureWritableOrReport(aboutShot, options.Force))
            {
                return 3;
            }

            Theme shotTheme = ThemeCatalog.Resolve((options.Theme?.ToString() ?? settings.Theme).ToLowerInvariant()).WithScale(options.Zoom ?? settings.Zoom);
            var about = new AboutDialog(shotTheme);
            var timer = new System.Windows.Forms.Timer { Interval = 600 };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                try
                {
                    WindowCapture.Save(about, aboutShot, clientOnly: true);
                    Console.WriteLine("about: " + aboutShot);
                }
                finally
                {
                    about.Close();
                }
            };
            about.Shown += (_, _) => timer.Start();
            Application.Run(about);
            return 0;
        }

        if (options.PrefsShot is { Length: > 0 } prefsShot)
        {
            if (!EnsureWritableOrReport(prefsShot, options.Force))
            {
                return 3;
            }

            Theme prefsTheme = ThemeCatalog.Resolve((options.Theme?.ToString() ?? settings.Theme).ToLowerInvariant()).WithScale(options.Zoom ?? settings.Zoom);
            var prefs = new SettingsDialog(settings, settings.WidthMode, prefsTheme);
            var prefsTimer = new System.Windows.Forms.Timer { Interval = 600 };
            prefsTimer.Tick += (_, _) =>
            {
                prefsTimer.Stop();
                try
                {
                    WindowCapture.Save(prefs, prefsShot, clientOnly: true);
                    Console.WriteLine("prefs: " + prefsShot);
                }
                finally
                {
                    prefs.Close();
                }
            };
            prefs.Shown += (_, _) => prefsTimer.Start();
            Application.Run(prefs);
            return 0;
        }

        if (options.PreviewShot is { Length: > 0 } previewShotPath)
        {
            if (!EnsureWritableOrReport(previewShotPath, options.Force))
            {
                return 3;
            }

            Theme previewTheme = ThemeCatalog.Resolve((options.Theme?.ToString() ?? settings.Theme).ToLowerInvariant()).WithScale(options.Zoom ?? settings.Zoom);
            MarkdownDocument previewDocument = form.ActiveDocument ?? new MarkdownParser().Parse("# Print preview\n\nNothing to preview.");
            string previewTitle = form.ActivePath is { Length: > 0 } activePath
                ? Path.GetFileName(activePath)
                : "print-preview.md";
            var preview = new PrintPreviewWindow(previewTitle, previewDocument, previewTheme);
            if (options.ScrollPixels is float previewScroll)
            {
                preview.ScrollSettings(previewScroll);
            }

            var previewTimer = new System.Windows.Forms.Timer { Interval = 600 };
            previewTimer.Tick += (_, _) =>
            {
                previewTimer.Stop();
                try
                {
                    WindowCapture.Save(preview, previewShotPath, clientOnly: true);
                    Console.WriteLine("print preview: " + previewShotPath);
                }
                finally
                {
                    preview.Close();
                }
            };
            preview.Shown += (_, _) => previewTimer.Start();
            Application.Run(preview);
            return 0;
        }

        if (options.ThemeClicks is int clicks)
        {
            form.Shown += (_, _) =>
            {
                for (int i = 0; i < clicks; i++)
                {
                    form.ToggleTheme();
                }
            };
        }

        if (options.WidthClicks is int widthClicks)
        {
            form.Shown += (_, _) =>
            {
                for (int i = 0; i < widthClicks; i++)
                {
                    form.CycleWidth();
                }
            };
        }

        if (options.ScrollPixels is float scroll)
        {
            form.Shown += (_, _) => form.ScrollContent(scroll);
        }

        if (options.UiDump)
        {
            form.Shown += (_, _) =>
            {
                using var bridge = new ConsoleBridge();
                Console.WriteLine(form.DescribeLayout());
                form.Close();
            };
        }

        if (options.MenuDump)
        {
            form.Shown += (_, _) => form.BeginInvoke(() =>
            {
                using var bridge = new ConsoleBridge();
                (Rectangle button, Rectangle menu) = form.ShowMenuAndDescribe();
                Console.WriteLine("window  : " + form.Bounds);
                Console.WriteLine("button  : " + button);
                Console.WriteLine("menu    : " + menu);
                Console.WriteLine("screen  : " + Screen.FromControl(form).Bounds);
                Console.WriteLine("same screen: " + Screen.FromRectangle(button).Equals(Screen.FromRectangle(menu)));
                foreach ((string name, Rectangle bounds, bool sameScreen) in form.DescribeSubmenus())
                {
                    Console.WriteLine($"submenu [{name}] : {bounds} same screen: {sameScreen}");
                }

                form.Close();
            });
        }

        if (options.ScreenshotPath is { Length: > 0 } screenshot)
        {
            if (!EnsureWritableOrReport(screenshot, options.Force))
            {
                return 3;
            }

            var capture = new System.Windows.Forms.Timer { Interval = Math.Max(100, options.ScreenshotDelay) };
            capture.Tick += (_, _) =>
            {
                capture.Stop();
                using var bridge = new ConsoleBridge();
                try
                {
                    WindowCapture.Save(form, screenshot, clientOnly: true);
                    Console.WriteLine("screenshot: " + screenshot);
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine("screenshot failed: " + ex.Message);
                }
                finally
                {
                    form.Close();
                }
            };
            form.Shown += (_, _) => capture.Start();
        }

        Application.Run(form);
        return 0;
    }

    private static void ShowFatal(Exception exception)
    {
        try
        {
            MessageBox.Show(
                exception.ToString(),
                "MD Viewer — unexpected error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        catch
        {
            // nothing else we can do
        }
    }

    private static void PrintDiagnostics() => Console.WriteLine(Diagnostics.Text());

    private static int ExportHeadless(LaunchOptions options, string format)
    {
        if (options.FilePath is null)
        {
            Console.Error.WriteLine("error: --export needs a source file or URL");
            return 2;
        }

        if (!MdViewer.Core.Text.DocumentSource.TryNormalize(options.FilePath, out string source, out string? invalid))
        {
            Console.Error.WriteLine($"error: bad source '{options.FilePath}': {invalid}");
            return 2;
        }

        bool web = MdViewer.Core.Text.DocumentSource.IsWebUrl(source);
        if (!web && !File.Exists(source))
        {
            Console.Error.WriteLine($"error: file not found: {source}");
            return 2;
        }

        string text;
        try
        {
            if (web)
            {
                MdViewer.Core.Text.WebFetchResult fetched = MdViewer.Core.Text.WebFetch.Fetch(source, MdViewer.Core.Text.WebFetch.MaxDocumentBytes);
                source = MdViewer.Core.Text.DocumentSource.NormalizeWebUri(fetched.FinalUri);
                text = MdViewer.Core.Text.TextFile.Decode(fetched.Bytes, fetched.Charset).Text;
            }
            else
            {
                text = MdViewer.Core.Text.TextFile.Read(source).Text;
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"error: cannot read {source}: {ex.Message}");
            return 2;
        }

        text = MdViewer.Core.Formats.InputFormats.Convert(text, web ? null : source);
        MarkdownOptions parseOptions = options.Profile is { Length: > 0 } profile
            ? MarkdownProfiles.For(profile)
            : MarkdownOptions.Default;
        MarkdownDocument document = new MarkdownParser().Parse(text, parseOptions, source);

        string extension = format switch
        {
            "html" => ".html",
            "png" => ".png",
            "pdf" => ".pdf",
            "epub" => ".epub",
            "svg" => ".svg",
            "docx" => ".docx",
            "text" or "txt" => ".txt",
            _ => ".md",
        };
        string output = options.ExportPath ?? (web
            ? Path.Combine(Directory.GetCurrentDirectory(), Path.ChangeExtension(MdViewer.Core.Text.DocumentSource.DisplayName(source), extension))
            : Path.ChangeExtension(source, extension));

        int check = OutputGuard.ValidateExport(source, output, options.Force);
        if (check == 2)
        {
            Console.Error.WriteLine("error: output path equals the source file");
            return 2;
        }

        if (check == 3)
        {
            Console.Error.WriteLine($"error: output already exists: {output} (use --force to overwrite)");
            return 3;
        }

        Theme theme = ThemeCatalog.Resolve(options.Theme?.ToString().ToLowerInvariant() ?? "light").WithScale(options.Zoom ?? 1f);
        float exportScale = Math.Clamp(options.ExportScale ?? 1f, 0.5f, 4f);
        try
        {
            switch (format)
            {
                case "html":
                    File.WriteAllText(output, RenderedHtmlExporter.ToHtml(
                        document,
                        null,
                        RenderedHtmlExporter.DefaultWidth,
                        options.ExportScale ?? RenderedHtmlExporter.DefaultScale,
                        options.AllowRemoteImages));
                    break;

                case "text" or "txt" or "plain":
                    File.WriteAllText(output, PlainTextExporter.ToText(document));
                    break;

                case "pdf":
                    File.WriteAllBytes(output, PdfExporter.ToPdf(document, options.AllowRemoteImages, PdfPaperOptions.ByName(options.Paper)));
                    break;

                case "epub":
                    File.WriteAllBytes(output, EpubExporter.ToEpub(document, options.AllowRemoteImages));
                    break;

                case "svg":
                    File.WriteAllText(output, SvgExporter.ToSvg(document, RenderedHtmlExporter.DefaultWidth, exportScale, options.AllowRemoteImages));
                    break;

                case "docx":
                    File.WriteAllBytes(output, DocxExporter.ToDocx(document));
                    break;

                case "png":
                    {
                        using var renderer = new MarkdownRenderer(theme, exportScale);
                        renderer.Images.AllowRemoteImages = options.AllowRemoteImages;
                        renderer.SetDocument(document);
                        float width = ((options.ReadingWidth is float w ? w : 720f) + (2f * 56f)) * exportScale;
                        using Bitmap bitmap = renderer.RenderToBitmap(width);
                        bitmap.Save(output, ImageFormat.Png);
                        break;
                    }

                case "md" or "markdown":
                    File.WriteAllText(output, text);
                    break;

                default:
                    Console.Error.WriteLine($"error: unknown export format '{format}' (html | text | png | pdf | epub | svg | docx | md)");
                    return 2;
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"error: export failed: {ex.Message}");
            return 1;
        }

        Console.WriteLine($"{format}: {output} ({new FileInfo(output).Length} bytes)");
        return 0;
    }

    private static bool EnsureWritableOrReport(string path, bool force)
    {
        if (OutputGuard.CanWrite(path, force))
        {
            return true;
        }

        using var bridge = new ConsoleBridge();
        Console.Error.WriteLine($"error: output already exists: {path} (use --force to overwrite)");
        return false;
    }

    /// <summary>Keeps a requested window origin fully inside the virtual desktop.</summary>
    private static Point ClampToScreen(Point origin, Size size)
    {
        Rectangle virtualScreen = SystemInformation.VirtualScreen;
        int x = Math.Clamp(origin.X, virtualScreen.Left, Math.Max(virtualScreen.Left, virtualScreen.Right - size.Width));
        int y = Math.Clamp(origin.Y, virtualScreen.Top, Math.Max(virtualScreen.Top, virtualScreen.Bottom - size.Height));
        return new Point(x, y);
    }

    private static string WelcomeText()
    {
        var sb = new StringBuilder();
        sb.AppendLine("# " + L.T("app.title"));
        sb.AppendLine();
        sb.AppendLine(L.T("empty.hint"));
        sb.AppendLine();
        sb.AppendLine("## " + L.T("menu.shortcuts"));
        sb.AppendLine();
        sb.AppendLine("```");
        sb.AppendLine(L.T("shortcuts.text"));
        sb.AppendLine("```");
        return sb.ToString();
    }
}

/// <summary>Attaches to the parent console so a GUI app can still print CLI output.</summary>
internal sealed partial class ConsoleBridge : IDisposable
{
    private const int AttachParentProcess = -1;

    private readonly bool _attached;

    public ConsoleBridge()
    {
        _attached = AttachConsole(AttachParentProcess);
    }

    public void Dispose()
    {
        if (_attached)
        {
            FreeConsole();
        }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AttachConsole(int processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool FreeConsole();
}
