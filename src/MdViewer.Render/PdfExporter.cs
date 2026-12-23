using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Text;
using MdViewer.Core.Markdown;
using MdViewer.Render.Layout;
using MdViewer.Render.Theming;

namespace MdViewer.Render;

/// <summary>
/// Minimal direct PDF writer: every page is painted by the normal layout engine
/// into a bitmap and embedded as a JPEG image in a hand-written PDF 1.4 file.
/// No print dialog, no external library, same AST → layout → paint path.
/// </summary>
public static class PdfExporter
{
    public const float PageWidthPt = 595f;
    public const float PageHeightPt = 842f;

    private const int PageWidthPx = 794;
    private const int PageHeightPx = 1123;
    private const int MarginPx = 56;

    public static byte[] ToPdf(MarkdownDocument document, bool allowRemoteImages = true)
    {
        ArgumentNullException.ThrowIfNull(document);
        var pages = new List<byte[]>();
        using (var renderer = new MarkdownRenderer(ThemeCatalog.Light.WithScale(1f), 1f))
        {
            renderer.Images.AllowRemoteImages = allowRemoteImages;
            renderer.SetDocument(document);
            float contentWidth = PageWidthPx - 2f * MarginPx;
            DocumentLayout? layout = renderer.EnsureLayout(contentWidth);
            if (layout is null)
            {
                pages.Add(RenderPage(renderer, 0f, PageHeightPx));
            }
            else
            {
                float pageContentHeight = PageHeightPx - 2f * MarginPx;
                int pageCount = Math.Max(1, (int)Math.Ceiling(layout.Height / pageContentHeight));
                for (int page = 0; page < pageCount; page++)
                {
                    pages.Add(RenderPage(renderer, page * pageContentHeight, PageHeightPx));
                }
            }
        }

        return BuildPdf(pages);
    }

    private static byte[] RenderPage(MarkdownRenderer renderer, float scrollY, int heightPx)
    {
        using var bitmap = new Bitmap(PageWidthPx, heightPx, PixelFormat.Format24bppRgb);
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.Clear(Color.White);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            GraphicsState state = g.Save();
            g.TranslateTransform(MarginPx, MarginPx);
            renderer.PaintContent(g, scrollY);
            g.Restore(state);
        }

        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Jpeg);
        return stream.ToArray();
    }

    private static byte[] BuildPdf(IReadOnlyList<byte[]> pageJpegs)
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

        BeginObject(1);
        WriteAscii("<< /Type /Catalog /Pages 2 0 R >>");
        EndObject();

        var kids = new StringBuilder();
        for (int i = 0; i < pageJpegs.Count; i++)
        {
            if (i > 0)
            {
                kids.Append(' ');
            }

            kids.Append(3 + i * 3).Append(" 0 R");
        }

        BeginObject(2);
        WriteAscii($"<< /Type /Pages /Kids [ {kids} ] /Count {pageJpegs.Count} >>");
        EndObject();

        for (int i = 0; i < pageJpegs.Count; i++)
        {
            byte[] jpeg = pageJpegs[i];
            int pageObj = 3 + i * 3;
            int imageObj = pageObj + 1;
            int contentObj = pageObj + 2;
            string content = "q 595 0 0 842 0 0 cm /Im0 Do Q";

            BeginObject(pageObj);
            WriteAscii($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {PageWidthPt.ToString(CultureInfo.InvariantCulture)} {PageHeightPt.ToString(CultureInfo.InvariantCulture)}] /Resources << /XObject << /Im0 {imageObj} 0 R >> >> /Contents {contentObj} 0 R >>");
            EndObject();

            BeginObject(imageObj);
            WriteAscii($"<< /Type /XObject /Subtype /Image /Width {PageWidthPx} /Height {PageHeightPx} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {jpeg.Length} >>\nstream\n");
            output.Write(jpeg);
            WriteAscii("\nendstream");
            EndObject();

            BeginObject(contentObj);
            WriteAscii($"<< /Length {content.Length} >>\nstream\n{content}\nendstream");
            EndObject();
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
}
