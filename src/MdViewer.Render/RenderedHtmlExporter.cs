using System.Drawing;
using System.Drawing.Imaging;
using MdViewer.Core.Formulas;
using MdViewer.Core.Markdown;
using MdViewer.Render.Layout;
using MdViewer.Render.Rendering;
using MdViewer.Render.Theming;

namespace MdViewer.Render;

/// <summary>
/// Standalone HTML export with formulas and diagrams baked in as high-resolution
/// PNG data URIs: the exported page looks like the window without any external
/// renderer or network request.
/// </summary>
public static class RenderedHtmlExporter
{
    public const float DefaultWidth = 900f;
    public const float DefaultScale = 2f;

    public static string ToHtml(MarkdownDocument document, string? documentTitle = null, float width = DefaultWidth, float scale = DefaultScale, bool allowRemoteImages = false)
    {
        HtmlExportImages images = RenderImages(document, width, scale, allowRemoteImages);
        return HtmlExporter.ToHtml(document, documentTitle, images);
    }

    public static string ToHtmlFragment(MarkdownDocument document, float width = DefaultWidth, float scale = DefaultScale, bool allowRemoteImages = false)
    {
        HtmlExportImages images = RenderImages(document, width, scale, allowRemoteImages);
        return HtmlExporter.ToHtmlFragment(document, images);
    }

    /// <summary>Renders every math block, inline formula and supported diagram to a data URI.</summary>
    public static HtmlExportImages RenderImages(MarkdownDocument document, float width = DefaultWidth, float scale = DefaultScale, bool allowRemoteImages = false)
    {
        ArgumentNullException.ThrowIfNull(document);
        scale = Math.Clamp(scale, 1f, 4f);
        var images = new HtmlExportImages();
        Theme theme = ThemeCatalog.Light;
        using var renderer = new MarkdownRenderer(theme, scale);
        renderer.Images.AllowRemoteImages = allowRemoteImages;
        renderer.SetDocument(document);

        float contentWidth = MathF.Max(120f, (width * scale) - (2f * theme.Type.PagePaddingX * theme.Scale * scale));
        DocumentLayout? layout = renderer.EnsureLayout(contentWidth);
        if (layout is not null)
        {
            foreach (BlockLayout block in layout.Blocks)
            {
                if (block.Source is MermaidBlock or MathBlock)
                {
                    string? uri = RenderBlock(renderer, theme, layout, block, scale);
                    if (uri is not null)
                    {
                        images.Blocks[block.Source] = new HtmlExportImage(uri, block.Width / scale, block.Height / scale);
                    }
                }
            }
        }

        Dictionary<string, string> labels = CollectEquationTags(document);
        foreach (MathInline inline in CollectInlineMath(document))
        {
            if (inline.Display)
            {
                continue;
            }

            string? uri = RenderInline(renderer, theme, inline, labels, scale, out float w, out float h);
            if (uri is not null)
            {
                images.Inlines[inline] = new HtmlExportImage(uri, w / scale, h / scale);
            }
        }

        return images;
    }

    private static string? RenderBlock(MarkdownRenderer renderer, Theme theme, DocumentLayout layout, BlockLayout block, float scale)
    {
        if (block is MermaidVisual)
        {
            // Unsupported mermaid stays as a readable source card in HTML.
            return null;
        }

        float pad = 4f * scale;
        int pixelWidth = (int)MathF.Ceiling(block.Width + (pad * 2f));
        int pixelHeight = (int)MathF.Ceiling(block.Height + (pad * 2f));
        if (pixelWidth <= 0 || pixelHeight <= 0 || pixelWidth > 16_000 || pixelHeight > 16_000 || (long)pixelWidth * pixelHeight > 64_000_000)
        {
            return null;
        }

        using var bitmap = new Bitmap(pixelWidth, pixelHeight, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.Clear(theme.Colors.Surface);
            g.TranslateTransform(pad - block.Left, pad - block.Top);
            g.SetClip(new RectangleF(block.Left, block.Top, block.Width, block.Height));
            renderer.PaintContent(g, 0f);
        }

        return ToDataUri(bitmap);
    }

    private static string? RenderInline(MarkdownRenderer renderer, Theme theme, MathInline inline, IReadOnlyDictionary<string, string> labels, float scale, out float width, out float height)
    {
        width = 0f;
        height = 0f;
        try
        {
            string tex = EquationTags.Substitute(inline.Tex, labels);
            MathLines lines = MathParser.Parse(tex, inline.Display, 100);
            float size = theme.Type.BaseSize * theme.Scale * scale * 1.02f;
            var layout = new MdViewer.Render.Formulas.MathLayout(renderer.Fonts, theme.Colors.Text);
            MdViewer.Render.Formulas.MathBox box = layout.Build(lines, size, display: false);
            float pad = 1f * scale;
            int pixelWidth = (int)MathF.Ceiling(box.Width + (pad * 2f));
            int pixelHeight = (int)MathF.Ceiling(box.Height + (pad * 2f));
            if (pixelWidth <= 0 || pixelHeight <= 0)
            {
                return null;
            }

            using var bitmap = new Bitmap(pixelWidth, pixelHeight, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.Clear(theme.Colors.Surface);
                using var context = new PaintContext { G = g, Theme = theme, Fonts = renderer.Fonts };
                box.Paint(context, pad, pad + box.Ascent);
            }

            width = pixelWidth;
            height = pixelHeight;
            return ToDataUri(bitmap);
        }
        catch
        {
            return null;
        }
    }

    private static string ToDataUri(Bitmap bitmap)
    {
        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);
        return "data:image/png;base64," + Convert.ToBase64String(stream.ToArray());
    }

    private static IEnumerable<MathInline> CollectInlineMath(MarkdownDocument document)
    {
        var result = new List<MathInline>();
        void WalkInlines(Inline[]? inlines)
        {
            if (inlines is null)
            {
                return;
            }

            foreach (Inline inline in inlines)
            {
                switch (inline)
                {
                    case MathInline math:
                        result.Add(math);
                        break;
                    case StyledInline styled:
                        WalkInlines(styled.Children);
                        break;
                    case LinkInline link:
                        WalkInlines(link.Children);
                        break;
                }
            }
        }

        void WalkBlocks(IEnumerable<Block> blocks)
        {
            foreach (Block block in blocks)
            {
                switch (block)
                {
                    case ParagraphBlock paragraph:
                        WalkInlines(paragraph.Inlines);
                        break;
                    case HeadingBlock heading:
                        WalkInlines(heading.Inlines);
                        break;
                    case QuoteBlock quote:
                        WalkBlocks(quote.Children);
                        break;
                    case AlertBlock alert:
                        WalkBlocks(alert.Children);
                        break;
                    case DetailsBlock details:
                        WalkInlines(details.Summary);
                        WalkBlocks(details.Children);
                        break;
                    case ListBlock list:
                        foreach (ListItem item in list.Items)
                        {
                            WalkBlocks(item.Children);
                        }

                        break;
                    case FootnoteSectionBlock footnotes:
                        foreach (FootnoteNote note in footnotes.Notes)
                        {
                            WalkBlocks(note.Children);
                        }

                        break;
                }
            }
        }

        WalkBlocks(document.Blocks);
        return result;
    }

    private static Dictionary<string, string> CollectEquationTags(MarkdownDocument document)
    {
        var formulas = new List<string>();
        void WalkBlocks(IEnumerable<Block> blocks)
        {
            foreach (Block block in blocks)
            {
                switch (block)
                {
                    case MathBlock math:
                        formulas.Add(math.Tex);
                        break;
                    case ParagraphBlock paragraph:
                        formulas.AddRange(paragraph.Inlines.OfType<MathInline>().Select(m => m.Tex));
                        break;
                    case HeadingBlock heading:
                        formulas.AddRange(heading.Inlines.OfType<MathInline>().Select(m => m.Tex));
                        break;
                    case QuoteBlock quote:
                        WalkBlocks(quote.Children);
                        break;
                    case AlertBlock alert:
                        WalkBlocks(alert.Children);
                        break;
                    case DetailsBlock details:
                        formulas.AddRange(details.Summary.OfType<MathInline>().Select(m => m.Tex));
                        WalkBlocks(details.Children);
                        break;
                    case ListBlock list:
                        foreach (ListItem item in list.Items)
                        {
                            WalkBlocks(item.Children);
                        }

                        break;
                }
            }
        }

        WalkBlocks(document.Blocks);
        return EquationTags.Collect(formulas);
    }
}
