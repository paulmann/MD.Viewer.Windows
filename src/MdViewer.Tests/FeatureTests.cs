using System.Drawing;
using System.Text;
using System.Windows.Forms;
using MdViewer.App;
using MdViewer.Core.Markdown;
using MdViewer.Core.Text;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>Tests for the clipboard, encoding, navigation, statistics and navigation features.</summary>
public static class FeatureTests
{
    public static void Run()
    {
        CfHtmlTests();
        EncodingTests();
        CopyTests();
        NavigationTests();
        StatisticsTests();
        RecentTests();
        ExternalEditorTests();
        PortableTests();
    }


    private static MainForm CreateForm(Action<AppSettings>? configure = null)
    {
        var settings = new AppSettings { Theme = "auto", Mode = "rendered", Zoom = 1f, ReadingWidth = 720f, Outline = true };
        configure?.Invoke(settings);
        AppSettings.DirectoryOverride = Path.Combine(Path.GetTempPath(), "mdview-feature-" + Guid.NewGuid().ToString("N"));
        return new MainForm(settings);
    }

    private static string WriteTemp(string text, Encoding? encoding = null, string extension = ".md")
    {
        string path = Path.Combine(Path.GetTempPath(), "mdview-feature-" + Guid.NewGuid().ToString("N") + extension);
        File.WriteAllBytes(path, (encoding ?? new UTF8Encoding(false)).GetBytes(text));
        return path;
    }

    private static string WriteBytes(byte[] bytes)
    {
        string path = Path.Combine(Path.GetTempPath(), "mdview-feature-" + Guid.NewGuid().ToString("N") + ".md");
        File.WriteAllBytes(path, bytes);
        return path;
    }

    private static string ReadClipboardText()
    {
        for (int attempt = 0; attempt < 40; attempt++)
        {
            string value = Clipboard.GetText(TextDataFormat.UnicodeText);
            if (value.Length > 0)
            {
                return value;
            }

            Thread.Sleep(25);
        }

        return Clipboard.GetText(TextDataFormat.UnicodeText);
    }

    private static string ReadClipboardHtml()
    {
        for (int attempt = 0; attempt < 20; attempt++)
        {
            string value = Clipboard.GetText(TextDataFormat.Html);
            if (value.Length > 0)
            {
                return value;
            }

            Thread.Sleep(25);
        }

        return Clipboard.GetText(TextDataFormat.Html);
    }

    private static void CfHtmlTests()
    {
        Harness.Suite("cf_html");

        Harness.Test("full document offsets land on the fragment markers", () =>
        {
            MarkdownDocument doc = new MarkdownParser().Parse("# Привет\n\nМир **жирный**\n");
            string html = HtmlExporter.ToHtml(doc);
            string payload = CfHtml.FromDocument(html);
            Harness.True(payload.StartsWith("Version:0.9\r\n", StringComparison.Ordinal), "header version");
            Harness.True(CfHtml.TryParse(payload, out string context, out string fragment, out string? error), "parsed: " + error);
            Harness.Contains(context, "<!--StartFragment-->", "marker in context");
            Harness.Contains(context, "<!--EndFragment-->", "end marker in context");
            Harness.Contains(fragment, "Привет", "fragment contains Cyrillic");
            Harness.Contains(fragment, "<strong>жирный</strong>", "fragment is body HTML");
            Harness.NotContains(fragment, "StartFragment", "fragment excludes the marker");
        });

        Harness.Test("offsets are byte offsets with multibyte text before the body", () =>
        {
            string html = "<html><head><title>Тест</title></head><body><p>Привет, мир!</p></body></html>";
            string payload = CfHtml.FromDocument(html);
            Harness.True(CfHtml.TryParse(payload, out string context, out string fragment, out string? error), "parsed: " + error);
            Harness.Contains(context, "<title>Тест</title>", "context");
            Harness.Equal("<p>Привет, мир!</p>", fragment, "exact fragment");
        });

        Harness.Test("fragment payload carries only the body markup", () =>
        {
            MarkdownDocument doc = new MarkdownParser().Parse("# Heading\n\nParagraph\n");
            string fragment = HtmlExporter.ToHtmlFragment(doc);
            Harness.NotContains(fragment, "<html", "no html wrapper");
            Harness.NotContains(fragment, "<head>", "no head");
            Harness.Contains(fragment, "<h1", "heading markup");
            string payload = CfHtml.FromFragment(fragment);
            Harness.True(CfHtml.TryParse(payload, out string context, out string parsedFragment, out string? error), "parsed: " + error);
            Harness.NotContains(context, "<html", "still no html wrapper");
            Harness.Equal(fragment, parsedFragment, "fragment roundtrip");
        });

        Harness.Test("HTML export escapes text and attribute values", () =>
        {
            string md = "# <script>alert(1)</script>\n\n[click](https://example.com/?a=1&b=\"2\" \"ti<t>le\")\n\n![alt\"<img src=x>](pic.png \"t\")\n";
            MarkdownDocument doc = new MarkdownParser().Parse(md);
            string html = HtmlExporter.ToHtml(doc);
            Harness.NotContains(html, "<script>alert(1)</script>", "raw script not emitted");
            Harness.Contains(html, "&lt;script&gt;", "escaped heading");
            Harness.Contains(html, "&quot;", "attribute quotes escaped");
            Harness.NotContains(html, "alt=\"alt\"<img", "alt injection escaped");
        });
    }

    private static void EncodingTests()
    {
        Harness.Suite("encodings");

        Harness.Test("UTF-8 with BOM is detected and stripped", () =>
        {
            byte[] bytes = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("Привет")];
            TextFileContent content = TextFile.Decode(bytes);
            Harness.Equal(TextEncodingKind.Utf8Bom, content.Encoding, "kind");
            Harness.Equal("Привет", content.Text, "text");
        });

        Harness.Test("UTF-16 LE with BOM is detected", () =>
        {
            byte[] bytes = [0xFF, 0xFE, .. Encoding.Unicode.GetBytes("Привет")];
            TextFileContent content = TextFile.Decode(bytes);
            Harness.Equal(TextEncodingKind.Utf16LE, content.Encoding, "kind");
            Harness.Equal("Привет", content.Text, "text");
        });

        Harness.Test("UTF-16 BE with BOM is detected", () =>
        {
            byte[] bytes = [0xFE, 0xFF, .. Encoding.BigEndianUnicode.GetBytes("Привет")];
            TextFileContent content = TextFile.Decode(bytes);
            Harness.Equal(TextEncodingKind.Utf16BE, content.Encoding, "kind");
            Harness.Equal("Привет", content.Text, "text");
        });

        Harness.Test("strict UTF-8 without BOM is detected", () =>
        {
            TextFileContent content = TextFile.Decode(Encoding.UTF8.GetBytes("Привет, мир"));
            Harness.Equal(TextEncodingKind.Utf8, content.Encoding, "kind");
            Harness.Equal("Привет, мир", content.Text, "text");
        });

        Harness.Test("Windows-1251 Russian bytes decode as 1251", () =>
        {
            byte[] bytes = [0xCF, 0xF0, 0xE8, 0xE2, 0xE5, 0xF2]; // Привет

            // decode as cp1251 without a provider is impossible, so use the TextFile encoder
            byte[] encoded = TextFile.Encode("Привет", TextEncodingKind.Windows1251);
            Harness.Equal(bytes.Length, encoded.Length, "byte count");
            TextFileContent content = TextFile.Decode(encoded);
            Harness.Equal(TextEncodingKind.Windows1251, content.Encoding, "kind");
            Harness.Equal("Привет", content.Text, "text");
            Harness.True(TextFile.CyrillicByteShare(encoded) > 0.9, "cyrillic share");
        });

        Harness.Test("broken UTF-8 falls back to Windows-1251", () =>
        {
            // A cp1251 word plus a stray 0xFF byte cannot be valid UTF-8.
            byte[] bytes = [0xCF, 0xF0, 0xE8, 0xE2, 0xE5, 0xF2, 0xFF, 0x20, 0xEC, 0xE8, 0xF0];
            TextFileContent content = TextFile.Decode(bytes);
            Harness.Equal(TextEncodingKind.Windows1251, content.Encoding, "kind");
            Harness.True(content.Text.StartsWith("Привет", StringComparison.Ordinal), "starts with Привет");
            Harness.True(content.Text.Contains(' '), "keeps the space");
        });

        Harness.Test("save roundtrip preserves encoding and BOM", () =>
        {
            string text = "Строка 1\r\nСтрока 2 — «кавычки»\r\n";
            foreach (TextEncodingKind kind in new[] { TextEncodingKind.Utf8, TextEncodingKind.Utf8Bom, TextEncodingKind.Utf16LE, TextEncodingKind.Utf16BE, TextEncodingKind.Windows1251 })
            {
                string path = Path.Combine(Path.GetTempPath(), "mdview-enc-" + Guid.NewGuid().ToString("N") + ".md");
                try
                {
                    TextFile.Save(path, text, kind);
                    byte[] bytes = File.ReadAllBytes(path);
                    TextFileContent read = TextFile.Decode(bytes);
                    Harness.Equal(kind, read.Encoding, "kind " + kind);
                    Harness.Equal(text, read.Text, "roundtrip " + kind);
                    Harness.Equal(0, Directory.GetFiles(Path.GetDirectoryName(path)!, Path.GetFileName(path) + ".*.tmp").Length, "no temp left");
                }
                finally
                {
                    File.Delete(path);
                }
            }
        });

        Harness.Test("a cp1251 document opens with its real encoding and saves back unchanged", () =>
        {
            byte[] bytes = TextFile.Encode("# Заголовок\n\nТекст документа\n", TextEncodingKind.Windows1251);
            string path = WriteBytes(bytes);
            try
            {
                using MainForm form = CreateForm();
                form.OpenFile(path);
                Harness.Equal("Windows-1251", form.ActiveEncoding, "status encoding");
                Harness.True(form.ActiveText.StartsWith("# Заголовок", StringComparison.Ordinal), "decoded text");
                Harness.True(form.SaveActiveDocument(), "saved");
                Harness.Equal(bytes.Length, new FileInfo(path).Length, "same byte length");
                Harness.True(File.ReadAllBytes(path).SequenceEqual(bytes), "same bytes");
            }
            finally
            {
                File.Delete(path);
            }
        });

        Harness.Test("forced reload re-decodes the bytes as the chosen encoding", () =>
        {
            string path = WriteBytes(TextFile.Encode("Привет", TextEncodingKind.Windows1251));
            try
            {
                using MainForm form = CreateForm();
                form.OpenFile(path);
                Harness.Equal("Windows-1251", form.ActiveEncoding, "autodetected");
                form.ReloadActiveAs(TextEncodingKind.Utf8);
                Harness.Equal("UTF-8", form.ActiveEncoding, "override");
                Harness.False(form.ActiveText == "Привет", "wrong decode visible");
            }
            finally
            {
                File.Delete(path);
            }
        });
    }

    private static void CopyTests()
    {
        Harness.Suite("copy");

        Harness.Test("without a document copying is refused", () =>
        {
            using MainForm form = CreateForm();
            Harness.False(form.CopyAsMarkdown(), "markdown refused");
            Harness.False(form.CopyHtml(), "html refused");
            Harness.False(form.CopyHtmlFragment(), "fragment refused");
        });

        Harness.Test("copy as Markdown puts the source text in the clipboard", () =>
        {
            string text = "# Title\n\nBody with *emphasis*.\n";
            string path = WriteTemp(text);
            try
            {
                using MainForm form = CreateForm();
                form.OpenFile(path);
                Harness.True(form.CopyAsMarkdown(), "copied");
                Harness.Equal(text, ReadClipboardText(), "clipboard text");
            }
            finally
            {
                File.Delete(path);
            }
        });

        Harness.Test("copy as HTML puts CF_HTML and UnicodeText on the clipboard", () =>
        {
            string path = WriteTemp("# Заголовок\n\nТекст\n");
            try
            {
                using MainForm form = CreateForm();
                form.OpenFile(path);
                Harness.True(form.CopyHtml(), "copied: " + form.LastToast);
                string html = ReadClipboardHtml();
                Harness.True(CfHtml.TryParse(html, out _, out string fragment, out string? error), "valid CF_HTML: " + error);
                Harness.Contains(fragment, "Заголовок", "fragment text");
                string unicode = ReadClipboardText();
                Harness.Contains(unicode, "<!DOCTYPE html>", "full document as UnicodeText");
                Harness.Contains(unicode, "Заголовок", "UnicodeText has the content");
            }
            finally
            {
                File.Delete(path);
            }
        });

        Harness.Test("copy HTML fragment carries no html/head wrapper", () =>
        {
            string path = WriteTemp("# Fragment\n\nText\n");
            try
            {
                using MainForm form = CreateForm();
                form.OpenFile(path);
                Harness.True(form.CopyHtmlFragment(), "copied: " + form.LastToast);
                string payload = ReadClipboardHtml();
                Harness.True(CfHtml.TryParse(payload, out _, out string fragment, out string? error), "valid CF_HTML: " + error);
                Harness.Contains(fragment, "<h1", "heading");
                Harness.NotContains(fragment, "<html", "no html wrapper");
                Harness.Equal(fragment, ReadClipboardText(), "UnicodeText is the fragment");
            }
            finally
            {
                File.Delete(path);
            }
        });
    }

    private static void NavigationTests()
    {
        Harness.Suite("navigation history");

        Harness.Test("consecutive identical positions collapse", () =>
        {
            var history = new NavigationHistory();
            Harness.True(history.Push(new NavEntry(1)), "first");
            Harness.False(history.Push(new NavEntry(1)), "same collapsed");
            Harness.True(history.Push(new NavEntry(1, Anchor: "intro")), "different");
            Harness.Equal(2, history.Count, "count");
        });

        Harness.Test("depth never exceeds 100", () =>
        {
            var history = new NavigationHistory();
            for (int i = 0; i < 150; i++)
            {
                history.Push(new NavEntry(1, Line: i + 1));
            }

            Harness.Equal(NavigationHistory.MaxDepth, history.Count, "capped");
            int back = 0;
            while (history.TryBack(out _))
            {
                back++;
            }

            Harness.Equal(99, back, "99 steps back");
        });

        Harness.Test("a new push after going back drops the forward branch", () =>
        {
            var history = new NavigationHistory();
            history.Push(new NavEntry(1, Line: 1));
            history.Push(new NavEntry(1, Line: 2));
            history.Push(new NavEntry(1, Line: 3));
            Harness.True(history.TryBack(out NavEntry? back), "back");
            Harness.Equal(2, back!.Line ?? -1, "line 2");
            Harness.True(history.Push(new NavEntry(1, Line: 9)), "new branch");
            Harness.False(history.CanGoForward, "forward dropped");
            Harness.Equal(9, history.Current!.Line ?? -1, "current");
        });

        Harness.Test("back and forward walk opened files", () =>
        {
            string first = WriteTemp("# One\n");
            string second = WriteTemp("# Two\n");
            try
            {
                using MainForm form = CreateForm();
                form.OpenFile(first);
                form.OpenFile(second);
                Harness.True(form.GoBack(), "back");
                Harness.Equal(first, form.ActivePath ?? string.Empty, "active is first");
                Harness.True(form.GoForward(), "forward");
                Harness.Equal(second, form.ActivePath ?? string.Empty, "active is second");
            }
            finally
            {
                File.Delete(first);
                File.Delete(second);
            }
        });
    }

    private static void StatisticsTests()
    {
        Harness.Suite("statistics");

        Harness.Test("document statistics count words, characters, blocks and images", () =>
        {
            string md = "# Title\n\nOne two three.\n\n```cs\ncode line\n```\n\n![alt](pic.png)\n";
            MarkdownDocument doc = new MarkdownParser().Parse(md);
            DocumentStatistics stats = DocumentStatistics.FromDocument(doc);
            Harness.Equal(1, stats.Headings, "headings");
            Harness.Equal(1, stats.CodeBlocks, "code blocks");
            Harness.Equal(1, stats.Images, "images");
            Harness.Equal(doc.WordCount, stats.Words, "words match parser");
            Harness.Equal(doc.Source.Text.Length, stats.Characters, "characters with spaces");
            Harness.True(stats.CharactersNoSpaces < stats.Characters, "no spaces is smaller");
            Harness.Equal(1, stats.ReadingMinutes, "short doc is one minute");
        });

        Harness.Test("400 words take two minutes", () =>
        {
            string md = string.Join(' ', Enumerable.Repeat("word", 400));
            DocumentStatistics stats = DocumentStatistics.FromText(md);
            Harness.Equal(400, stats.Words, "words");
            Harness.Equal(2, stats.ReadingMinutes, "minutes");
        });

        Harness.Test("the form exposes statistics for the opened document", () =>
        {
            string path = WriteTemp("# T\n\ntext text\n");
            try
            {
                using MainForm form = CreateForm();
                form.OpenFile(path);
                DocumentStatistics stats = form.CurrentStatistics();
                Harness.Equal(1, stats.Headings, "heading count");
                Harness.True(stats.Words > 0, "words");
            }
            finally
            {
                File.Delete(path);
            }
        });
    }

    private static void RecentTests()
    {
        Harness.Suite("recent files");

        Harness.Test("recent list is newest first, deduplicated and capped at ten", () =>
        {
            var settings = new AppSettings();
            for (int i = 0; i < 12; i++)
            {
                settings.AddRecent($@"C:\docs\{i}.md");
            }

            Harness.Equal(10, settings.Recent.Count, "cap");
            Harness.Equal(@"C:\docs\11.md", settings.Recent[0], "newest first");
            settings.AddRecent(@"C:\docs\5.md");
            Harness.Equal(10, settings.Recent.Count, "still ten");
            Harness.Equal(@"C:\docs\5.md", settings.Recent[0], "moved to front");
            Harness.Equal(1, settings.Recent.Count(p => p == @"C:\docs\5.md"), "one copy");
        });

        Harness.Test("missing recent files are skipped silently", () =>
        {
            string existing = WriteTemp("# Recent\n");
            try
            {
                var visible = RecentFiles.Visible([@"C:\definitely-missing\gone.md", existing]);
                Harness.Equal(1, visible.Count, "only existing");
                Harness.Equal(existing, visible[0], "existing path");
            }
            finally
            {
                File.Delete(existing);
            }
        });
    }

    private static void ExternalEditorTests()
    {
        Harness.Suite("external editor");

        Harness.Test("system association is the default", () =>
        {
            System.Diagnostics.ProcessStartInfo start = ExternalEditor.StartInfo(@"C:\docs\file with spaces.md", string.Empty);
            Harness.True(start.UseShellExecute, "shell execute");
            Harness.Equal(@"C:\docs\file with spaces.md", start.FileName, "file as target");
        });

        Harness.Test("a configured command gets the path as one argument", () =>
        {
            System.Diagnostics.ProcessStartInfo start = ExternalEditor.StartInfo(@"C:\docs\a ""quoted"" file.md", @"C:\Tools\editor.exe");
            Harness.False(start.UseShellExecute, "direct start");
            Harness.Equal(@"C:\Tools\editor.exe", start.FileName, "command");
            Harness.Equal(1, start.ArgumentList.Count, "one arg");
            Harness.Equal(@"C:\docs\a ""quoted"" file.md", start.ArgumentList[0], "path intact");
        });
    }

    private static void PortableTests()
    {
        Harness.Suite("portable");

        Harness.Test("--portable points settings at the executable folder", () =>
        {
            try
            {
                AppSettings.ConfigurePortable(true);
                Harness.True(AppSettings.Portable, "portable flag");
                Harness.Equal(AppContext.BaseDirectory, AppSettings.SettingsDirectory, "settings dir");
                Harness.Contains(AppSettings.SettingsSource, "--portable", "source");
            }
            finally
            {
                AppSettings.ConfigurePortable(false);
            }
        });

        Harness.Test("a corrupt settings file falls back to defaults", () =>
        {
            string dir = Path.Combine(Path.GetTempPath(), "mdview-settings-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                File.WriteAllText(Path.Combine(dir, "settings.json"), "{ not json");
                AppSettings.DirectoryOverride = dir;
                AppSettings settings = AppSettings.Load();
                Harness.Equal("auto", settings.Theme, "default theme");
            }
            finally
            {
                AppSettings.DirectoryOverride = null;
                Directory.Delete(dir, recursive: true);
            }
        });
    }
}
