using System.Drawing;
using System.Text;
using System.Windows.Forms;
using MdViewer.App;
using MdViewer.Core.Markdown;
using MdViewer.Core.Text;
using MdViewer.Render;
using MdViewer.Render.Media;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>Regression tests for the 1.4.1 security-audit fixes (FIX-01 … FIX-08, HARD-02).</summary>
public static class AuditFixesTests
{
    public static void Run()
    {
        LinkPolicyFixTests();
        SanitizeUrlTests();
        PathGuardTests();
        ParserLimitFixTests();
        ImageLimitFixTests();
        SettingsFixTests();
        DragHandleFixTests();
        TemplateTestsPlaceholder();
    }


    private static string WriteTemp(string text, string extension = ".md")
    {
        string path = Path.Combine(Path.GetTempPath(), "mdview-audit-" + Guid.NewGuid().ToString("N") + extension);
        File.WriteAllText(path, text);
        return path;
    }

    private static MainForm CreateForm(Action<AppSettings>? configure = null)
    {
        var settings = new AppSettings { Theme = "auto", Mode = "rendered", Zoom = 1f, ReadingWidth = 720f, Outline = true };
        configure?.Invoke(settings);
        AppSettings.DirectoryOverride = Path.Combine(Path.GetTempPath(), "mdview-audit-form-" + Guid.NewGuid().ToString("N"));
        return new MainForm(settings);
    }

    private static void DragHandleFixTests()
    {
        Harness.Suite("drag handle");

        Harness.Test("foreign handle rejected", () =>
        {
            string file = WriteTemp("# Foreign\n");
            try
            {
                using MainForm form = CreateForm();
                DragDropEffects effect = form.HandleTabDrop(file, 999);
                Harness.Equal(DragDropEffects.None, effect, "foreign handle refused");
                Harness.Equal(0, form.TabCount, "no tab opened");
                Func<long, int> previous = TabDrag.ProcessIdResolver;
                try
                {
                    TabDrag.ProcessIdResolver = _ => 4242;
                    Harness.False(TabDrag.IsOwnWindow(123), "foreign pid");
                    Harness.False(TabDrag.IsOwnWindow(0), "zero handle");
                    TabDrag.ProcessIdResolver = _ => Environment.ProcessId;
                    Harness.True(TabDrag.IsOwnWindow(123), "own pid");
                }
                finally
                {
                    TabDrag.ProcessIdResolver = previous;
                }
            }
            finally
            {
                File.Delete(file);
            }
        });
    }

    private static void TemplateTestsPlaceholder()
    {
        // Method intentionally left empty.
    }

    private static void SettingsFixTests()
    {
        Harness.Suite("settings robustness");

        Harness.Test("settings save is atomic", () =>
        {
            string dir = Path.Combine(Path.GetTempPath(), "mdview-settings-atomic-" + Guid.NewGuid().ToString("N"));
            string? previous = AppSettings.DirectoryOverride;
            try
            {
                AppSettings.DirectoryOverride = dir;
                var settings = AppSettings.Load();
                settings.Theme = "dark";
                settings.Save();
                Harness.True(File.Exists(Path.Combine(dir, "settings.json")), "settings saved");
                Harness.False(File.Exists(Path.Combine(dir, "settings.json.tmp")), "no temp file left");
                Harness.Equal("dark", AppSettings.Load().Theme, "saved theme");
            }
            finally
            {
                AppSettings.DirectoryOverride = previous;
                if (Directory.Exists(dir))
                {
                    Directory.Delete(dir, recursive: true);
                }
            }
        });

        Harness.Test("oversized settings ignored", () =>
        {
            string dir = Path.Combine(Path.GetTempPath(), "mdview-settings-big-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string? previous = AppSettings.DirectoryOverride;
            try
            {
                File.WriteAllText(Path.Combine(dir, "settings.json"), new string(' ', (1024 * 1024) + 1));
                AppSettings.DirectoryOverride = dir;
                AppSettings settings = AppSettings.Load();
                Harness.Equal("auto", settings.Theme, "defaults returned");
            }
            finally
            {
                AppSettings.DirectoryOverride = previous;
                Directory.Delete(dir, recursive: true);
            }
        });
    }

    private static void ImageLimitFixTests()
    {
        Harness.Suite("image limits fixes");

        Harness.Test("oversized image file is rejected", () =>
        {
            string path = Path.Combine(Path.GetTempPath(), "mdview-big-" + Guid.NewGuid().ToString("N") + ".png");
            try
            {
                using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write))
                {
                    stream.SetLength(ImageCache.MaxImageBytes + 1L);
                }

                using var cache = new ImageCache();
                ImageAsset asset = cache.Resolve(path, Path.GetDirectoryName(path));
                Harness.True(asset.Bitmap is null, "no bitmap");
                Harness.Contains(asset.Error ?? string.Empty, "too large", "error");
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        });

        Harness.Test("huge data uri is rejected", () =>
        {
            using var cache = new ImageCache();
            string huge = "data:image/png;base64," + new string('A', ImageCache.MaxDataUriLength + 1);
            ImageAsset asset = cache.Resolve(huge, Path.GetTempPath());
            Harness.True(asset.Bitmap is null, "no bitmap");
            Harness.Contains(asset.Error ?? string.Empty, "too large", "error");
        });

        Harness.Test("valid images still render", () =>
        {
            Harness.False(ImageCache.ExceedsLimits(100, 100), "small image");
            Harness.True(ImageCache.ExceedsLimits(40_000, 40_000), "pixel bomb");
            Harness.True(ImageCache.ExceedsLimits(ImageCache.MaxImageSide + 1, 10), "too wide");
            using var bitmap = new Bitmap(8, 8);
            using var stream = new MemoryStream();
            bitmap.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
            string data = "data:image/png;base64," + Convert.ToBase64String(stream.ToArray());
            using var cache = new ImageCache();
            ImageAsset asset = cache.Resolve(data, Path.GetTempPath());
            Harness.True(asset.Bitmap is not null, "valid data URI decoded: " + asset.Error);
        });
    }

    private static void ParserLimitFixTests()
    {
        Harness.Suite("parser limits fixes");

        Harness.Test("quote nesting beyond limit stays text", () =>
        {
            string md = new string('>', 200_000);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            MarkdownDocument doc = new MarkdownParser().Parse(md);
            sw.Stop();
            Harness.True(sw.Elapsed.TotalSeconds < 5, "parsed under 5 s: " + sw.Elapsed.TotalSeconds);
            Harness.True(doc.Diagnostics.Any(d => d.Message.Contains("nesting limit", StringComparison.OrdinalIgnoreCase)), "diagnostic recorded");
            Harness.True(doc.Blocks.Length > 0, "content stays as blocks");
        });

        Harness.Test("list nesting beyond limit stays text", () =>
        {
            var options = new MarkdownOptions { MaxBlockDepth = 8 };
            var sb = new StringBuilder();
            for (int i = 0; i < 40; i++)
            {
                sb.Append(new string(' ', i * 2)).Append("- item ").Append(i).Append('\n');
            }

            MarkdownDocument doc = new MarkdownParser().Parse(sb.ToString(), options);
            Harness.True(doc.Blocks.Length > 0 || doc.Diagnostics.Count > 0, "parsed or diagnosed");
            Harness.True(doc.Diagnostics.Any(d => d.Message.Contains("nesting limit", StringComparison.OrdinalIgnoreCase)), "diagnostic recorded");
        });

        Harness.Test("math braces beyond limit do not crash", () =>
        {
            var lines = MdViewer.Core.Formulas.MathParser.Parse(new string('{', 50_000), true);
            Harness.True(lines.Rows.Count > 0, "rows");
            MarkdownDocument doc = new MarkdownParser().Parse("$$\n" + new string('{', 50_000) + "\n$$");
            Harness.True(doc.Blocks.Length > 0, "math block parsed");
        });

        Harness.Test("legitimate nesting under the limit parses normally", () =>
        {
            string md = string.Concat(Enumerable.Repeat("> ", 30)) + "deep";
            MarkdownDocument doc = new MarkdownParser().Parse(md);
            Harness.False(doc.Diagnostics.Any(d => d.Message.Contains("nesting limit", StringComparison.OrdinalIgnoreCase)), "no limit diagnostic");
            Harness.True(doc.Blocks.Length > 0, "blocks");
        });
    }

    private static void PathGuardTests()
    {
        Harness.Suite("path guard");

        Harness.Test("PathGuard detects UNC and network file URIs", () =>
        {
            Harness.True(PathGuard.IsNetworkPath(@"\\host\share\img.png"), "backslash UNC");
            Harness.True(PathGuard.IsNetworkPath("//host/share/img.png"), "slashed UNC");
            Harness.True(PathGuard.IsNetworkPath("file://server/share/x.md"), "file URI UNC");
            Harness.False(PathGuard.IsNetworkPath(@"C:\docs\img.png"), "local drive");
            Harness.False(PathGuard.IsNetworkPath("img/logo.png"), "relative path");
            Harness.False(PathGuard.IsNetworkPath(string.Empty), "empty");
        });

        Harness.Test("HandleLink resolves UNC targets", () =>
        {
            Harness.True(LinkPolicy.TryResolveLocal("//host/share/x.md", @"C:\docs", out string resolved, out string? reason), "resolved: " + reason);
            Harness.Equal(@"\\host\share\x.md", resolved, "resolved UNC path");
        });

        Harness.Test("ImageCache rejects UNC path from a local document", () =>
        {
            using var cache = new ImageCache();
            ImageAsset asset = cache.Resolve("//host/share/image.png", @"C:\docs");
            Harness.True(asset.Bitmap is null, "no bitmap");
            Harness.Contains(asset.Error ?? string.Empty, "network", "network error");
        });

        Harness.Test("ImageCache permits UNC path relative to a UNC document", () =>
        {
            using var cache = new ImageCache();
            ImageAsset asset = cache.Resolve("image.png", @"\\host\share\docs");
            Harness.True(asset.Bitmap is null, "the fake share has no file");
            Harness.NotContains(asset.Error ?? string.Empty, "network images are disabled", "not blocked by local-document policy");
            Harness.Contains(asset.Error ?? string.Empty, "file not found", "reported as missing");
        });

        Harness.Test("session keeps SMB paths and URLs; recent hides only missing local files", () =>
        {
            var settings = new AppSettings();
            settings.Session.Add(@"\\host\share\a.md");
            settings.Session.Add("https://example.com/docs/a.md");
            settings.Session.Add(@"C:\docs\b.md");
            IReadOnlyList<string> entries = settings.SessionPaths();
            Harness.Equal(3, entries.Count, "all non-empty entries kept");
            Harness.Equal("https://example.com/docs/a.md", entries[1], "URL kept");
            var visible = RecentFiles.Visible([@"\\host\share\x.md", "https://example.com/y.md", @"C:\docs\c.md"]);
            Harness.Equal(2, visible.Count, "UNC and URL kept, missing local dropped");
            Harness.Equal("https://example.com/y.md", visible[1], "URL visible");
        });
    }

    private static void SanitizeUrlTests()
    {
        Harness.Suite("sanitize url");

        Harness.Test("sanitize strips control chars in scheme", () =>
        {
            Harness.Equal(string.Empty, InlineParser.SanitizeUrl("java\tscript:alert(1)"), "tab");
            Harness.Equal(string.Empty, InlineParser.SanitizeUrl("java\nscript:alert(1)"), "lf");
            Harness.Equal(string.Empty, InlineParser.SanitizeUrl("java\rscript:alert(1)"), "cr");
        });

        Harness.Test("sanitize blocklist", () =>
        {
            Harness.Equal(string.Empty, InlineParser.SanitizeUrl("javascript:alert(1)"), "javascript");
            Harness.Equal(string.Empty, InlineParser.SanitizeUrl("JaVaScRiPt:alert(1)"), "mixed case");
            Harness.Equal(string.Empty, InlineParser.SanitizeUrl(" vbscript:msgbox(1) "), "vbscript");
            Harness.Equal(string.Empty, InlineParser.SanitizeUrl("data:text/html;base64,PHNjcmlwdD4="), "data text/html");
            Harness.Equal(string.Empty, InlineParser.SanitizeUrl("file:///C:/Windows/System32/calc.exe"), "file");
            Harness.Equal(string.Empty, InlineParser.SanitizeUrl("ms-msdt:id"), "unknown scheme");
        });

        Harness.Test("sanitize allowlist", () =>
        {
            foreach (string url in new[]
            {
                "https://example.com/a?b=1#c",
                "http://example.com/",
                "mailto:user@example.com",
                "ftp://example.com/pub/file",
                "page.md",
                "img/logo.png",
                "#anchor",
                "a/b?c=d#e",
            })
            {
                Harness.Equal(url, InlineParser.SanitizeUrl(url), url);
            }
        });

        Harness.Test("data image allowlist", () =>
        {
            Harness.Equal("data:image/png;base64,AAAA", InlineParser.SanitizeUrl("data:image/png;base64,AAAA"), "png");
            Harness.Equal("data:image/jpeg;base64,AAAA", InlineParser.SanitizeUrl("data:image/jpeg;base64,AAAA"), "jpeg");
            Harness.Equal("data:image/gif;base64,AAAA", InlineParser.SanitizeUrl("data:image/gif;base64,AAAA"), "gif");
            Harness.Equal("data:image/webp;base64,AAAA", InlineParser.SanitizeUrl("data:image/webp;base64,AAAA"), "webp");
            Harness.Equal(string.Empty, InlineParser.SanitizeUrl("data:image/svg+xml;base64,AAAA"), "svg");
            Harness.Equal(string.Empty, InlineParser.SanitizeUrl("data:text/html;base64,AAAA"), "html");
        });

        Harness.Test("export drops script href", () =>
        {
            MarkdownDocument doc = new MarkdownParser().Parse("[x](<java\tscript:alert(1)>)\n\n[ok](https://example.com)\n");
            string html = HtmlExporter.ToHtml(doc);
            Harness.NotContains(html, "href=\"java", "no script href");
            Harness.NotContains(html, "alert(1)", "no alert in output");
            Harness.Contains(html, "href=\"\"", "empty href exported");
            Harness.Contains(html, "href=\"https://example.com\"", "normal link kept");
        });
    }

    private static void LinkPolicyFixTests()
    {
        Harness.Suite("link policy fixes");

        Harness.Test("executable link is not launched", () =>
        {
            Harness.True(LinkPolicy.IsExecutableExtension("setup.exe"), "exe");
            Harness.True(LinkPolicy.IsExecutableExtension("evil.hta"), "hta");
            Harness.True(LinkPolicy.IsExecutableExtension("run.bat"), "bat");
            Harness.False(LinkPolicy.IsExecutableExtension("notes.txt"), "txt is safe");
            Harness.False(LinkPolicy.IsExecutableExtension("photo.png"), "png is safe");
            Harness.False(LinkPolicy.IsOpenableDocument("setup.exe"), "exe is not openable");
            Harness.True(LinkPolicy.IsOpenableDocument("notes.txt"), "txt is openable");
            Harness.True(LinkPolicy.IsOpenableDocument("img.png"), "png is openable");
            Harness.True(LinkPolicy.IsOpenableDocument("doc.pdf"), "pdf is openable");
        });

        Harness.Test("file scheme resolves via Uri", () =>
        {
            Harness.True(LinkPolicy.TryResolveLocal("file:C:/x.md", @"C:\docs", out string first, out string? reason1), "file:C:/x.md: " + reason1);
            Harness.Equal(@"C:\x.md", first, "drive path");
            Harness.True(LinkPolicy.TryResolveLocal("file:///C:/x.md", @"C:\docs", out string second, out string? reason2), "file:///C:/x.md: " + reason2);
            Harness.Equal(@"C:\x.md", second, "uri path");
            Harness.True(LinkPolicy.TryResolveLocal("file://server/share/x.md", @"C:\docs", out string third, out string? reason3), "file URI UNC resolved: " + reason3);
            Harness.Equal(@"\\server\share\x.md", third, "UNC path");
        });

        Harness.Test("path traversal requires confirmation", () =>
        {
            Harness.True(LinkPolicy.TryResolveLocal(@"..\..\evil.exe", @"C:\docs\sub", out string escaped, out string? reason), "resolved: " + reason);
            Harness.True(LinkPolicy.RequiresConfirmation(escaped, @"C:\docs\sub"), "outside folder");
            Harness.True(LinkPolicy.IsExecutableExtension(escaped), "executable extension");
            Harness.False(LinkPolicy.RequiresConfirmation(Path.Combine(@"C:\docs\sub", "notes.txt"), @"C:\docs\sub"), "inside folder txt");
            Harness.False(LinkPolicy.RequiresConfirmation(Path.Combine(@"C:\docs\sub", "img.png"), @"C:\docs\sub"), "inside folder png");
            Harness.True(LinkPolicy.RequiresConfirmation(Path.Combine(@"C:\docs", "other.txt"), @"C:\docs\sub"), "outside folder txt");
        });
    }
}
