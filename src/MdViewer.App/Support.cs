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
        ClientSize = new Size(560, 340);
        BackColor = theme.Colors.Surface;
        ForeColor = theme.Colors.Text;

        var text = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = theme.Colors.Surface,
            ForeColor = theme.Colors.Text,
            Font = new Font("Segoe UI", 10.5f),
            Text = body.Replace("\n", Environment.NewLine),
            Bounds = new Rectangle(22, 20, ClientSize.Width - 44, ClientSize.Height - 84),
            ScrollBars = ScrollBars.Vertical,
        };

        var ok = new Button
        {
            Text = "OK",
            DialogResult = DialogResult.OK,
            Bounds = new Rectangle(ClientSize.Width - 108, ClientSize.Height - 48, 86, 30),
            FlatStyle = FlatStyle.System,
        };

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

/// <summary>Paginates the rendered document for <see cref="PrintDocument"/>.</summary>
public sealed class DocumentPrinter
{
    private readonly MarkdownRenderer _renderer;
    private readonly string _title;
    private List<PageSpan>? _pages;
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

    /// <summary>Total pages after the first layout pass (0 until the first page is printed).</summary>
    public int TotalPages => _pages?.Count ?? 0;

    public void PrintPage(object? sender, PrintPageEventArgs e)
    {
        Graphics g = e.Graphics!;
        Rectangle margin = e.MarginBounds;
        float contentWidth = margin.Width;

        DocumentLayout? layout = _renderer.EnsureLayout(contentWidth);
        if (layout is null)
        {
            e.HasMorePages = false;
            return;
        }

        _pages ??= PagePaginator.Paginate(layout, margin.Height);
        while (_pageIndex < _pages.Count && (_pageIndex + 1 < PageFrom || _pageIndex + 1 > PageTo))
        {
            _pageIndex++;
        }

        if (_pageIndex >= _pages.Count)
        {
            e.HasMorePages = false;
            return;
        }

        PageSpan page = _pages[_pageIndex];
        g.SmoothingMode = SmoothingMode.AntiAlias;

        GraphicsState state = g.Save();
        g.TranslateTransform(margin.Left, margin.Top);
        g.SetClip(new RectangleF(0f, 0f, contentWidth, margin.Height), System.Drawing.Drawing2D.CombineMode.Intersect);
        g.TranslateTransform(0f, -page.Start);
        _renderer.PaintContent(g, 0f);
        g.Restore(state);

        Font footerFont = _renderer.Fonts.UiFont(8.5f);
        using var brush = new SolidBrush(ThemeCatalog.Light.Colors.TextFaint);
        string footer = (_pageIndex + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)
            + " / " + _pages.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
        float footerWidth = _renderer.Fonts.Measure(footer, footerFont);
        g.DrawString(footer, footerFont, brush, margin.Left + (margin.Width - footerWidth) / 2f, margin.Bottom + 10f);

        if (_title.Length > 0)
        {
            string header = _title.Length > 90 ? _title[..87] + "…" : _title;
            g.DrawString(header, footerFont, brush, margin.Left, margin.Top - footerFont.Height - 8f);
        }

        _pageIndex++;
        bool more = false;
        while (_pageIndex < _pages.Count)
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
}





