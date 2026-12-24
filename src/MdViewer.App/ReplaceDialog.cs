using System.Drawing;
using System.Windows.Forms;
using MdViewer.Render.Theming;

namespace MdViewer.App;

/// <summary>Modal Find &amp; Replace dialog with search-mode switches.</summary>
public sealed class ReplaceDialog : Form
{
    private readonly Theme _theme;
    private readonly TextBox _find;
    private readonly TextBox _replace;
    private readonly CheckBox _case;
    private readonly CheckBox _word;
    private readonly CheckBox _regex;
    private SearchOptions _options;
    private readonly Label _status;

    public ReplaceDialog(Theme theme, string initialFind, string initialReplace, SearchOptions options, bool canReplace)
    {
        _theme = theme;
        Text = L.T("replace.title");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(520, canReplace ? 252 : 212);
        BackColor = theme.Colors.Surface;
        ForeColor = theme.Colors.Text;
        Font = new Font("Segoe UI", 9.5f);

        var findLabel = new Label
        {
            Text = L.T("replace.find"),
            AutoSize = true,
            Location = new Point(18, 18),
            BackColor = theme.Colors.Surface,
            ForeColor = theme.Colors.Text,
        };
        _find = new TextBox
        {
            Text = initialFind,
            Location = new Point(18, 40),
            Size = new Size(ClientSize.Width - 36, 26),
            BackColor = theme.IsDark ? theme.Colors.Elevated : Color.White,
            ForeColor = theme.Colors.Text,
            BorderStyle = BorderStyle.FixedSingle,
        };

        var replaceLabel = new Label
        {
            Text = L.T("replace.with"),
            AutoSize = true,
            Location = new Point(18, 74),
            BackColor = theme.Colors.Surface,
            ForeColor = theme.Colors.Text,
        };
        _replace = new TextBox
        {
            Text = initialReplace,
            Location = new Point(18, 96),
            Size = new Size(ClientSize.Width - 36, 26),
            BackColor = theme.IsDark ? theme.Colors.Elevated : Color.White,
            ForeColor = theme.Colors.Text,
            BorderStyle = BorderStyle.FixedSingle,
            Enabled = canReplace,
        };

        _case = new CheckBox
        {
            Text = L.T("replace.case"),
            Checked = options.CaseSensitive,
            Location = new Point(18, 132),
            AutoSize = true,
            BackColor = theme.Colors.Surface,
            ForeColor = theme.Colors.Text,
        };
        _word = new CheckBox
        {
            Text = L.T("replace.word"),
            Checked = options.WholeWord,
            Location = new Point(170, 132),
            AutoSize = true,
            BackColor = theme.Colors.Surface,
            ForeColor = theme.Colors.Text,
        };
        _regex = new CheckBox
        {
            Text = L.T("replace.regex"),
            Checked = options.Regex,
            Location = new Point(310, 132),
            AutoSize = true,
            BackColor = theme.Colors.Surface,
            ForeColor = theme.Colors.Text,
            Enabled = canReplace,
        };

        _status = new Label
        {
            Text = canReplace ? string.Empty : L.T("replace.readOnly"),
            AutoEllipsis = true,
            Location = new Point(18, 160),
            Size = new Size(ClientSize.Width - 36, 22),
            BackColor = theme.Colors.Surface,
            ForeColor = theme.Colors.TextMuted,
        };

        var findNext = new Button
        {
            Text = L.T("replace.findNext"),
            Location = new Point(18, ClientSize.Height - 44),
            Size = new Size(112, 30),
            FlatStyle = FlatStyle.System,
        };
        findNext.Click += (_, _) => FindNextRequested?.Invoke(this, EventArgs.Empty);

        var replaceOne = new Button
        {
            Text = L.T("replace.replace"),
            Location = new Point(138, ClientSize.Height - 44),
            Size = new Size(112, 30),
            FlatStyle = FlatStyle.System,
            Enabled = canReplace,
        };
        replaceOne.Click += (_, _) => ReplaceRequested?.Invoke(this, EventArgs.Empty);

        var replaceAll = new Button
        {
            Text = L.T("replace.replaceAll"),
            Location = new Point(258, ClientSize.Height - 44),
            Size = new Size(112, 30),
            FlatStyle = FlatStyle.System,
            Enabled = canReplace,
        };
        replaceAll.Click += (_, _) => ReplaceAllRequested?.Invoke(this, EventArgs.Empty);

        var close = new Button
        {
            Text = L.T("replace.close"),
            Location = new Point(ClientSize.Width - 110, ClientSize.Height - 44),
            Size = new Size(92, 30),
            FlatStyle = FlatStyle.System,
            DialogResult = DialogResult.Cancel,
        };

        Controls.AddRange([findLabel, _find, replaceLabel, _replace, _case, _word, _regex, _status, findNext, replaceOne, replaceAll, close]);
        _options = options;
        _case.CheckedChanged += (_, _) => _options = new SearchOptions(_case.Checked, _word.Checked, _regex.Checked);
        _word.CheckedChanged += (_, _) => _options = new SearchOptions(_case.Checked, _word.Checked, _regex.Checked);
        _regex.CheckedChanged += (_, _) => _options = new SearchOptions(_case.Checked, _word.Checked, _regex.Checked);
        AcceptButton = findNext;
        CancelButton = close;
        Shown += (_, _) =>
        {
            if (string.IsNullOrEmpty(_find.Text))
            {
                _find.Focus();
            }
            else
            {
                _find.Focus();
                _find.SelectAll();
            }
        };
    }

    public event EventHandler? FindNextRequested;

    public event EventHandler? ReplaceRequested;

    public event EventHandler? ReplaceAllRequested;

    public string Query => _find.Text;

    public string Replacement => _replace.Text;

    public SearchOptions Options => _options;

    public void SetStatus(string text) => _status.Text = text;

    public void SetQuery(string text)
    {
        _find.Text = text;
        _find.Focus();
        _find.SelectAll();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        WindowChrome.Apply(Handle, _theme.IsDark, _theme.Colors.Surface, _theme.Colors.Text);
    }
}
