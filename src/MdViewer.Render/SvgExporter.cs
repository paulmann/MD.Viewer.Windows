using System.Drawing;
using System.Drawing.Imaging;
using System.Text;
using MdViewer.Core.Markdown;
using MdViewer.Render.Theming;

namespace MdViewer.Render;

/// <summary>
/// Self-contained SVG export: the rendered document is encoded as one PNG image
/// inside an &lt;svg&gt; wrapper, so the file opens in any browser without external
/// assets. (The document itself is rasterised by the GDI+ layout engine.)
/// </summary>
public static class SvgExporter
{
    public static string ToSvg(MarkdownDocument document, float width = 900f, float scale = 1f, bool allowRemoteImages = false)
    {
        ArgumentNullException.ThrowIfNull(document);
        scale = Math.Clamp(scale, 0.5f, 4f);
        using var renderer = new MarkdownRenderer(ThemeCatalog.Light, scale);
        renderer.Images.AllowRemoteImages = allowRemoteImages;
        renderer.SetDocument(document);
        using Bitmap bitmap = renderer.RenderToBitmap(width * scale);
        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);
        string base64 = Convert.ToBase64String(stream.ToArray());
        int w = bitmap.Width;
        int h = bitmap.Height;
        var sb = new StringBuilder(base64.Length + 256);
        sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
        sb.AppendLine($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{w}\" height=\"{h}\" viewBox=\"0 0 {w} {h}\">");
        sb.AppendLine($"  <image href=\"data:image/png;base64,{base64}\" x=\"0\" y=\"0\" width=\"{w}\" height=\"{h}\"/>");
        sb.AppendLine("</svg>");
        return sb.ToString();
    }
}
