using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MdViewer.Core.Markdown;
using MdViewer.Core.Text;
using MdViewer.Render;
using MdViewer.Render.Layout;
using MdViewer.Render.Theming;

namespace MdViewer.App;

/// <summary>
/// Runs the real Markdown renderer on the object being edited so the preview
/// below the fields is the actual output, updated on every keystroke.
/// </summary>
public sealed class MarkdownSnippetPreview : Control
{
    private readonly Theme _theme;
    private readonly string? _documentPath;
    private readonly MarkdownOptions _options;
    private readonly MarkdownRenderer _renderer;
    private string? _markdown;

    public MarkdownSnippetPreview(Theme theme, string? documentPath, MarkdownOptions? options = null)
    {
        _theme = theme;
        _documentPath = documentPath;
        _options = options ?? MarkdownOptions.Default;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        BackColor = theme.Colors.Surface;
        _renderer = new MarkdownRenderer(theme, DeviceDpi / 96f);
        _renderer.Images.AllowRemoteImages = false;
    }

    /// <summary>Last rendered Markdown source.</summary>
    public string RenderedMarkdown => _markdown ?? string.Empty;

    /// <summary>Options the preview parses with (test hook).</summary>
    public MarkdownOptions Options => _options;

    /// <summary>Number of laid-out blocks of the last paint (test/diagnostics hook).</summary>
    public int LayoutBlockCount => _renderer.Layout?.Blocks.Count ?? 0;

    public void SetMarkdown(string markdown)
    {
        markdown ??= string.Empty;
        if (string.Equals(_markdown, markdown, StringComparison.Ordinal))
        {
            return;
        }

        _markdown = markdown;
        MarkdownDocument document = new MarkdownParser().Parse(markdown, _options, _documentPath);
        _renderer.SetDocument(document);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(_theme.Colors.Surface);

        using (var border = new Pen(_theme.Colors.Border, 1f))
        {
            g.DrawRectangle(border, 0.5f, 0.5f, ClientSize.Width - 1f, ClientSize.Height - 1f);
        }

        if (_markdown is null)
        {
            return;
        }

        const float padding = 14f;
        float contentWidth = MathF.Max(80f, ClientSize.Width - (padding * 2f));
        DocumentLayout? layout = _renderer.EnsureLayout(contentWidth);

        GraphicsState state = g.Save();
        g.SetClip(new RectangleF(1f, 1f, Math.Max(1f, ClientSize.Width - 2f), Math.Max(1f, ClientSize.Height - 2f)));
        g.TranslateTransform(padding, padding);
        if (layout is not null)
        {
            _renderer.PaintContent(g, 0f);
        }

        g.Restore(state);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        _renderer.SetDpiScale(DeviceDpi / 96f);
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        _renderer.SetDpiScale(DeviceDpi / 96f);
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        _renderer.Invalidate();
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _renderer.Dispose();
        }

        base.Dispose(disposing);
    }
}

/// <summary>
/// Structured editor for one inline Markdown object: every part (link text,
/// image description, addresses, tooltips) has its own field, and the preview
/// underneath follows the changes in real time. Address fields also offer a
/// file chooser while keeping the text editable.
/// </summary>
public sealed class ComplexObjectDialog : Form
{
    private readonly Theme _theme;

    private readonly InlineObject _model;
    private readonly string? _documentPath;
    private readonly List<FieldRef> _fields = [];
    private readonly ToolTip _toolTip;
    private readonly Font _uiFont;
    private readonly Font _headingFont;
    private readonly Font _rawFont;
    private readonly MarkdownSnippetPreview _preview;
    private readonly Label _rawLabel;
    public ComplexObjectDialog(Theme theme, InlineObject obj, string? documentPath = null, MarkdownOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(obj);
        _theme = theme;
        _documentPath = documentPath;
        _model = obj.Clone();
        _toolTip = new ToolTip();
        _uiFont = new Font("Segoe UI", 9.5f);
        _headingFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        _rawFont = new Font("Consolas", 9.5f);

        Text = L.T("object.title");
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = theme.Colors.Surface;
        ForeColor = theme.Colors.Text;
        Font = _uiFont;
        ClientSize = new Size(720, 420);

        var hint = new Label
        {
            Text = L.T("object.hint"),
            Location = new Point(16, 12),
            Size = new Size(ClientSize.Width - 32, 24),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            ForeColor = theme.Colors.TextMuted,
            BackColor = theme.Colors.Surface,
            AutoEllipsis = true,
        };

        int y = 44;
        switch (_model.Kind)
        {
            case InlineObjectKind.Link:
                y = AddField(y, "object.linkText", m => m.LinkText, (m, v) => m.LinkText = v, filePicker: false, imagesOnly: false);
                y = AddField(y, "object.linkUrl", m => m.LinkUrl, (m, v) => m.LinkUrl = v, filePicker: true, imagesOnly: false);
                y = AddField(y, "object.linkTitle", m => m.LinkTitle, (m, v) => m.LinkTitle = v, filePicker: false, imagesOnly: false);
                break;
            case InlineObjectKind.Image:
                y = AddField(y, "object.imageAlt", m => m.ImageAlt, (m, v) => m.ImageAlt = v, filePicker: false, imagesOnly: false);
                y = AddField(y, "object.imageUrl", m => m.ImageUrl, (m, v) => m.ImageUrl = v, filePicker: true, imagesOnly: true);
                y = AddField(y, "object.imageTitle", m => m.ImageTitle, (m, v) => m.ImageTitle = v, filePicker: false, imagesOnly: false);
                break;
            default:
                y = AddField(y, "object.imageAlt", m => m.ImageAlt, (m, v) => m.ImageAlt = v, filePicker: false, imagesOnly: false);
                y = AddField(y, "object.imageUrl", m => m.ImageUrl, (m, v) => m.ImageUrl = v, filePicker: true, imagesOnly: true);
                y = AddField(y, "object.imageTitle", m => m.ImageTitle, (m, v) => m.ImageTitle = v, filePicker: false, imagesOnly: false);
                y = AddField(y, "object.linkUrl", m => m.LinkUrl, (m, v) => m.LinkUrl = v, filePicker: true, imagesOnly: false);
                y = AddField(y, "object.linkTitle", m => m.LinkTitle, (m, v) => m.LinkTitle = v, filePicker: false, imagesOnly: false);
                break;
        }

        int buttonsHeight = 54;
        int rawHeight = 42;
        int previewTop = y + 26;
        int previewHeight = Math.Max(100, ClientSize.Height - previewTop - rawHeight - buttonsHeight - 12);
        int requiredClient = previewTop + previewHeight + rawHeight + buttonsHeight + 12;
        ClientSize = new Size(720, Math.Max(ClientSize.Height, requiredClient));
        MinimumSize = new Size(560 + (Width - ClientSize.Width), requiredClient + (Height - ClientSize.Height));

        var previewLabel = new Label
        {
            Text = L.T("object.preview"),
            Location = new Point(16, y + 4),
            Size = new Size(200, 20),
            ForeColor = theme.Colors.Text,
            BackColor = theme.Colors.Surface,
            Font = _headingFont,
        };

        _preview = new MarkdownSnippetPreview(theme, documentPath, options)
        {
            Location = new Point(16, previewTop),
            Size = new Size(ClientSize.Width - 32, previewHeight),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
        };

        _rawLabel = new Label
        {
            Location = new Point(16, previewTop + previewHeight + 6),
            Size = new Size(ClientSize.Width - 32, rawHeight - 6),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            ForeColor = theme.Colors.TextMuted,
            BackColor = theme.Colors.Surface,
            Font = _rawFont,
            UseMnemonic = false,
            AutoEllipsis = true,
            BorderStyle = BorderStyle.FixedSingle,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(6, 0, 6, 0),
        };

        int buttonY = ClientSize.Height - 44;
        var apply = new Button
        {
            Text = L.T("object.apply"),
            Location = new Point(ClientSize.Width - 16 - 104, buttonY),
            Size = new Size(104, 30),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            FlatStyle = FlatStyle.System,
        };
        apply.Click += (_, _) =>
        {
            DialogResult = DialogResult.OK;
            Close();
        };

        var cancel = new Button
        {
            Text = L.T("object.cancel"),
            Location = new Point(ClientSize.Width - 16 - 104 - 8 - 104, buttonY),
            Size = new Size(104, 30),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            FlatStyle = FlatStyle.System,
            DialogResult = DialogResult.Cancel,
        };

        Controls.AddRange([hint, previewLabel, _preview, _rawLabel, apply, cancel]);
        AcceptButton = apply;
        CancelButton = cancel;

        UpdatePreview();
    }


    /// <summary>Edited object after pressing Apply (live model of the fields).</summary>
    public InlineObject Result => _model;

    /// <summary>Inline Markdown produced from the current field values.</summary>
    public string ResultMarkdown => _model.ToMarkdown();

    /// <summary>Number of editable fields for the object kind (test hook).</summary>
    public int FieldCount => _fields.Count;

    /// <summary>Preview control (test hook).</summary>
    public MarkdownSnippetPreview Preview => _preview;

    /// <summary>Updates the model field and returns the edited text box (test hook).</summary>
    public TextBox FieldBox(string labelKey)
    {
        foreach (FieldRef field in _fields)
        {
            if (field.LabelKey == labelKey)
            {
                return field.Box;
            }
        }

        throw new KeyNotFoundException(labelKey);
    }


    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        WindowChrome.Apply(Handle, _theme.IsDark, _theme.Colors.Surface, _theme.Colors.Text);
    }


    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _toolTip.Dispose();
        }

        base.Dispose(disposing);
        if (disposing)
        {
            _uiFont.Dispose();
            _headingFont.Dispose();
            _rawFont.Dispose();
        }
    }


    private static bool IsRemoteReference(string value) =>
        value.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
        || value.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
        || value.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)
        || value.StartsWith("data:", StringComparison.OrdinalIgnoreCase)
        || value.StartsWith("//", StringComparison.Ordinal)
        || value.StartsWith('#')
        || value.StartsWith("ftp://", StringComparison.OrdinalIgnoreCase);

    private int AddField(
        int y,
        string labelKey,
        Func<InlineObject, string> get,
        Action<InlineObject, string> set,
        bool filePicker,
        bool imagesOnly)
    {
        const int labelWidth = 176;
        const int browseWidth = 132;
        var label = new Label
        {
            Text = L.T(labelKey),
            Location = new Point(16, y + 4),
            Size = new Size(labelWidth, 22),
            ForeColor = _theme.Colors.Text,
            BackColor = _theme.Colors.Surface,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
        };

        string initial = get(_model) ?? string.Empty;
        int boxLeft = 16 + labelWidth + 8;
        int boxRight = ClientSize.Width - 16 - (filePicker ? browseWidth + 8 : 0);
        var box = new TextBox
        {
            Text = initial,
            Location = new Point(boxLeft, y),
            Size = new Size(Math.Max(80, boxRight - boxLeft), 26),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            BackColor = _theme.IsDark ? _theme.Colors.Elevated : Color.White,
            ForeColor = _theme.Colors.Text,
            BorderStyle = BorderStyle.FixedSingle,
            AccessibleName = L.T(labelKey),
        };
        box.TextChanged += (_, _) =>
        {
            set(_model, box.Text);
            UpdatePreview();
        };

        Button? browse = null;
        if (filePicker)
        {
            browse = new Button
            {
                Text = L.T("object.browse"),
                Location = new Point(ClientSize.Width - 16 - browseWidth, y),
                Size = new Size(browseWidth, 26),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                FlatStyle = FlatStyle.System,
                AccessibleName = L.T("object.browse"),
            };
            _toolTip.SetToolTip(browse, L.T("object.browseHint"));
            _toolTip.SetToolTip(box, L.T("object.browseHint"));
            browse.Click += (_, _) => BrowseForFile(box, imagesOnly);
        }

        _fields.Add(new FieldRef { Box = box, Browse = browse, LabelKey = labelKey });
        Controls.Add(label);
        Controls.Add(box);
        if (browse is not null)
        {
            Controls.Add(browse);
        }

        return y + 34;
    }


    private void UpdatePreview()
    {
        string markdown = _model.ToMarkdown();
        _preview.SetMarkdown(markdown);
        _rawLabel.Text = markdown;
    }


    private void BrowseForFile(TextBox box, bool imagesOnly)
    {
        using var dialog = new OpenFileDialog
        {
            Title = L.T("object.browse"),
            CheckFileExists = true,
            Filter = imagesOnly
                ? "Images (*.png;*.jpg;*.jpeg;*.gif;*.webp;*.bmp;*.svg)|*.png;*.jpg;*.jpeg;*.gif;*.webp;*.bmp;*.svg|" + L.T("dialog.allFiles") + " (*.*)|*.*"
                : L.T("dialog.allFiles") + " (*.*)|*.*",
        };

        string? documentDirectory = null;
        if (!string.IsNullOrEmpty(_documentPath) && !DocumentSource.IsWebUrl(_documentPath))
        {
            documentDirectory = Path.GetDirectoryName(_documentPath);
            if (!string.IsNullOrEmpty(documentDirectory) && Directory.Exists(documentDirectory))
            {
                dialog.InitialDirectory = documentDirectory;
                string current = box.Text.Trim();
                if (current.Length > 0 && !IsRemoteReference(current)
                    && !PathGuard.IsNetworkPath(current) && !PathGuard.IsDevicePath(current))
                {
                    string candidate;
                    try
                    {
                        candidate = Path.IsPathRooted(current)
                            ? current
                            : Path.GetFullPath(Path.Combine(documentDirectory, current));
                    }
                    catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
                    {
                        candidate = string.Empty;
                    }

                    if (candidate.Length > 0 && File.Exists(candidate))
                    {
                        string? candidateDirectory = Path.GetDirectoryName(candidate);
                        if (!string.IsNullOrEmpty(candidateDirectory) && Directory.Exists(candidateDirectory))
                        {
                            dialog.InitialDirectory = candidateDirectory;
                        }

                        dialog.FileName = Path.GetFileName(candidate);
                    }
                }
            }
        }

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        string chosen = dialog.FileName;
        if (!string.IsNullOrEmpty(documentDirectory))
        {
            try
            {
                chosen = Path.GetRelativePath(documentDirectory, chosen);
            }
            catch
            {
                // keep the absolute path when the relative form cannot be computed
            }
        }

        box.Text = chosen.Replace('\\', '/');
        box.Focus();
        box.SelectionStart = box.Text.Length;
    }


    private sealed class FieldRef
    {
        public required TextBox Box { get; init; }

        public Button? Browse { get; init; }

        public required string LabelKey { get; init; }
    }
}
