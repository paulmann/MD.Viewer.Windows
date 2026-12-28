using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Text;
using MdViewer.Core.Markdown;
using MdViewer.Render.Layout;
using MdViewer.Render.Theming;

namespace MdViewer.Render;

/// <summary>Paper presets for PDF and print exports.</summary>
public sealed record PdfPaperOptions(float WidthPt, float HeightPt, float MarginDip = 56f)
{
    public static PdfPaperOptions A4 { get; } = new(595f, 842f, 56f);

    public static PdfPaperOptions Letter { get; } = new(612f, 792f, 54f);

    public static PdfPaperOptions ByName(string? name) =>
        string.Equals(name, "letter", StringComparison.OrdinalIgnoreCase) ? Letter : A4;
}

/// <summary>
/// Minimal direct PDF writer: the layout engine paints every page into a
/// high-resolution bitmap embedded as a JPEG in a hand-written PDF 1.4 file.
/// Pages break at block boundaries, carry a title header and page number, and
/// the document headings become PDF bookmarks. No external library.
/// </summary>
public static class PdfExporter
{
    public const float PageWidthPt = 595f;
    public const float PageHeightPt = 842f;

    // 2x supersampling keeps text crisp when zoomed in a PDF viewer.
    private const float RenderScale = 2f;

    public static byte[] ToPdf(MarkdownDocument document, bool allowRemoteImages = false) =>
        ToPdf(document, allowRemoteImages, PdfPaperOptions.A4);

    public static byte[] ToPdf(MarkdownDocument document, bool allowRemoteImages, PdfPaperOptions paper)
    {
        ArgumentNullException.ThrowIfNull(document);
        paper ??= PdfPaperOptions.A4;
        int pageWidthPx = (int)MathF.Round(paper.WidthPt / 72f * 96f * RenderScale);
        int pageHeightPx = (int)MathF.Round(paper.HeightPt / 72f * 96f * RenderScale);
        int marginPx = (int)MathF.Round(paper.MarginDip * RenderScale);

        var pages = new List<byte[]>();
        var outline = new List<OutlineEntry>();
        string title = document.Title ?? document.FileName ?? string.Empty;

        using (var renderer = new MarkdownRenderer(ThemeCatalog.Light.WithScale(1f), RenderScale))
        {
            renderer.Images.AllowRemoteImages = allowRemoteImages;
            renderer.SetDocument(document);
            float contentWidth = pageWidthPx - (2f * marginPx);
            DocumentLayout? layout = renderer.EnsureLayout(contentWidth);
            if (layout is null)
            {
                pages.Add(RenderPage(renderer, 0f, 1, 1, title, pageWidthPx, pageHeightPx, marginPx));
            }
            else
            {
                float pageContentHeight = pageHeightPx - (2f * marginPx);
                List<PageSpan> spans = PagePaginator.Paginate(layout, pageContentHeight);
                float pxToPt = paper.HeightPt / pageHeightPx;

                foreach (BlockLayout block in layout.Blocks)
                {
                    if (block is HeadingVisual heading && block.Source is HeadingBlock source && source.Level <= 3)
                    {
                        int pageIndex = PageIndexAt(spans, heading.Top);
                        float yFromPageTopPx = heading.Top - spans[pageIndex].Start + marginPx;
                        float yPt = Math.Clamp(paper.HeightPt - (yFromPageTopPx * pxToPt), 0f, paper.HeightPt);
                        outline.Add(new OutlineEntry(source.Text, pageIndex, yPt));
                    }
                }

                for (int page = 0; page < spans.Count; page++)
                {
                    pages.Add(RenderPage(renderer, spans[page].Start, page + 1, spans.Count, title, pageWidthPx, pageHeightPx, marginPx));
                }
            }
        }

        return BuildPdf(pages, outline, paper, pageWidthPx, pageHeightPx);
    }

    private static int PageIndexAt(List<PageSpan> spans, float y)
    {
        for (int i = spans.Count - 1; i >= 0; i--)
        {
            if (y >= spans[i].Start)
            {
                return i;
            }
        }

        return 0;
    }

    private static byte[] RenderPage(MarkdownRenderer renderer, float scrollY, int pageNumber, int pageCount, string title, int widthPx, int heightPx, int marginPx)
    {
        using var bitmap = new Bitmap(widthPx, heightPx, PixelFormat.Format24bppRgb);
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.Clear(Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            GraphicsState state = g.Save();
            g.TranslateTransform(marginPx, marginPx);
            g.SetClip(new RectangleF(0f, 0f, widthPx - (2f * marginPx), heightPx - (2f * marginPx)), CombineMode.Intersect);
            g.TranslateTransform(0f, -scrollY);
            renderer.PaintContent(g, 0f);
            g.Restore(state);

            Font footerFont = renderer.Fonts.UiFont(9f * RenderScale);
            using var brush = new SolidBrush(ThemeCatalog.Light.Colors.TextFaint);
            string footer = pageNumber.ToString(CultureInfo.InvariantCulture) + " / " + pageCount.ToString(CultureInfo.InvariantCulture);
            float footerWidth = renderer.Fonts.Measure(footer, footerFont);
            g.DrawString(footer, footerFont, brush, (widthPx - footerWidth) / 2f, heightPx - marginPx + (28f * RenderScale));

            if (title.Length > 0)
            {
                string header = title.Length > 90 ? title[..87] + "…" : title;
                g.DrawString(header, footerFont, brush, marginPx, marginPx - (30f * RenderScale));
            }
        }

        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Jpeg);
        return stream.ToArray();
    }

    private static byte[] BuildPdf(IReadOnlyList<byte[]> pageJpegs, IReadOnlyList<OutlineEntry> outline, PdfPaperOptions paper, int widthPx, int heightPx)
    {
        using var output = new MemoryStream();
        var offsets = new List<long> { 0 }; // object numbers start at 1
        void WriteAscii(string text) => output.Write(Encoding.ASCII.GetBytes(text));
        void BeginObject(int number)
        {
            while (offsets.Count <= number)
            {
                offsets.Add(0);
            }

            offsets[number] = output.Position;
            WriteAscii($"{number} 0 obj\n");
        }

        void EndObject() => WriteAscii("\nendobj\n");

        WriteAscii("%PDF-1.4\n");
        output.Write([0x25, 0xE2, 0xE3, 0xCF, 0xD3, 0x0A]);

        int pageCount = pageJpegs.Count;
        int outlineRoot = 3 + (pageCount * 3);
        int outlineFirst = outlineRoot + 1;
        bool hasOutline = outline.Count > 0;
        string widthPt = paper.WidthPt.ToString("0.##", CultureInfo.InvariantCulture);
        string heightPt = paper.HeightPt.ToString("0.##", CultureInfo.InvariantCulture);

        BeginObject(1);
        WriteAscii(hasOutline
            ? $"<< /Type /Catalog /Pages 2 0 R /Outlines {outlineRoot} 0 R >>"
            : "<< /Type /Catalog /Pages 2 0 R >>");
        EndObject();

        var kids = new StringBuilder();
        for (int i = 0; i < pageCount; i++)
        {
            if (i > 0)
            {
                kids.Append(' ');
            }

            kids.Append(3 + (i * 3)).Append(" 0 R");
        }

        BeginObject(2);
        WriteAscii($"<< /Type /Pages /Kids [ {kids} ] /Count {pageCount} >>");
        EndObject();

        for (int i = 0; i < pageCount; i++)
        {
            byte[] jpeg = pageJpegs[i];
            int pageObj = 3 + (i * 3);
            int imageObj = pageObj + 1;
            int contentObj = pageObj + 2;
            string content = $"q {widthPt} 0 0 {heightPt} 0 0 cm /Im0 Do Q";

            BeginObject(pageObj);
            WriteAscii($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {widthPt} {heightPt}] /Resources << /XObject << /Im0 {imageObj} 0 R >> >> /Contents {contentObj} 0 R >>");
            EndObject();

            BeginObject(imageObj);
            WriteAscii($"<< /Type /XObject /Subtype /Image /Width {widthPx} /Height {heightPx} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {jpeg.Length} >>\nstream\n");
            output.Write(jpeg);
            WriteAscii("\nendstream");
            EndObject();

            BeginObject(contentObj);
            WriteAscii($"<< /Length {content.Length} >>\nstream\n{content}\nendstream");
            EndObject();
        }

        if (hasOutline)
        {
            BeginObject(outlineRoot);
            WriteAscii($"<< /Type /Outlines /First {outlineFirst} 0 R /Last {outlineRoot + outline.Count} 0 R /Count {outline.Count} >>");
            EndObject();

            for (int i = 0; i < outline.Count; i++)
            {
                OutlineEntry entry = outline[i];
                int number = outlineFirst + i;
                int pageObj = 3 + (entry.PageIndex * 3);
                var item = new StringBuilder();
                item.Append("<< /Title ").Append(PdfString(entry.Title))
                    .Append(" /Parent ").Append(outlineRoot).Append(" 0 R");
                if (i > 0)
                {
                    item.Append(" /Prev ").Append(number - 1).Append(" 0 R");
                }

                if (i + 1 < outline.Count)
                {
                    item.Append(" /Next ").Append(number + 1).Append(" 0 R");
                }

                item.Append(" /Dest [ ").Append(pageObj).Append(" 0 R /XYZ 0 ")
                    .Append(entry.Y.ToString("0.##", CultureInfo.InvariantCulture)).Append(" null ] >>");
                BeginObject(number);
                WriteAscii(item.ToString());
                EndObject();
            }
        }

        long xrefOffset = output.Position;
        int size = offsets.Count;
        WriteAscii($"xref\n0 {size}\n");
        WriteAscii("0000000000 65535 f \n");
        for (int i = 1; i < size; i++)
        {
            WriteAscii($"{offsets[i]:D10} 00000 n \n");
        }

        WriteAscii($"trailer\n<< /Size {size} /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF\n");
        return output.ToArray();
    }

    private static string PdfString(string value)
    {
        bool ascii = value.All(c => c is >= ' ' and < (char)127);
        if (ascii)
        {
            var sb = new StringBuilder(value.Length + 2);
            sb.Append('(');
            foreach (char c in value)
            {
                if (c is '(' or ')' or '\\')
                {
                    sb.Append('\\');
                }

                sb.Append(c);
            }

            sb.Append(')');
            return sb.ToString();
        }

        // Non-ASCII titles are written as a UTF-16BE hex string with a BOM.
        var hex = new StringBuilder("<FEFF");
        foreach (char c in value)
        {
            hex.Append(((int)c).ToString("X4", CultureInfo.InvariantCulture));
        }

        hex.Append('>');
        return hex.ToString();
    }

    private sealed record OutlineEntry(string Title, int PageIndex, float Y);
}
