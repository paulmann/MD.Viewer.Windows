using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using MdViewer.Core.Markdown;
using MdViewer.Render;

namespace MdViewer.Tests;

/// <summary>EPUB 3, SVG, PDF paper presets and scaled PNG output.</summary>
public static class ExportFormatTests
{
    public static void Run()
    {
        Harness.Suite("export formats");

        Harness.Test("EPUB package has the required entries and well-formed XHTML", () =>
        {
            const string markdown = "# Title\n\nText with $x^2$ and a diagram.  \nSecond line.\n\n```mermaid\ngraph TD\n A --> B\n```\n";
            MarkdownDocument document = new MarkdownParser().Parse(markdown);
            byte[] epub = EpubExporter.ToEpub(document);
            using var stream = new MemoryStream(epub);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);

            string[] names = archive.Entries.Select(e => e.FullName).ToArray();
            Harness.Contains(string.Join(",", names), "mimetype", "mimetype");
            Harness.Contains(string.Join(",", names), "META-INF/container.xml", "container");
            Harness.Contains(string.Join(",", names), "OEBPS/content.opf", "opf");
            Harness.Contains(string.Join(",", names), "OEBPS/nav.xhtml", "nav");
            Harness.Contains(string.Join(",", names), "OEBPS/content.xhtml", "content");

            ZipArchiveEntry mime = archive.GetEntry("mimetype")!;
            using (var reader = new StreamReader(mime.Open(), Encoding.ASCII))
            {
                Harness.Equal("application/epub+zip", reader.ReadToEnd(), "mimetype content");
            }

            Harness.Equal(0, mime.CompressedLength == mime.Length ? 0 : 1, "mimetype stored uncompressed");

            foreach (string xhtml in new[] { "OEBPS/content.opf", "OEBPS/nav.xhtml", "OEBPS/content.xhtml", "META-INF/container.xml" })
            {
                using var reader = new StreamReader(archive.GetEntry(xhtml)!.Open());
                string content = reader.ReadToEnd();
                XDocument.Parse(content);
                if (xhtml.EndsWith("content.xhtml", StringComparison.Ordinal))
                {
                    Harness.Contains(content, "data:image/png;base64,", "rendered formula/diagram images embedded");
                    Harness.Contains(content, "<br />", "void tags self-closed");
                }
            }
        });

        Harness.Test("SVG export is self-contained and references the embedded image", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse("# SVG\n\nBody text.\n");
            string svg = SvgExporter.ToSvg(document, 420f, 1f);
            Harness.Contains(svg, "<svg", "svg root");
            Harness.Contains(svg, "data:image/png;base64,", "embedded image");
            Harness.True(svg.TrimEnd().EndsWith("</svg>", StringComparison.Ordinal), "closing tag");
        });

        Harness.Test("PDF paper presets set the media box", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse("# Paper\n\nOne line.\n");
            string a4 = Encoding.ASCII.GetString(PdfExporter.ToPdf(document));
            Harness.Contains(a4, "/MediaBox [0 0 595 842]", "A4 default");
            string letter = Encoding.ASCII.GetString(PdfExporter.ToPdf(document, false, PdfPaperOptions.ByName("letter")));
            Harness.Contains(letter, "/MediaBox [0 0 612 792]", "Letter preset");
            Harness.Equal(612f, PdfPaperOptions.ByName("letter").WidthPt, "lookup");
        });

        Harness.Test("PNG rendering at scale 2 doubles the bitmap", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse("# Hi\n\nText.\n");
            using var normal = new MarkdownRenderer(MdViewer.Render.Theming.ThemeCatalog.Light, 1f);
            normal.SetDocument(document);
            using System.Drawing.Bitmap one = normal.RenderToBitmap(400f);
            using var scaled = new MarkdownRenderer(MdViewer.Render.Theming.ThemeCatalog.Light, 2f);
            scaled.SetDocument(document);
            using System.Drawing.Bitmap two = scaled.RenderToBitmap(800f);
            Harness.True(Math.Abs(two.Width - (one.Width * 2)) <= 2, $"width {two.Width} vs {one.Width * 2}");
            Harness.True(two.Height > one.Height * 1.5, "height grows with scale");
        });
    }
}
