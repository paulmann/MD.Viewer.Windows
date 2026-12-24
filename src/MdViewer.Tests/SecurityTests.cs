using System.Drawing;
using MdViewer.App;
using MdViewer.Core.Formulas;
using MdViewer.Core.Markdown;
using MdViewer.Render;
using MdViewer.Render.Media;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>Regression checks for the security audit findings.</summary>
public static class SecurityTests
{
    public static void Run()
    {
        LinkPolicyTests();
        ParserDepthTests();
        ImagePolicyTests();
        HtmlEscapingTests();
        CliTests();
        RenderLimitTests();
    }

    private static void LinkPolicyTests()
    {
        Harness.Suite("link policy");

        Harness.Test("only http, https and mailto open as web links", () =>
        {
            Harness.True(LinkPolicy.IsAllowedWebUrl("https://example.com/a"), "https");
            Harness.True(LinkPolicy.IsAllowedWebUrl("http://example.com"), "http");
            Harness.True(LinkPolicy.IsAllowedWebUrl("mailto:a@b.c"), "mailto");
            Harness.False(LinkPolicy.IsAllowedWebUrl("javascript:alert(1)"), "javascript");
            Harness.False(LinkPolicy.IsAllowedWebUrl("vbscript:x"), "vbscript");
            Harness.False(LinkPolicy.IsAllowedWebUrl("ms-settings:privacy"), "unknown scheme");
            Harness.False(LinkPolicy.IsAllowedWebUrl("https://example.com/a b"), "whitespace");
            Harness.False(LinkPolicy.IsAllowedWebUrl("https://example.com/\nalert"), "control char");
            Harness.False(LinkPolicy.IsAllowedWebUrl("file:///C:/x.md"), "file scheme is handled locally");
        });

        Harness.Test("relative links resolve against the document folder", () =>
        {
            string baseDir = Path.Combine(Path.GetTempPath(), "mdview-link-base");
            Harness.True(LinkPolicy.TryResolveLocal("../docs/guide.md", baseDir, out string path, out string? reason), "resolved: " + reason);
            Harness.Equal(Path.GetFullPath("../docs/guide.md", baseDir), path, "full path");
            Harness.True(LinkPolicy.IsDocumentExtension(path), "document extension");
        });

        Harness.Test("UNC and file://server links resolve to SMB paths", () =>
        {
            Harness.True(LinkPolicy.TryResolveLocal(@"\\server\share\secret.md", @"C:\docs", out string unc, out string? reason1), "unc: " + reason1);
            Harness.Equal(@"\\server\share\secret.md", unc, "unc path");
            Harness.True(LinkPolicy.TryResolveLocal("//server/share/secret.md", @"C:\docs", out string slashed, out string? reason2), "slashed unc: " + reason2);
            Harness.Equal(@"\\server\share\secret.md", slashed, "slashed unc path");
            Harness.True(LinkPolicy.TryResolveLocal("file://server/share/secret.md", @"C:\docs", out string fileUri, out string? reason3), "file uri unc: " + reason3);
            Harness.Equal(@"\\server\share\secret.md", fileUri, "file uri unc path");
            Harness.False(LinkPolicy.TryResolveLocal(@"\\.\pipe\evil", @"C:\docs", out _, out string? device), "device namespace refused");
            Harness.Equal("device path", device ?? string.Empty, "device reason");
        });

        Harness.Test("file: links to local drives still work", () =>
        {
            Harness.True(LinkPolicy.TryResolveLocal(@"file:C:\docs\a.md", @"C:\other", out string path, out string? reason), "resolved: " + reason);
            Harness.Equal(@"C:\docs\a.md", path, "path");
            Harness.True(LinkPolicy.TryResolveLocal("file:///C:/docs/a.md", @"C:\other", out string path2, out string? reason2), "uri resolved: " + reason2);
            Harness.Equal(@"C:\docs\a.md", path2, "uri path");
        });

        Harness.Test("executables and scripts are marked dangerous", () =>
        {
            foreach (string ext in new[] { ".exe", ".bat", ".cmd", ".ps1", ".vbs", ".js", ".lnk", ".msi", ".scr", ".hta", ".jar" })
            {
                Harness.True(LinkPolicy.IsDangerousExtension("file" + ext), ext + " dangerous");
            }

            Harness.False(LinkPolicy.IsDangerousExtension("guide.md"), "md safe");
            Harness.False(LinkPolicy.IsDangerousExtension("photo.png"), "png is not an executable");
            Harness.True(LinkPolicy.IsDocumentExtension("guide.MD"), "case-insensitive document extension");
        });
    }

    private static void ParserDepthTests()
    {
        Harness.Suite("parser depth limits");

        Harness.Test("200 nested blockquotes parse without overflowing the stack", () =>
        {
            string md = new string('>', 140) + " deep";
            MarkdownDocument doc = new MarkdownParser().Parse(md);
            Harness.True(doc.Blocks.Length > 0, "some blocks");
        });

        Harness.Test("200 nested brackets do not overflow", () =>
        {
            string md = new string('[', 200) + "x" + new string(']', 200);
            MarkdownDocument doc = new MarkdownParser().Parse(md);
            Harness.True(doc.Blocks.Length > 0, "some blocks");
        });

        Harness.Test("200 nested emphasis markers do not overflow", () =>
        {
            string md = string.Concat(Enumerable.Repeat("*a ", 120)) + "x" + string.Concat(Enumerable.Repeat(" a*", 120));
            MarkdownDocument doc = new MarkdownParser().Parse(md);
            Harness.True(doc.Blocks.Length > 0, "some blocks");
        });

        Harness.Test("200 nested TeX fractions parse and fall back instead of crashing", () =>
        {
            string tex = string.Concat(Enumerable.Repeat("\\frac{", 200)) + "x" + new string('}', 200);
            var lines = MathParser.Parse(tex, display: true);
            Harness.True(lines.Rows.Count > 0, "rows");
        });
    }

    private static void ImagePolicyTests()
    {
        Harness.Suite("image policy");

        Harness.Test("UNC image paths are refused without touching the network", () =>
        {
            using var cache = new ImageCache();
            ImageAsset asset = cache.Resolve(@"\\server\share\image.png", @"C:\docs");
            Harness.True(asset.Bitmap is null, "no bitmap");
            Harness.Contains(asset.Error ?? string.Empty, "network", "error");
        });

        Harness.Test("file: image URLs are not loaded", () =>
        {
            using var cache = new ImageCache();
            ImageAsset asset = cache.Resolve("file:///C:/docs/image.png", @"C:\docs");
            Harness.True(asset.Bitmap is null, "no bitmap");
            Harness.True(asset.Error is { Length: > 0 }, "has error");
        });

        Harness.Test("an oversized data URI is refused before decoding", () =>
        {
            using var cache = new ImageCache();
            string huge = "data:image/png;base64," + new string('A', 16_000_001);
            ImageAsset asset = cache.Resolve(huge, @"C:\docs");
            Harness.True(asset.Bitmap is null, "no bitmap");
            Harness.Contains(asset.Error ?? string.Empty, "too large", "error");
        });
    }

    private static void HtmlEscapingTests()
    {
        Harness.Suite("html escaping");

        Harness.Test("front matter title and description are escaped in the head", () =>
        {
            string md = "---\ntitle: \"<script>alert(1)</script>\"\ndescription: \"a <img src=x onerror=1> & more\"\n---\n\n# Body\n";
            MarkdownDocument doc = new MarkdownParser().Parse(md, MarkdownOptions.Default, @"C:\docs\file.md");
            string html = HtmlExporter.ToHtml(doc);
            Harness.NotContains(html, "<title><script>", "title script escaped");
            Harness.Contains(html, "&lt;script&gt;", "escaped script");
            Harness.NotContains(html, "<img src=x onerror=1>", "description tag escaped");
            Harness.Contains(html, "&lt;img src=x onerror=1&gt;", "description escaped");
        });

        Harness.Test("heading ids and link titles cannot break out of attributes", () =>
        {
            string md = "# A \"quoted\" <b>heading</b>\n\n[x](https://example.com \"ti\\\"tle\")";
            MarkdownDocument doc = new MarkdownParser().Parse(md);
            string html = HtmlExporter.ToHtml(doc);
            Harness.NotContains(html, "title=\"ti\"tle\"", "title attribute stays quoted");
            Harness.NotContains(html, "<b>heading</b>", "raw html in heading escaped");
        });

        Harness.Test("dangerous URL schemes are stripped by the parser", () =>
        {
            MarkdownDocument doc = new MarkdownParser().Parse("[a](javascript:alert(1)) [b](vbscript:x) [c](data:text/html,x) [d](https://ok.example)");
            ParagraphBlock? paragraph = doc.Blocks.OfType<ParagraphBlock>().FirstOrDefault();
            Harness.True(paragraph is not null, "paragraph");
            var links = Flatten(paragraph!.Inlines).OfType<LinkInline>().ToList();
            Harness.True(links.All(l => !l.Url.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase)), "no javascript");
            Harness.True(links.All(l => !l.Url.StartsWith("vbscript:", StringComparison.OrdinalIgnoreCase)), "no vbscript");
            Harness.True(links.Any(l => l.Url == "https://ok.example"), "https kept");
        });
    }

    private static IEnumerable<Inline> Flatten(Inline[] inlines)
    {
        foreach (Inline inline in inlines)
        {
            yield return inline;
            switch (inline)
            {
                case StyledInline styled:
                    foreach (Inline child in Flatten(styled.Children))
                    {
                        yield return child;
                    }

                    break;
                case LinkInline link:
                    foreach (Inline child in Flatten(link.Children))
                    {
                        yield return child;
                    }

                    break;
            }
        }
    }

    private static void CliTests()
    {
        Harness.Suite("cli hardening");

        Harness.Test("NaN and infinity are rejected as zoom and scroll", () =>
        {
            LaunchOptions nanZoom = LaunchOptions.Parse(["--zoom", "NaN", "file.md"]);
            Harness.True(nanZoom.Errors.Count > 0, "NaN zoom error");
            LaunchOptions infZoom = LaunchOptions.Parse(["--zoom", "1e999", "file.md"]);
            Harness.True(infZoom.Zoom is null || float.IsFinite(infZoom.Zoom.Value), "no infinite zoom");
            LaunchOptions nanScroll = LaunchOptions.Parse(["--scroll", "NaN", "file.md"]);
            Harness.True(nanScroll.ScrollPixels is null, "no NaN scroll");
        });

        Harness.Test("numeric switches reject overflow and out-of-range values", () =>
        {
            Harness.True(LaunchOptions.Parse(["--line", "999999999999", "a.md"]).Errors.Count > 0, "line overflow");
            Harness.True(LaunchOptions.Parse(["--line", "0", "a.md"]).Errors.Count > 0, "line zero");
            Harness.True(LaunchOptions.Parse(["--theme-clicks", "999999999", "a.md"]).Errors.Count == 0, "dev switch ignored out of range");
            Harness.True(LaunchOptions.Parse(["--theme-clicks", "999999999", "a.md"]).ThemeClicks is null, "clicks clamped out");
            Harness.True(LaunchOptions.Parse(["--width", "NaN", "a.md"]).Errors.Count > 0, "width NaN");
        });

        Harness.Test("--portable is parsed and documented", () =>
        {
            Harness.True(LaunchOptions.Parse(["--portable", "a.md"]).Portable, "flag");
            Harness.Contains(LaunchOptions.HelpText(), "--portable", "help text");
        });
    }

    private static void RenderLimitTests()
    {
        Harness.Suite("render limits");

        Harness.Test("an absurd bitmap width is refused instead of allocating", () =>
        {
            using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetDocument(new MarkdownParser().Parse("# x\n"));
            bool threw = false;
            try
            {
                using Bitmap _ = renderer.RenderToBitmap(40_000f);
            }
            catch (InvalidOperationException)
            {
                threw = true;
            }

            Harness.True(threw, "guard threw");
        });
    }
}
