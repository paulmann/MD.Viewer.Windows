using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using MdViewer.Core.Markdown;
using MdViewer.Render.Layout;
using MdViewer.Render.Media;
using MdViewer.Render.Rendering;
using MdViewer.Render.Text;
using MdViewer.Render.Theming;

namespace MdViewer.Render;

/// <summary>
/// Owns the theme-dependent font book, the image cache and the measured layout
/// of the current document. The window paints through this object; the headless
/// exporter uses the same code, so a screenshot is the real thing.
/// </summary>
public sealed class MarkdownRenderer : IDisposable
{
    private const int MaxBitmapSide = 32_000;

    private const long MaxBitmapPixels = 64_000_000;
    private readonly ImageCache _images = new();
    private Theme _theme;
    private FontBook _fonts;
    private LayoutEngine? _engine;
    private DocumentLayout? _layout;
    private float _layoutWidth = -1f;
    private RenderSettings? _layoutSettings;
    private string? _layoutSignature;
    private DocumentLayout? _reuseLayout;
    private string? _readingFamily;

    public MarkdownRenderer(Theme theme, float dpiScale)
    {
        _theme = theme;
        _fonts = new FontBook(dpiScale);
    }

    public event EventHandler? LayoutChanged;

    public Theme Theme => _theme;

    public FontBook Fonts => _fonts;

    public ImageCache Images => _images;

    public MarkdownDocument? Document { get; private set; }

    public DocumentLayout? Layout => _layout;

    /// <summary>W07: number of blocks actually painted by the last PaintContent call (viewport culling).</summary>
    public int LastPaintedBlocks { get; private set; }

    public RenderSettings Settings { get; set; } = new();

    public void SetTheme(Theme theme)
    {
        if (Math.Abs(theme.Scale - _theme.Scale) > 0.0001f)
        {
            _fonts.Dispose();
            _fonts = new FontBook(_fonts.DpiScale) { ReadingFamilyOverride = _readingFamily };
        }

        _theme = theme;
        _reuseLayout = null;
        Invalidate();
    }

    /// <summary>Picks the body font by family name; empty or unknown names fall back safely.</summary>
    public void SetReadingFont(string? family)
    {
        _readingFamily = string.IsNullOrWhiteSpace(family) ? null : family.Trim();
        _fonts.ReadingFamilyOverride = _readingFamily;
        _reuseLayout = null;
        Invalidate();
    }

    public void SetDpiScale(float dpiScale)
    {
        if (Math.Abs(dpiScale - _fonts.DpiScale) < 0.001f)
        {
            return;
        }

        _fonts.Dispose();
        _fonts = new FontBook(dpiScale) { ReadingFamilyOverride = _readingFamily };
        _reuseLayout = null;
        Invalidate();
    }

    public void SetDocument(MarkdownDocument? document)
    {
        _reuseLayout = _layout;
        Document = document;
        Invalidate();
    }

    public void Invalidate()
    {
        _layout = null;
        _layoutWidth = -1f;
        _layoutSettings = null;
        _layoutSignature = null;
        _engine = null;
    }

    /// <summary>Expands or collapses a code card; the next layout reflects the new state.</summary>
    public void ToggleCodeExpanded(string anchorId)
    {
        if (string.IsNullOrEmpty(anchorId))
        {
            return;
        }

        var set = new HashSet<string>(StringComparer.Ordinal);
        if (Settings.ExpandedCode is not null)
        {
            set.UnionWith(Settings.ExpandedCode);
        }

        if (!set.Remove(anchorId))
        {
            set.Add(anchorId);
        }

        Settings = Settings with { ExpandedCode = set };
        Invalidate();
    }

    /// <summary>
    /// Takes a layout computed elsewhere (background worker) as the current one.
    /// Subsequent <see cref="EnsureLayout"/> calls return it when width and settings match.
    /// </summary>
    public void AdoptLayout(MarkdownDocument document, DocumentLayout layout, float contentWidth)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(layout);
        Document = document;
        _layout = layout;
        _layoutWidth = contentWidth;
        _layoutSettings = Settings;
        _layoutSignature = Signature(Settings);
        _engine = null;
        _reuseLayout = layout;
        LayoutChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Lays the document out for the given content width (device pixels).</summary>
    public DocumentLayout? EnsureLayout(float contentWidth)
    {
        if (Document is null)
        {
            return null;
        }

        string signature = Signature(Settings);
        if (_layout is not null
            && Math.Abs(contentWidth - _layoutWidth) < 0.5f
            && _layoutSignature == signature)
        {
            return _layout;
        }

        _engine = new LayoutEngine(_theme, _fonts, _images, Settings);
        _layoutWidth = contentWidth;
        _layoutSettings = Settings;
        _layoutSignature = signature;
        _layout = _engine.Layout(Document, contentWidth, _reuseLayout);
        _reuseLayout = _layout;
        LayoutChanged?.Invoke(this, EventArgs.Empty);
        return _layout;
    }

    /// <summary>Paints the document content (no sheet background, no chrome).</summary>
    public void PaintContent(Graphics g, float scrollY, string? hoverLink = null, string? hoverControl = null)
    {
        if (_layout is null)
        {
            return;
        }

        GraphicsState state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.TranslateTransform(0f, -scrollY);

        using var context = new PaintContext
        {
            G = g,
            Theme = _theme,
            Fonts = _fonts,
            HoverLink = hoverLink,
            HoverControl = hoverControl,
        };

        LastPaintedBlocks = 0;
        foreach (BlockLayout block in _layout.Blocks)
        {
            if (block.Bottom < scrollY - 40f)
            {
                continue;
            }

            if (block.Top > scrollY + g.VisibleClipBounds.Height + 40f)
            {
                break;
            }

            block.Paint(context);
            LastPaintedBlocks++;
        }

        g.Restore(state);
    }

    /// <summary>Paints the reading sheet with the document on it (used by exports).</summary>
    public void PaintSheet(Graphics g, RectangleF sheet, float scrollY, float paddingX)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var surface = new SolidBrush(_theme.Colors.Surface))
        {
            g.FillRectangle(surface, sheet);
        }

        GraphicsState state = g.Save();
        g.TranslateTransform(sheet.Left + paddingX, sheet.Top);
        PaintContent(g, scrollY);
        g.Restore(state);
    }

    /// <summary>Renders the whole document to a bitmap (headless export / tests).</summary>
    public Bitmap RenderToBitmap(float width, int maxHeight = 0)
    {
        Typography type = _theme.Type;
        float dpi = _fonts.DpiScale;
        float padding = type.PagePaddingX * _theme.Scale * dpi;
        float contentWidth = MathF.Max(120f, width - (padding * 2f));
        DocumentLayout layout = EnsureLayout(contentWidth)!;

        int pixelWidth = (int)Math.Ceiling(width);
        int height = maxHeight > 0 ? maxHeight : (int)Math.Ceiling(layout.Height);
        if (pixelWidth <= 0 || pixelWidth > MaxBitmapSide || height > MaxBitmapSide || (long)pixelWidth * Math.Max(1, height) > MaxBitmapPixels)
        {
            throw new InvalidOperationException($"The document is too large to render as one image ({pixelWidth}×{height}).");
        }

        var bitmap = new Bitmap(pixelWidth, Math.Max(1, height), PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.Clear(_theme.Colors.Surface);
            g.TranslateTransform(padding, 0f);
            PaintContent(g, 0f);
        }

        return bitmap;
    }

    public void Dispose()
    {
        _fonts.Dispose();
        _images.Dispose();
    }

    private static string Signature(RenderSettings settings) =>
        $"{settings.NumberHeadings}|{settings.CodeLineNumbers}|{settings.WrapCode}|{settings.UnderlineLinks}|{settings.CollapseCode}|{ExpandedKey(settings)}";

    private static string ExpandedKey(RenderSettings settings) =>
        settings.ExpandedCode is { Count: > 0 } expanded
            ? string.Join(",", expanded.OrderBy(id => id, StringComparer.Ordinal))
            : string.Empty;
}
