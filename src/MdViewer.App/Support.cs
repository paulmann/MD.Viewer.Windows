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
    private int _page;

    public DocumentPrinter(MarkdownDocument document, Theme theme)
    {
        // 100 units per inch (GraphicsUnit.Display) — scale DIPs the same way.
        _renderer = new MarkdownRenderer(ThemeCatalog.Light.WithScale(1f), 100f / 96f);
        _renderer.Images.AllowRemoteImages = true;
        _renderer.SetDocument(document);
        _ = theme;
    }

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

        g.SmoothingMode = SmoothingMode.AntiAlias;

        GraphicsState state = g.Save();
        g.TranslateTransform(margin.Left, margin.Top);
        var pageClip = new RectangleF(0, _page * margin.Height, contentWidth, margin.Height);
        g.SetClip(pageClip);
        _renderer.PaintContent(g, _page * margin.Height);
        g.Restore(state);

        _page++;
        e.HasMorePages = _page * margin.Height < layout.Height;
    }
}





