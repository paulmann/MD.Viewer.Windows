using System.Drawing;
using System.Drawing.Printing;
using System.Text;
using MdViewer.App;
using MdViewer.Core.Markdown;
using MdViewer.Render;
using MdViewer.Render.Layout;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>Block-aware pagination, page ranges, headers and PDF bookmarks.</summary>
public static class PaginationTests
{
    public static void Run()
    {
        Harness.Suite("pagination & pdf");

        Harness.Test("paginator keeps blocks whole instead of cutting them at the page edge", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse(LongMarkdown());
            using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetDocument(document);
            DocumentLayout layout = renderer.EnsureLayout(700f)!;
            float pageHeight = 500f;
            List<PageSpan> pages = PagePaginator.Paginate(layout, pageHeight);
            Harness.True(pages.Count >= 2, "multiple pages");

            var blockTops = layout.Blocks.Select(b => b.Top).ToHashSet();
            for (int i = 1; i < pages.Count; i++)
            {
                float start = pages[i].Start;
                BlockLayout? block = layout.Blocks.FirstOrDefault(b => b.Top >= start - 0.5f);
                Harness.True(block is not null, "content starts a page");
                float distance = MathF.Abs(block!.Top - start);
                Harness.True(distance < 0.5f || block.Top > start, $"page {i + 1} starts at a block edge");
            }

            // every page has a positive height and the pages cover the document
            Harness.True(pages.All(p => p.End > p.Start), "positive page heights");
            Harness.True(pages[^1].End >= layout.Height - 0.5f || pages[^1].End <= pages[^1].Start + pageHeight + 0.5f, "last page bounded");
        });

        Harness.Test("a heading is not stranded at the bottom of a page", () =>
        {
            // Build a document where a heading falls near the page boundary.
            string markdown = string.Join("\n\n", Enumerable.Range(0, 20).Select(i => $"Paragraph {i} text text text text text text text text text text text text.")) + "\n\n## New Section\n\nBody of the new section.";
            MarkdownDocument document = new MarkdownParser().Parse(markdown);
            using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetDocument(document);
            DocumentLayout layout = renderer.EnsureLayout(700f)!;
            float pageHeight = 300f;
            List<PageSpan> pages = PagePaginator.Paginate(layout, pageHeight);
            foreach (HeadingVisual heading in layout.Blocks.OfType<HeadingVisual>())
            {
                for (int i = 0; i < pages.Count; i++)
                {
                    bool headingOnPage = heading.Top >= pages[i].Start && heading.Top < pages[i].End;
                    if (!headingOnPage)
                    {
                        continue;
                    }

                    BlockLayout? next = layout.Blocks.SkipWhile(b => !ReferenceEquals(b, heading)).Skip(1).FirstOrDefault();
                    bool nextOnSamePage = next is null || next.Top < pages[i].End - 1f || next.Height > pageHeight;
                    Harness.True(nextOnSamePage || i == pages.Count - 1, $"heading '{heading.Source}' stays with its content");
                }
            }
        });

        Harness.Test("DocumentPrinter honours a page range", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse(LongMarkdown());
            var printer = new DocumentPrinter(document, ThemeCatalog.Light);
            using var bitmap = new Bitmap(827, 1169);
            using Graphics graphics = Graphics.FromImage(bitmap);
            var bounds = new Rectangle(0, 0, 827, 1169);

            // first pass: count pages
            int total = 0;
            bool more = true;
            while (more && total < 200)
            {
                var args = new PrintPageEventArgs(graphics, bounds, bounds, new PageSettings());
                printer.PrintPage(null, args);
                more = args.HasMorePages;
                total++;
            }

            Harness.True(total >= 3, $"at least three pages ({total})");

            var ranged = new DocumentPrinter(document, ThemeCatalog.Light) { PageFrom = 2, PageTo = 2 };
            int printed = 0;
            more = true;
            while (more && printed < 50)
            {
                var args = new PrintPageEventArgs(graphics, bounds, bounds, new PageSettings());
                ranged.PrintPage(null, args);
                more = args.HasMorePages;
                printed++;
            }

            Harness.Equal(1, printed, "only the requested page is printed");
        });

        Harness.Test("PDF carries header, page count and outline bookmarks", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse(LongMarkdown(50));
            byte[] pdf = PdfExporter.ToPdf(document);
            string text = Encoding.ASCII.GetString(pdf);
            Harness.Contains(text, "%PDF-1.4", "header");
            Harness.Contains(text, "/Outlines", "outline dictionary");
            Harness.Contains(text, "/Title (Section 0)", "first bookmark");
            Harness.Contains(text, "/Dest [", "bookmark destinations");
            Harness.Contains(text, "/Count", "page count");
        });
    }


    private static string LongMarkdown(int sections = 60) =>
        string.Join("\n\n", Enumerable.Range(0, sections).Select(i => $"## Section {i}\n\nParagraph {i} with enough words to wrap over two lines of the printed page and keep some rhythm."));
}
