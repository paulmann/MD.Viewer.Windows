using System.Text;
using MdViewer.App;
using MdViewer.Core.Markdown;
using MdViewer.Render;

namespace MdViewer.Tests;

/// <summary>Stretch goals: direct PDF export and the Ctrl+K command palette model.</summary>
public static class StretchTests
{
    public static void Run()
    {
        PdfTests();
        PaletteTests();
    }


    private static string WriteTemp(string text)
    {
        string path = Path.Combine(Path.GetTempPath(), "mdview-stretch-" + Guid.NewGuid().ToString("N") + ".md");
        File.WriteAllText(path, text);
        return path;
    }

    private static void PdfTests()
    {
        Harness.Suite("pdf export");

        Harness.Test("PDF writer emits a valid header, xref and image pages", () =>
        {
            string md = "# PDF Title\n\n" + string.Join("\n\n", Enumerable.Range(0, 45).Select(i => $"Paragraph {i} with enough words to wrap across the page and fill the sheet."));
            MarkdownDocument doc = new MarkdownParser().Parse(md);
            byte[] pdf = PdfExporter.ToPdf(doc);
            string text = Encoding.ASCII.GetString(pdf);
            Harness.True(text.StartsWith("%PDF-1.4", StringComparison.Ordinal), "header");
            Harness.Contains(text, "/Type /Catalog", "catalog");
            Harness.Contains(text, "/DCTDecode", "jpeg image");
            Harness.Contains(text, "%%EOF", "trailer");

            int countIndex = text.IndexOf("/Count ", StringComparison.Ordinal);
            Harness.True(countIndex >= 0, "page count present");
            int space = countIndex + "/Count ".Length;
            int end = text.IndexOf(' ', space);
            string countText = text[space..end];
            Harness.True(int.TryParse(countText, out int pages) && pages >= 2, "multi-page document: " + countText);
            int pageObjects = CountOccurrences(text, "/Type /Page ");
            Harness.Equal(pages, pageObjects, "page objects match /Count");

            int startxref = text.LastIndexOf("startxref", StringComparison.Ordinal);
            Harness.True(startxref > 0, "startxref");
            string[] tail = text[(startxref + "startxref".Length)..].Split('\n', StringSplitOptions.RemoveEmptyEntries);
            Harness.True(int.TryParse(tail[0].Trim(), out int xrefOffset), "xref offset number");
            Harness.True(xrefOffset > 0 && xrefOffset < pdf.Length, "xref offset in range");
            Harness.Equal("xref", Encoding.ASCII.GetString(pdf, xrefOffset, 4), "xref offset points at the table");
        });

        Harness.Test("a one-page document has exactly one page", () =>
        {
            byte[] pdf = PdfExporter.ToPdf(new MarkdownParser().Parse("# One\n\nShort text."));
            string text = Encoding.ASCII.GetString(pdf);
            Harness.Contains(text, "/Count 1", "one page");
            Harness.Equal(1, CountOccurrences(text, "/Type /Page "), "page object");
        });
    }

    private static int CountOccurrences(string haystack, string needle)
    {
        int count = 0;
        int index = 0;
        while ((index = haystack.IndexOf(needle, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += needle.Length;
        }

        return count;
    }

    private static void PaletteTests()
    {
        Harness.Suite("command palette");

        Harness.Test("filter matches title and detail, case-insensitively, all terms", () =>
        {
            var model = new CommandPaletteModel(
            [
                new PaletteItem("Copy as HTML", "Ctrl+Shift+H", () => { }),
                new PaletteItem("Copy as Markdown", "Ctrl+Shift+C", () => { }),
                new PaletteItem("Open…", "Ctrl+O", () => { }),
                new PaletteItem("Heading", "H1 · 3", () => { }),
            ]);

            Harness.Equal(4, model.Filter(string.Empty).Count, "empty query returns everything");
            Harness.Equal(1, model.Filter("copy html").Count, "two terms");
            Harness.Equal("Copy as HTML", model.Filter("HTML")[0].Title, "case-insensitive");
            Harness.Equal(2, model.Filter("copy").Count, "prefix shared");
            Harness.Equal(0, model.Filter("zzz").Count, "no match");
            Harness.Equal(2, model.Filter(string.Empty, limit: 2).Count, "limit");
        });

        Harness.Test("palette includes headings, commands and recent files of the open document", () =>
        {
            string path = WriteTemp("# Alpha Heading\n\nSome text\n\n## Beta Heading\n");
            try
            {
                var settings = new AppSettings { Theme = "auto", Mode = "rendered", Zoom = 1f, ReadingWidth = 720f, Outline = true };
                AppSettings.DirectoryOverride = Path.Combine(Path.GetTempPath(), "mdview-palette-" + Guid.NewGuid().ToString("N"));
                using var form = new MainForm(settings);
                form.OpenFile(path);
                List<PaletteItem> items = form.BuildPaletteItems();
                Harness.True(items.Any(i => i.Title == "Alpha Heading" && i.Detail.StartsWith("H1", StringComparison.Ordinal)), "first heading");
                Harness.True(items.Any(i => i.Title == "Beta Heading" && i.Detail.StartsWith("H2", StringComparison.Ordinal)), "second heading");
                Harness.True(items.Any(i => i.Title == L.T("menu.stats")), "statistics command");
                Harness.True(items.Any(i => i.Detail == path), "recent file entry");
                var model = new CommandPaletteModel(items);
                Harness.True(model.Filter("beta").Count >= 1, "heading filter");
            }
            finally
            {
                File.Delete(path);
            }
        });
    }
}
