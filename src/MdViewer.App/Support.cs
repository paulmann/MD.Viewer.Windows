using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Windows.Forms;
using MdViewer.Core.Markdown;
using MdViewer.Core.Text;
using MdViewer.Render;
using MdViewer.Render.Layout;
using MdViewer.Render.Theming;

namespace MdViewer.App;

/// <summary>Paper and margin geometry of one page, in 1/100 inch units.</summary>
public readonly record struct PrintPageGeometry(
    Rectangle PageBounds,
    Rectangle MarginBounds,
    float HardMarginX,
    float HardMarginY)
{
    // A4 at 100 units per inch: used when no valid printer is available, so the
    // preview still has a sensible page to show.
    public const int FallbackWidth = 827;
    public const int FallbackHeight = 1169;
    public const int FallbackMargin = 100;

    public static PrintPageGeometry Fallback { get; } = new(
        new Rectangle(0, 0, FallbackWidth, FallbackHeight),
        new Rectangle(
            FallbackMargin,
            FallbackMargin,
            FallbackWidth - (FallbackMargin * 2),
            FallbackHeight - (FallbackMargin * 2)),
        0f,
        0f);

    /// <summary>
    /// Resolves the page and margin rectangles the same way the WinForms print
    /// controller does, falling back to A4 when the printer settings are unusable.
    /// </summary>
    public static PrintPageGeometry Resolve(PageSettings? settings)
    {
        if (settings is null)
        {
            return Fallback;
        }

        try
        {
            Rectangle page = settings.Bounds;
            if (page.Width < 48 || page.Height < 48)
            {
                return Fallback;
            }

            Margins margins = settings.Margins;
            int left = Math.Clamp(margins.Left, 0, page.Width - 48);
            int top = Math.Clamp(margins.Top, 0, page.Height - 48);
            int right = Math.Clamp(margins.Right, 0, page.Width - left - 48);
            int bottom = Math.Clamp(margins.Bottom, 0, page.Height - top - 48);
            var marginBounds = new Rectangle(
                left,
                top,
                page.Width - left - right,
                page.Height - top - bottom);
            float hardX = HardMargin(settings, useX: true, page.Width);
            float hardY = HardMargin(settings, useX: false, page.Height);
            return new PrintPageGeometry(page, marginBounds, hardX, hardY);
        }
        catch (Exception ex) when (IsUnusablePrinter(ex))
        {
            return Fallback;
        }
    }

    // A driver can report zero resolution for a moment (the spooler is still
    // starting or the device was removed), which makes HardMarginX/Y divide by
    // zero. Such a driver has no usable hard margin, not a broken preview.
    private static float HardMargin(PageSettings settings, bool useX, int limit)
    {
        try
        {
            float value = useX ? settings.HardMarginX : settings.HardMarginY;
            return float.IsFinite(value) ? Math.Clamp(value, 0f, limit) : 0f;
        }
        catch (Exception ex) when (IsUnusablePrinter(ex))
        {
            return 0f;
        }
    }

    private static bool IsUnusablePrinter(Exception ex) =>
        ex is InvalidPrinterException
            or System.ComponentModel.Win32Exception
            or ArithmeticException
            or ArgumentException
            or InvalidOperationException
            or NotSupportedException;
}

/// <summary>Paginates the rendered document for <see cref="PrintDocument"/> and the print preview.</summary>
public sealed class DocumentPrinter : IDisposable
{
    private readonly MarkdownRenderer _renderer;
    private readonly string _title;
    private List<PageSpan>? _pages;
    private Size _pagesSize;
    private int _pageIndex;

    public DocumentPrinter(MarkdownDocument document, Theme theme, bool allowRemoteImages = false)
    {
        // 100 units per inch (GraphicsUnit.Display) — scale DIPs the same way.
        _renderer = new MarkdownRenderer(ThemeCatalog.Light.WithScale(1f), 100f / 96f);
        _renderer.Images.AllowRemoteImages = allowRemoteImages;
        _renderer.SetDocument(document);
        _title = document.Title ?? document.FileName ?? string.Empty;
        _ = theme;
    }

    /// <summary>Whether external images may be fetched while paginating (consent-gated).</summary>
    public bool AllowRemoteImages => _renderer.Images.AllowRemoteImages;

    /// <summary>First printed page, 1-based (PrintDialog "Pages").</summary>
    public int PageFrom { get; set; } = 1;

    /// <summary>Last printed page, 1-based; <see cref="int.MaxValue"/> prints to the end.</summary>
    public int PageTo { get; set; } = int.MaxValue;

    /// <summary>Total pages after the first layout pass (0 until the document has been prepared).</summary>
    public int TotalPages => _pages?.Count ?? 0;

    /// <summary>
    /// Lays the document out for the given margins (1/100 inch) and returns the
    /// page count. Re-paginates whenever the page geometry changes.
    /// </summary>
    public int Prepare(Rectangle marginBounds)
    {
        int width = Math.Max(48, marginBounds.Width);
        int height = Math.Max(48, marginBounds.Height);
        DocumentLayout? layout = _renderer.EnsureLayout(width);
        if (layout is null)
        {
            _pages = null;
            return 0;
        }

        if (_pages is null || _pagesSize.Width != width || _pagesSize.Height != height)
        {
            _pages = PagePaginator.Paginate(layout, height);
            _pagesSize = new Size(width, height);
        }

        return _pages.Count;
    }

    /// <summary>
    /// Paints one 0-based page into a graphics whose units are 1/100 inch. The
    /// print event and the preview both go through here, so they cannot drift.
    /// </summary>
    public void RenderPage(Graphics g, Rectangle marginBounds, int pageIndex)
    {
        int count = Prepare(marginBounds);
        if (_pages is null || pageIndex < 0 || pageIndex >= count)
        {
            return;
        }

        Rectangle margin = marginBounds;
        float contentWidth = margin.Width;
        PageSpan page = _pages[pageIndex];
        float pageHeight = MathF.Max(1f, page.End - page.Start);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        GraphicsState state = g.Save();
        g.TranslateTransform(margin.Left, margin.Top);

        // A page whose span ends early (a block moved to the next page) must not
        // paint the next page's first blocks in the remaining bottom space.
        g.SetClip(new RectangleF(0f, 0f, contentWidth, pageHeight), System.Drawing.Drawing2D.CombineMode.Intersect);
        g.TranslateTransform(0f, -page.Start);
        _renderer.PaintContent(g, 0f);
        g.Restore(state);

        Font footerFont = _renderer.Fonts.UiFont(8.5f);
        using var brush = new SolidBrush(ThemeCatalog.Light.Colors.TextFaint);
        string footer = (pageIndex + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)
            + " / " + count.ToString(System.Globalization.CultureInfo.InvariantCulture);
        float footerWidth = _renderer.Fonts.Measure(footer, footerFont);
        g.DrawString(footer, footerFont, brush, margin.Left + ((margin.Width - footerWidth) / 2f), margin.Bottom + 10f);

        if (_title.Length > 0)
        {
            string header = _title.Length > 90 ? _title[..87] + "…" : _title;
            g.DrawString(header, footerFont, brush, margin.Left, margin.Top - footerFont.Height - 8f);
        }
    }

    public void PrintPage(object? sender, PrintPageEventArgs e)
    {
        Graphics g = e.Graphics!;
        Rectangle margin = e.MarginBounds;
        int count = Prepare(margin);
        if (count == 0)
        {
            e.HasMorePages = false;
            return;
        }

        while (_pageIndex < count && (_pageIndex + 1 < PageFrom || _pageIndex + 1 > PageTo))
        {
            _pageIndex++;
        }

        if (_pageIndex >= count)
        {
            e.HasMorePages = false;
            return;
        }

        RenderPage(g, margin, _pageIndex);

        _pageIndex++;
        bool more = false;
        while (_pageIndex < count)
        {
            if (_pageIndex + 1 >= PageFrom && _pageIndex + 1 <= PageTo)
            {
                more = true;
                break;
            }

            _pageIndex++;
        }

        e.HasMorePages = more;
    }

    public void Dispose() => _renderer.Dispose();
}

/// <summary>Themed modal dialog for the shortcut list and the About box.</summary>
internal sealed class InfoDialog : Form
{
    private readonly Theme _theme;

    public InfoDialog(string title, string body, Theme theme)
    {
        _theme = theme;
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = theme.Colors.Surface;
        ForeColor = theme.Colors.Text;

        Font textFont = new("Segoe UI", 10.5f);
        string bodyText = body.Replace("\n", Environment.NewLine);
        Size measured = TextRenderer.MeasureText(
            bodyText,
            textFont,
            new Size(516, int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
        bool needsScroll = measured.Height > 560;
        int clientHeight = needsScroll ? 660 : Math.Clamp(measured.Height + 100, 180, 660);
        ClientSize = new Size(560, clientHeight);

        var text = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = theme.Colors.Surface,
            ForeColor = theme.Colors.Text,
            Font = textFont,
            Text = bodyText,
            Bounds = new Rectangle(22, 20, ClientSize.Width - 44, ClientSize.Height - 84),
            ScrollBars = needsScroll ? ScrollBars.Vertical : ScrollBars.None,
        };

        var ok = new Button
        {
            Text = "OK",
            DialogResult = DialogResult.OK,
            Bounds = new Rectangle(ClientSize.Width - 108, ClientSize.Height - 48, 86, 30),
            FlatStyle = FlatStyle.Flat,
            BackColor = theme.Colors.Elevated,
            ForeColor = theme.Colors.Text,
        };
        ok.FlatAppearance.BorderColor = theme.Colors.BorderStrong;
        ok.FlatAppearance.MouseOverBackColor = theme.Colors.Hover;
        ok.FlatAppearance.MouseDownBackColor = theme.Colors.AccentSoft;

        Controls.Add(text);
        Controls.Add(ok);
        AcceptButton = ok;
        CancelButton = ok;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        WindowChrome.Apply(Handle, _theme.IsDark, _theme.Colors.Surface, _theme.Colors.Text);
    }
}

/// <summary>Small themed prompt for opening a document from an http/https URL.</summary>
internal sealed class UrlPromptDialog : Form
{
    private readonly Theme _theme;
    private readonly TextBox _input;
    private readonly Label _error;
    private readonly string _invalidMessage;

    public UrlPromptDialog(string title, string hint, string invalidMessage, string initial, Theme theme)
    {
        _theme = theme;
        _invalidMessage = invalidMessage;
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(560, 168);
        BackColor = theme.Colors.Surface;
        ForeColor = theme.Colors.Text;
        Font = new Font("Segoe UI", 9.5f);

        var label = new Label
        {
            Text = hint,
            AutoSize = false,
            Bounds = new Rectangle(20, 16, ClientSize.Width - 40, 22),
            ForeColor = theme.Colors.TextMuted,
            BackColor = theme.Colors.Surface,
        };

        _input = new TextBox
        {
            Text = initial,
            Bounds = new Rectangle(20, 44, ClientSize.Width - 40, 28),
            BackColor = theme.IsDark ? theme.Colors.Elevated : Color.White,
            ForeColor = theme.Colors.Text,
            BorderStyle = BorderStyle.FixedSingle,
        };

        _error = new Label
        {
            Text = string.Empty,
            AutoSize = false,
            Bounds = new Rectangle(20, 78, ClientSize.Width - 40, 22),
            ForeColor = Color.FromArgb(200, 40, 40),
            BackColor = theme.Colors.Surface,
        };

        _input.TextChanged += (_, _) => _error.Text = string.Empty;

        var ok = new Button
        {
            Text = "OK",
            DialogResult = DialogResult.None,
            Bounds = new Rectangle(ClientSize.Width - 190, ClientSize.Height - 46, 82, 30),
            FlatStyle = FlatStyle.System,
        };
        ok.Click += (_, _) =>
        {
            string value = _input.Text.Trim();
            if (DocumentSource.IsWebUrl(value))
            {
                Url = value;
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                _error.Text = _invalidMessage;
                _input.Focus();
                _input.SelectAll();
            }
        };

        var cancel = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Bounds = new Rectangle(ClientSize.Width - 102, ClientSize.Height - 46, 82, 30),
            FlatStyle = FlatStyle.System,
        };

        Controls.AddRange([label, _input, _error, ok, cancel]);
        AcceptButton = ok;
        CancelButton = cancel;
        Shown += (_, _) =>
        {
            _input.Focus();
            _input.SelectAll();
        };
    }

    public string Url { get; private set; } = string.Empty;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        WindowChrome.Apply(Handle, _theme.IsDark, _theme.Colors.Surface, _theme.Colors.Text);
    }
}
