using System.Drawing;
using System.Windows.Forms;
using MdViewer.Render.Text;
using MdViewer.Render.Theming;

namespace MdViewer.App;

/// <summary>One entry of the command palette: a title, a hint and the action to run.</summary>
public sealed record PaletteItem(string Title, string Detail, Action Execute)
{
    public string SearchText => Detail.Length == 0 ? Title : Title + "  ·  " + Detail;
}

/// <summary>Filtering model behind the palette (pure, covered by tests).</summary>
public sealed class CommandPaletteModel
{
    private readonly List<PaletteItem> _items;

    public CommandPaletteModel(IEnumerable<PaletteItem> items)
    {
        _items = [.. items];
    }

    public IReadOnlyList<PaletteItem> Items => _items;

    public IReadOnlyList<PaletteItem> Filter(string? query, int limit = 60)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return _items.Count <= limit ? _items : _items.GetRange(0, limit);
        }

        string[] terms = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var result = new List<PaletteItem>();
        foreach (PaletteItem item in _items)
        {
            bool matches = true;
            foreach (string term in terms)
            {
                if (!item.SearchText.Contains(term, StringComparison.CurrentCultureIgnoreCase))
                {
                    matches = false;
                    break;
                }
            }

            if (matches)
            {
                result.Add(item);
                if (result.Count >= limit)
                {
                    break;
                }
            }
        }

        return result;
    }
}

/// <summary>Ctrl+K: a filterable list of commands, recent files and document headings.</summary>
public sealed class CommandPaletteForm : Form
{
    private readonly CommandPaletteModel _model;
    private readonly Theme _theme;
    private readonly FontBook _fonts;
    private readonly TextBox _input;
    private readonly ListBox _list;
    private IReadOnlyList<PaletteItem> _filtered = [];
    private bool _empty;

    public CommandPaletteForm(string title, CommandPaletteModel model, Theme theme)
    {
        _model = model;
        _theme = theme;
        _fonts = new FontBook(DeviceDpi / 96f);

        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = theme.Colors.Surface;
        ForeColor = theme.Colors.Text;
        ClientSize = new Size((int)(620 * theme.Scale), (int)(400 * theme.Scale));
        Padding = new Padding((int)(12 * theme.Scale));
        KeyPreview = true;
        Icon = AppIcon.Create();

        _list = new ListBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            BackColor = theme.Colors.Surface,
            ForeColor = theme.Colors.Text,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = (int)(46 * theme.Scale),
            IntegralHeight = false,
            Font = _fonts.UiFont(11f * theme.Scale),
            TabStop = false,
        };
        _list.DrawItem += DrawItem;
        _list.DoubleClick += (_, _) => Choose();
        _list.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Choose();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                Close();
            }
        };

        _input = new TextBox
        {
            Dock = DockStyle.Top,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = theme.Colors.Canvas,
            ForeColor = theme.Colors.Text,
            Font = _fonts.UiFont(12.5f * theme.Scale),
            PlaceholderText = L.T("palette.placeholder"),
        };
        _input.TextChanged += (_, _) => RefreshList();
        _input.KeyDown += (_, e) =>
        {
            switch (e.KeyCode)
            {
                case Keys.Down:
                    MoveSelection(1);
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    break;
                case Keys.Up:
                    MoveSelection(-1);
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    break;
                case Keys.Enter:
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    Choose();
                    break;
                case Keys.Escape:
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    Close();
                    break;
            }
        };

        Controls.Add(_list);
        Controls.Add(_input);
        RefreshList();
    }

    public PaletteItem? SelectedItem { get; private set; }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        WindowChrome.Apply(Handle, _theme.IsDark, _theme.Colors.Surface, _theme.Colors.Text);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _input.Focus();
        _input.SelectAll();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            Close();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void RefreshList()
    {
        _filtered = _model.Filter(_input.Text);
        _empty = _filtered.Count == 0;
        _list.BeginUpdate();
        _list.Items.Clear();
        if (_empty)
        {
            _list.Items.Add(L.T("palette.empty"));
        }
        else
        {
            foreach (PaletteItem item in _filtered)
            {
                _list.Items.Add(item.Title);
            }
        }

        _list.EndUpdate();
        if (_list.Items.Count > 0)
        {
            _list.SelectedIndex = 0;
        }

        _list.Invalidate();
    }

    private void MoveSelection(int delta)
    {
        if (_filtered.Count == 0)
        {
            return;
        }

        int index = Math.Clamp(_list.SelectedIndex + delta, 0, _filtered.Count - 1);
        _list.SelectedIndex = index;
    }

    private void Choose()
    {
        if (_empty || _list.SelectedIndex < 0 || _list.SelectedIndex >= _filtered.Count)
        {
            return;
        }

        SelectedItem = _filtered[_list.SelectedIndex];
        DialogResult = DialogResult.OK;
        Close();
    }

    private void DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0)
        {
            return;
        }

        Graphics g = e.Graphics;
        bool selected = (e.State & DrawItemState.Selected) != 0;
        using (var background = new SolidBrush(selected ? _theme.Colors.AccentSoft : _theme.Colors.Surface))
        {
            g.FillRectangle(background, e.Bounds);
        }

        if (_empty)
        {
            using var emptyBrush = new SolidBrush(_theme.Colors.TextFaint);
            using var emptyFormat = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(L.T("palette.empty"), _fonts.UiFont(10.5f * _theme.Scale), emptyBrush, new RectangleF(e.Bounds.X, e.Bounds.Y, e.Bounds.Width, e.Bounds.Height), emptyFormat);
            e.DrawFocusRectangle();
            return;
        }

        if (e.Index >= _filtered.Count)
        {
            return;
        }

        PaletteItem item = _filtered[e.Index];
        float padding = 12f * _theme.Scale;
        var titleRect = new RectangleF(e.Bounds.X + padding, e.Bounds.Y + (5f * _theme.Scale), e.Bounds.Width - (padding * 2), e.Bounds.Height / 2f);
        var detailRect = new RectangleF(titleRect.X, e.Bounds.Y + (e.Bounds.Height / 2f), titleRect.Width, e.Bounds.Height / 2f);
        using var titleBrush = new SolidBrush(_theme.Colors.Text);
        using var detailBrush = new SolidBrush(_theme.Colors.TextFaint);
        using var format = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        g.DrawString(item.Title, _fonts.UiFont(11.5f * _theme.Scale, FontStyle.Bold), titleBrush, titleRect, format);
        if (item.Detail.Length > 0)
        {
            g.DrawString(item.Detail, _fonts.UiFont(9.6f * _theme.Scale), detailBrush, detailRect, format);
        }

        e.DrawFocusRectangle();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _fonts.Dispose();
        }

        base.Dispose(disposing);
    }
}
