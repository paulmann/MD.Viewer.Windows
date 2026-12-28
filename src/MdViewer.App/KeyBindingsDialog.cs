using System.Drawing;
using System.Windows.Forms;
using MdViewer.Render.Theming;

namespace MdViewer.App;

/// <summary>W15: dialog that edits a copy of the key map (Cancel is isolated, OK publishes it).</summary>
public sealed class KeyBindingsDialog : Form
{
    private readonly KeyMap _working;
    private readonly ListBox _list;
    private readonly Label _hint;
    private readonly Label _status;
    private readonly Button _reset;
    private readonly Button _ok;
    private readonly Button _cancel;

    private int _selected;

    public KeyBindingsDialog(KeyMap map, Theme theme)
    {
        ArgumentNullException.ThrowIfNull(map);
        _working = KeyMap.FromJson(map.ToJson());
        Original = map;

        Text = L.T("keys.title");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        KeyPreview = true;
        ClientSize = new Size(520, 380);
        Font = new Font("Segoe UI", 9.5f);
        BackColor = theme.Colors.Surface;
        ForeColor = theme.Colors.Text;
        Icon = AppIcon.Create();

        _hint = new Label { Text = L.T("keys.hint"), AutoSize = true, Location = new Point(12, 10) };
        _list = new ListBox { Location = new Point(12, 34), Size = new Size(496, 262), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom };
        _status = new Label { Text = string.Empty, AutoSize = true, Location = new Point(12, 304) };
        _reset = new Button { Text = L.T("keys.reset"), Location = new Point(12, 336), Width = 110 };
        _ok = new Button { Text = L.T("keys.ok"), Location = new Point(310, 336), Width = 92 };
        _cancel = new Button { Text = L.T("keys.cancel"), Location = new Point(410, 336), Width = 92 };

        _list.SelectedIndexChanged += (_, _) =>
        {
            if (_list.SelectedIndex >= 0)
            {
                _selected = _list.SelectedIndex;
            }
        };
        _reset.Click += (_, _) => ResetAll();
        _ok.Click += (_, _) => Confirm();
        _cancel.Click += (_, _) => CancelDialog();
        _ok.DialogResult = DialogResult.None;
        _cancel.DialogResult = DialogResult.Cancel;

        Controls.AddRange([_hint, _list, _status, _reset, _ok, _cancel]);
        RefreshList();
        _list.SelectedIndex = 0;
    }

    public KeyMap Original { get; }

    public KeyMap Working => _working;

    public KeyMap? ResultMap { get; private set; }

    public string StatusText => _status.Text;

    public bool ShowStatus => _status.Visible;

    public string SelectedCommandId => KeyMap.Commands[Math.Clamp(_selected, 0, KeyMap.Commands.Length - 1)].Id;

    public void SelectCommand(string id)
    {
        int index = Array.FindIndex(KeyMap.Commands, c => c.Id == id);
        if (index < 0)
        {
            return;
        }

        _selected = index;
        _list.SelectedIndex = index;
    }

    public bool TryCapture(string chord, out string error)
    {
        string commandId = SelectedCommandId;
        if (!_working.TryBind(commandId, chord, out error))
        {
            _status.Text = error.Contains("conflict", StringComparison.OrdinalIgnoreCase)
                ? string.Format(L.T("keys.conflict"), chord, error.Replace("conflict with ", string.Empty, StringComparison.Ordinal))
                : string.Format(L.T("keys.unknown"), chord);
            _status.Visible = true;
            return false;
        }

        _status.Text = string.Format(L.T("keys.captured"), L.T(KeyMap.Commands[_selected].LabelKey), _working.ChordFor(commandId));
        RefreshList();
        _list.SelectedIndex = _selected;
        return true;
    }

    public void ResetAll()
    {
        _working.Reset();
        _status.Text = L.T("keys.resetDone");
        RefreshList();
        _list.SelectedIndex = _selected;
    }

    public void Confirm()
    {
        ResultMap = KeyMap.FromJson(_working.ToJson());
        DialogResult = DialogResult.OK;
        Close();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            CancelDialog();
            e.Handled = true;
            return;
        }

        if (e.KeyCode is Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin or Keys.Tab)
        {
            base.OnKeyDown(e);
            return;
        }

        string chord = KeyMap.NormalizeChord(e.KeyData);
        if (chord.Length > 0)
        {
            TryCapture(chord, out _);
            e.Handled = true;
            e.SuppressKeyPress = true;
            return;
        }

        base.OnKeyDown(e);
    }

    private void CancelDialog()
    {
        ResultMap = null;
        DialogResult = DialogResult.Cancel;
        Close();
    }

    private void RefreshList()
    {
        int selected = _list.SelectedIndex;
        _list.Items.Clear();
        foreach (KeyCommand command in KeyMap.Commands)
        {
            _list.Items.Add($"{L.T(command.LabelKey)} — {_working.ChordFor(command.Id)}");
        }

        if (selected >= 0 && selected < _list.Items.Count)
        {
            _list.SelectedIndex = selected;
        }
    }
}
