using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using MdViewer.App;
using MdViewer.Core.Markdown;
using MdViewer.Render;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>W08: goals §9 — security corpus, end-to-end exports, 120 KB performance, autosave, contrast.</summary>
public static class GoalsTests
{
    private const string Malicious = """
        # <script>alert(1)</script>

        <img src=x onerror=alert(1)>

        [js](javascript:alert(1)) [data](data:text/html;base64,PHNjcmlwdD4=) [unc](\\server\share\file.md)

        Inline <b onmouseover="alert(2)">html</b> and control chars: a&#7;b &#x1f; c.

        ```mermaid
        graph TD
            A["<script>alert(3)</script>"] --> B["onerror=alert(4)"]
        ```

        ```
        <script>alert(5)</script>
        ```
        """;

    private const string Clean = "# Report\n\nHello **world** and *emphasis*.\n\n- alpha\n- beta\n\n| H1 | H2 |\n|---|---|\n| a | b |\n\n```\ncode line\n```\n";

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);

    public static void Run()
    {
        Harness.Suite("goals §9: security corpus");

        Harness.Test("HTML export keeps script and unsafe URLs inert", () =>
        {
            MarkdownDocument doc = new MarkdownParser().Parse(Malicious);
            string html = RenderedHtmlExporter.ToHtml(doc);
            Harness.NotContains(html.ToLowerInvariant(), "<script", "no script tag");
            Harness.False(HasEventAttribute(html), "no live event handler attribute");
            Harness.False(HasUnsafeUrl(html), "no unsafe URLs in href/src");
        });

        Harness.Test("plain text export carries no live markup", () =>
        {
            MarkdownDocument doc = new MarkdownParser().Parse(Malicious);
            string text = PlainTextExporter.ToText(doc);
            Harness.NotContains(text.ToLowerInvariant(), "<html", "no generated html wrapper");
            Harness.NotContains(text.ToLowerInvariant(), "<body", "no generated body");
            Harness.NotContains(text.ToLowerInvariant(), "<a href", "no generated anchors");
            Harness.NotContains(text.ToLowerInvariant(), "<img", "no generated images");
            Harness.NotContains(text.ToLowerInvariant(), "javascript:", "no javascript url");
            Harness.NotContains(text.ToLowerInvariant(), "data:text/html", "no data html url");
        });

        Harness.Test("EPUB, SVG and DOCX exports carry no live script or unsafe URL", () =>
        {
            MarkdownDocument doc = new MarkdownParser().Parse(Malicious);

            byte[] epub = EpubExporter.ToEpub(doc);
            using (var zip = new ZipArchive(new MemoryStream(epub), ZipArchiveMode.Read))
            {
                foreach (ZipArchiveEntry entry in zip.Entries)
                {
                    using var reader = new StreamReader(entry.Open(), Encoding.UTF8);
                    string content = reader.ReadToEnd().ToLowerInvariant();
                    if (entry.FullName.EndsWith(".xhtml", StringComparison.OrdinalIgnoreCase))
                    {
                        Harness.NotContains(content, "<script", entry.FullName + ": no script");
                        Harness.False(HasEventAttribute(content), entry.FullName + ": no live event handler");
                        Harness.False(HasUnsafeUrl(content), entry.FullName + ": no unsafe URL");
                    }
                }
            }

            string svg = SvgExporter.ToSvg(doc).ToLowerInvariant();
            Harness.NotContains(svg, "<script", "svg no script");
            Harness.False(HasEventAttribute(svg), "svg no live event handler");
            Harness.False(HasUnsafeUrl(svg), "svg no unsafe URL");

            byte[] docx = DocxExporter.ToDocx(doc);
            using (var zip = new ZipArchive(new MemoryStream(docx), ZipArchiveMode.Read))
            {
                using var reader = new StreamReader(zip.GetEntry("word/document.xml")!.Open(), Encoding.UTF8);
                string xml = reader.ReadToEnd().ToLowerInvariant();
                Harness.NotContains(xml, "<script", "docx no script tag");
                Harness.NotContains(xml, "<w:hlink", "docx emits no live hyperlinks");
                Harness.NotContains(xml, "javascript:", "docx no javascript url");
            }
        });

        Harness.Suite("goals §9: end-to-end exports");

        Harness.Test("HTML, text, EPUB, SVG and DOCX preserve document content", () =>
        {
            MarkdownDocument doc = new MarkdownParser().Parse(Clean);
            string html = RenderedHtmlExporter.ToHtml(doc);
            Harness.Contains(html, "Report", "html heading");
            Harness.Contains(html, "world", "html bold");
            Harness.Contains(html, "alpha", "html list");
            Harness.Contains(html, "code line", "html code");

            string text = PlainTextExporter.ToText(doc);
            Harness.Contains(text, "Report", "text heading");
            Harness.Contains(text, "world", "text paragraph");
            Harness.Contains(text, "alpha", "text list");

            byte[] epub = EpubExporter.ToEpub(doc);
            using (var zip = new ZipArchive(new MemoryStream(epub), ZipArchiveMode.Read))
            {
                using var reader = new StreamReader(zip.Entries.First(e => e.FullName.EndsWith("content.xhtml", StringComparison.OrdinalIgnoreCase)).Open(), Encoding.UTF8);
                string xhtml = reader.ReadToEnd();
                Harness.Contains(xhtml, "Report", "epub heading");
                Harness.Contains(xhtml, "alpha", "epub list");
            }

            string svg = SvgExporter.ToSvg(doc);
            Harness.Contains(svg, "<svg", "svg wrapper");
            Harness.Contains(svg, "data:image/png;base64,", "svg embeds the rendered document image");

            string docx = DocxImporter.FromDocx(DocxExporter.ToDocx(doc));
            Harness.Contains(docx, "# Report", "docx heading");
            Harness.Contains(docx, "world", "docx paragraph");
            Harness.Contains(docx, "alpha", "docx list");
        });

        Harness.Suite("goals §9: performance, autosave, contrast");

        Harness.Test("120 KB document parses and lays out in under a second", () =>
        {
            string section = string.Concat(Enumerable.Repeat("## Part\n\nText with **bold**, `code` and a [link](https://example.com/).\n\n- one\n- two\n\n", 14));
            var sb = new StringBuilder();
            while (sb.Length < 120 * 1024)
            {
                sb.Append(section);
            }

            var sw = System.Diagnostics.Stopwatch.StartNew();
            MarkdownDocument doc = new MarkdownParser().Parse(sb.ToString());
            using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetDocument(doc);
            var layout = renderer.EnsureLayout(760f);
            sw.Stop();
            Harness.True(layout is not null && layout.Blocks.Count > 0, "layout");
            Harness.True(sw.ElapsedMilliseconds < 1000, $"took {sw.ElapsedMilliseconds} ms");
        });

        Harness.Test("autosave round-trip works for a goals scenario", () =>
        {
            string temp = Path.Combine(Path.GetTempPath(), "mdview-goals-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new AutosaveStore(Path.Combine(temp, "store"));
                string path = Path.Combine(temp, "doc.md");
                Harness.True(store.Save(path, "# Draft\n\nBody\n"), "saved");
                Harness.True(store.TryLoad(path, out string loaded) && loaded == "# Draft\n\nBody\n", "loaded");
                store.Delete(path);
                Harness.False(store.TryLoad(path, out _), "deleted");
            }
            finally
            {
                if (Directory.Exists(temp))
                {
                    Directory.Delete(temp, true);
                }
            }
        });

        Harness.Test("text and surface everywhere keep WCAG contrast", () =>
        {
            Theme light = ThemeCatalog.Light;
            Theme dark = ThemeCatalog.Dark;
            Harness.True(Contrast(light.Colors.Text, light.Colors.Surface) >= 4.5, $"light {Contrast(light.Colors.Text, light.Colors.Surface):0.0}");
            Harness.True(Contrast(dark.Colors.Text, dark.Colors.Surface) >= 4.5, $"dark {Contrast(dark.Colors.Text, dark.Colors.Surface):0.0}");
            Harness.True(Contrast(light.Colors.Accent, light.Colors.Surface) >= 3.0, "light accent");
            Harness.True(Contrast(dark.Colors.Accent, dark.Colors.Surface) >= 3.0, "dark accent");
        });
    }

    private static bool HasEventAttribute(string html) =>
        Regex.IsMatch(html, "<[a-zA-Z][^>]*\\son[a-z]+\\s*=", RegexOptions.IgnoreCase, RegexTimeout);

    private static bool HasUnsafeUrl(string html) =>
        Regex.IsMatch(html, "(href|src)\\s*=\\s*\"\\s*(javascript|data:text/html)", RegexOptions.IgnoreCase, RegexTimeout);

    private static double Contrast(System.Drawing.Color a, System.Drawing.Color b)
    {
        double la = Luminance(a);
        double lb = Luminance(b);
        double high = Math.Max(la, lb);
        double low = Math.Min(la, lb);
        return (high + 0.05) / (low + 0.05);
    }

    private static double Luminance(System.Drawing.Color c)
    {
        static double Channel(byte value)
        {
            double s = value / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(c.R)) + (0.7152 * Channel(c.G)) + (0.0722 * Channel(c.B));
    }
}
