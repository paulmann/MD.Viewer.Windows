using System.Drawing;
using System.Drawing.Printing;
using MdViewer.App;
using MdViewer.Core.Markdown;
using MdViewer.Render;
using MdViewer.Render.Layout;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

public static class PrintTests
{
    public static void Run()
    {
        Harness.Suite("print");

        Harness.Test("paginates a long document into several pages", () =>
        {
            string markdown = string.Join("\n\n", Enumerable.Range(0, 120).Select(i => $"## Section {i}\n\nParagraph {i} with some text to fill the line and wrap a little."));
            MarkdownDocument document = new MarkdownParser().Parse(markdown);
            var printer = new DocumentPrinter(document, ThemeCatalog.Light);

            using var document_ = new PrintDocument();
            using var bitmap = new Bitmap(827, 1169);
            using Graphics graphics = Graphics.FromImage(bitmap);
            var bounds = new Rectangle(0, 0, 827, 1169);

            int pages = 0;
            bool more = true;
            while (more && pages < 400)
            {
                var args = new PrintPageEventArgs(graphics, bounds, bounds, new PageSettings());
                printer.PrintPage(null, args);
                more = args.HasMorePages;
                pages++;
            }

            Harness.True(pages >= 2, $"pages={pages}");
            Harness.True(pages < 400, "pagination terminates");
        });

        Harness.Test("short document fits on one page", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse("# Title\n\nOne line.");
            var printer = new DocumentPrinter(document, ThemeCatalog.Light);
            using var bitmap = new Bitmap(827, 1169);
            using Graphics graphics = Graphics.FromImage(bitmap);
            var bounds = new Rectangle(0, 0, 827, 1169);
            var args = new PrintPageEventArgs(graphics, bounds, bounds, new PageSettings());
            printer.PrintPage(null, args);
            Harness.False(args.HasMorePages, "single page");
        });

        Harness.Test("print preview paginates and navigates the rendered pages", () =>
        {
            string markdown = string.Join("\n\n", Enumerable.Range(0, 120).Select(i => $"## Section {i}\n\nParagraph {i} with some text to fill the line and wrap a little."));
            MarkdownDocument document = new MarkdownParser().Parse(markdown);
            using var preview = new PrintPreviewWindow("preview.md", document, ThemeCatalog.Light);

            Harness.True(preview.PageCount >= 2, $"pages={preview.PageCount}");
            Harness.Equal(1, preview.CurrentPage, "starts on page 1");
            preview.NextPage();
            Harness.Equal(2, preview.CurrentPage, "next page");
            preview.PreviousPage();
            Harness.Equal(1, preview.CurrentPage, "previous page");
            preview.GoToPage(preview.PageCount + 50);
            Harness.Equal(preview.PageCount, preview.CurrentPage, "clamps to the last page");
            preview.GoToPage(0);
            Harness.Equal(1, preview.CurrentPage, "clamps to the first page");
            Harness.True(preview.Geometry.PageBounds.Width >= 48 && preview.Geometry.PageBounds.Height >= 48, "page geometry");
            Harness.True(preview.Geometry.MarginBounds.Width > 0 && preview.Geometry.MarginBounds.Height > 0, "margin geometry");
            preview.FitWidthMode = true;
            Harness.True(preview.FitWidthMode, "fit width toggle");
            preview.FitWidthMode = false;
            Harness.False(preview.FitWidthMode, "fit page toggle");
        });

        Harness.Test("print preview validates the page range", () =>
        {
            string markdown = string.Join("\n\n", Enumerable.Range(0, 120).Select(i => $"## Section {i}\n\nParagraph {i} with enough text to wrap over a couple of printed pages."));
            using var preview = new PrintPreviewWindow("range.md", new MarkdownParser().Parse(markdown), ThemeCatalog.Light);
            Harness.True(preview.PageCount >= 3, $"at least three pages ({preview.PageCount})");

            preview.RangeMode = false;
            Harness.True(preview.TryValidateRange(out int from, out int to), "all pages are valid");
            Harness.Equal(1, from, "range starts at 1");
            Harness.Equal(preview.PageCount, to, "range ends at the last page");

            preview.SetPageRange("2", "3");
            Harness.True(preview.TryValidateRange(out from, out to), "explicit range valid");
            Harness.Equal(2, from, "range from");
            Harness.Equal(3, to, "range to");

            preview.SetPageRange("3", "2");
            Harness.False(preview.TryValidateRange(out _, out _), "reversed range rejected");
            Harness.True(preview.PreviewError.Length > 0, "error reported");

            preview.SetPageRange("0", "1");
            Harness.False(preview.TryValidateRange(out _, out _), "zero page rejected");

            preview.SetPageRange("1", (preview.PageCount + 1).ToString());
            Harness.False(preview.TryValidateRange(out _, out _), "past the end rejected");

            preview.SetPageRange("abc", "1");
            Harness.False(preview.TryValidateRange(out _, out _), "non-numeric range rejected");
        });

        Harness.Test("DocumentPrinter renders a preview page with content", () =>
        {
            string markdown = "# Preview\n\n" + string.Join("\n\n", Enumerable.Range(0, 40).Select(i => $"Paragraph {i} with text."));
            MarkdownDocument document = new MarkdownParser().Parse(markdown);
            using var printer = new DocumentPrinter(document, ThemeCatalog.Light);
            PrintPageGeometry geometry = PrintPageGeometry.Resolve(null);
            int count = printer.Prepare(geometry.MarginBounds);
            Harness.True(count >= 2, $"pages={count}");
            Harness.Equal(count, printer.TotalPages, "total pages");

            using var bitmap = new Bitmap(geometry.PageBounds.Width, geometry.PageBounds.Height);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.Clear(Color.White);
                printer.RenderPage(g, geometry.MarginBounds, 0);
            }

            int ink = 0;
            for (int y = 0; y < bitmap.Height; y += 6)
            {
                for (int x = 0; x < bitmap.Width; x += 6)
                {
                    Color pixel = bitmap.GetPixel(x, y);
                    if (pixel.R < 245 || pixel.G < 245 || pixel.B < 245)
                    {
                        ink++;
                    }
                }
            }

            Harness.True(ink > 10, $"ink samples={ink}");
            using Graphics outOfRange = Graphics.FromImage(bitmap);
            printer.RenderPage(outOfRange, geometry.MarginBounds, -1);
            printer.RenderPage(outOfRange, geometry.MarginBounds, count);
        });

        Harness.Test("a page ends at its pagination boundary without bleeding the next page", () =>
        {
            string markdown = string.Join("\n\n", Enumerable.Range(0, 26).Select(i => $"Paragraph {i} with enough words to wrap over two lines of a printed page and keep some rhythm."))
                + "\n\n```\n" + string.Join("\n", Enumerable.Range(0, 90).Select(i => $"code line {i}")) + "\n```\n";
            MarkdownDocument document = new MarkdownParser().Parse(markdown);
            PrintPageGeometry geometry = PrintPageGeometry.Resolve(null);

            using var probe = new MarkdownRenderer(ThemeCatalog.Light.WithScale(1f), 100f / 96f);
            probe.SetDocument(document);
            DocumentLayout layout = probe.EnsureLayout(geometry.MarginBounds.Width)!;
            List<PageSpan> pages = PagePaginator.Paginate(layout, geometry.MarginBounds.Height);
            Harness.True(pages.Count >= 2, $"pages={pages.Count}");
            float pageEnd = pages[0].End;
            Harness.True(
                pageEnd < geometry.MarginBounds.Height - 20f,
                $"first page ends early ({pageEnd:0.#}/{geometry.MarginBounds.Height})");

            using var printer = new DocumentPrinter(document, ThemeCatalog.Light);
            using var bitmap = new Bitmap(geometry.PageBounds.Width, geometry.PageBounds.Height);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.Clear(Color.White);
                printer.RenderPage(g, geometry.MarginBounds, 0);
            }

            int bleed = 0;
            int top = Math.Max(0, geometry.MarginBounds.Top + (int)MathF.Ceiling(pageEnd) + 2);
            int bottom = geometry.MarginBounds.Top + geometry.MarginBounds.Height;
            for (int y = top; y < bottom; y += 2)
            {
                for (int x = geometry.MarginBounds.Left + 2; x < geometry.MarginBounds.Right - 2; x += 4)
                {
                    Color pixel = bitmap.GetPixel(x, y);
                    if (pixel.R < 245 || pixel.G < 245 || pixel.B < 245)
                    {
                        bleed++;
                    }
                }
            }

            Harness.Equal(0, bleed, "nothing is painted below the page boundary");
        });

        Harness.Test("print preview exposes orientation, paper, colour, duplex and print-to-file settings", () =>
        {
            string markdown = "# Settings\n\n" + string.Join("\n\n", Enumerable.Range(0, 30).Select(i => $"Paragraph {i} with enough text to wrap over a few lines of a printed page."));
            using var preview = new PrintPreviewWindow("settings.md", new MarkdownParser().Parse(markdown), ThemeCatalog.Light);

            if (preview.Printers.Count > 0)
            {
                preview.SetLandscape(false);
                int portraitW = preview.Geometry.PageBounds.Width;
                int portraitH = preview.Geometry.PageBounds.Height;
                preview.SetLandscape(true);
                Harness.True(preview.Landscape, "landscape selected");
                Harness.Equal(portraitH, preview.Geometry.PageBounds.Width, "landscape swaps page width");
                Harness.Equal(portraitW, preview.Geometry.PageBounds.Height, "landscape swaps page height");
                preview.SetLandscape(false);
                Harness.False(preview.Landscape, "portrait selected again");
                Harness.Equal(portraitW, preview.Geometry.PageBounds.Width, "portrait restores width");

                Harness.True(preview.PaperSizeCount >= 1, "paper sizes offered");
                if (preview.PaperSizeCount >= 2)
                {
                    preview.SelectPaperSize(preview.PaperSizeCount - 1);
                    Harness.True(
                        preview.Geometry.PageBounds.Width > 0 && preview.Geometry.PageBounds.Height > 0,
                        "paper switch keeps a valid page");
                }
            }

            preview.SetColorMode(2);
            Harness.Equal(2, preview.ColorMode, "monochrome mode");
            preview.SetColorMode(0);
            Harness.Equal(0, preview.ColorMode, "auto colour mode");

            preview.Collate = true;
            Harness.True(preview.Collate, "collate on");
            preview.Collate = false;
            Harness.False(preview.Collate, "collate off");

            preview.SetPrintToFilePath(Path.Combine(Path.GetTempPath(), "mdview-print-test.prn"));
            Harness.True(preview.PrintToFile, "print to file on");
            Harness.Contains(preview.PrintFilePath, "mdview-print-test.prn", "file path kept");
            Harness.Equal(0, preview.PreviewError.Length, "no error for a valid print-to-file path");

            if (preview.CanDuplex)
            {
                preview.SetDuplexMode(1);
                Harness.Equal(1, preview.DuplexMode, "duplex long edge");
                preview.SetDuplexMode(0);
                Harness.Equal(0, preview.DuplexMode, "duplex off");
            }
        });

        Harness.Test("page setup keeps the chosen printer and --print help describes the preview", () =>
        {
            string help = LaunchOptions.HelpText();
            Harness.Contains(help, "open the print preview", "help describes the preview");
            Harness.NotContains(help, "print preview and print", "help does not promise automatic printing");

            using var preview = new PrintPreviewWindow("adopt.md", new MarkdownParser().Parse("# Adopt\n\nText."), ThemeCatalog.Light);
            if (preview.Printers.Count > 0)
            {
                string target = preview.Printers.Count > 1 ? preview.Printers[1] : preview.Printers[0];
                Harness.True(preview.AdoptPrinter(target), "printer adopted");
                Harness.Equal(target, preview.SelectedPrinter, "selection follows the adopted printer");
                Harness.True(preview.AdoptPrinter(preview.Printers[0]), "first printer adopted back");
                Harness.Equal(preview.Printers[0], preview.SelectedPrinter, "selection restored");
            }
            else
            {
                Harness.True(preview.AdoptPrinter("no such printer") == false, "adoption without printers fails cleanly");
            }
        });

        Harness.Test("print preview labels exist in all six languages", () =>
        {
            string[] keys =
            [
                "print.preview.title", "print.printer", "print.pageSetup", "print.fitPage", "print.fitWidth",
                "print.allPages", "print.pageRange", "print.copies", "print.print", "print.close",
                "print.pageOf", "print.hint", "print.noPrinter", "print.printerUnavailable",
                "print.rangeInvalid", "print.sent", "print.failed",
                "print.sectionPrinter", "print.sectionPage", "print.sectionPrint",
                "print.printerProperties", "print.addPrinter", "print.orientation", "print.portrait",
                "print.landscape", "print.paperSize", "print.quality", "print.qualityDefault",
                "print.qualityDraft", "print.qualityLow", "print.qualityMedium", "print.qualityHigh",
                "print.paperSource", "print.colorMode", "print.colorAuto", "print.colorYes", "print.colorNo",
                "print.duplex", "print.duplexSimplex", "print.duplexVertical", "print.duplexHorizontal",
                "print.collate", "print.printToFile", "print.fileChoose", "print.fileDialog",
                "print.fileFilter", "print.fileRequired", "print.propertiesFailed",
            ];
            try
            {
                foreach (string language in L.SupportedLanguages)
                {
                    L.Use(language);
                    foreach (string key in keys)
                    {
                        string value = L.T(key);
                        Harness.True(value != key && value.Length > 0, $"{language}:{key}");
                    }
                }
            }
            finally
            {
                L.Use("en");
            }
        });
    }
}
