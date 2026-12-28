using System.Drawing;
using System.Windows.Forms;
using MdViewer.Render.Theming;

namespace MdViewer.App;

/// <summary>W15: dialog that edits a copy of the key map (Cancel is isolated, OK publishes it).</summary>
public sealed class KeyBindingsDialog : Form
{
    private readonly KeyMap _working;
    private readonly Theme _theme;
    private readonly ListView _list;
    private readonly Label _hint;
    private readonly Label _status;
    private readonly Button _assign;
    private readonly Button _resetOne;
    private readonly Button _resetAll;
    private readonly Button _ok;
    private readonly Button _cancel;

    private int _selected;
    private bool _capturing;

    public KeyBindingsDialog(KeyMap map, Theme theme)
    {
        ArgumentNullException.ThrowIfNull(map);
        _working = KeyMap.FromJson(map.ToJson());
        _theme = theme;
        Original = map;

        Text = L.T("keys.title");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        KeyPreview = true;
        ClientSize = new Size(640, 444);
        Font = new Font("Segoe UI", 9.5f);
        BackColor = theme.Colors.Surface;
        ForeColor = theme.Colors.Text;
        Icon = AppIcon.Create();

        _hint = new Label
        {
            Text = L.T("keys.hint"),
            Location = new Point(12, 10),
            Size = new Size(616, 44),
            ForeColor = theme.Colors.TextMuted,
        };

        _list = new ListView
        {
            Location = new Point(12, 58),
            Size = new Size(616, 301),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = false,
            HideSelection = false,
            GridLines = false,
            HeaderStyle = ColumnHeaderStyle.Nonclickable,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = theme.IsDark ? theme.Colors.Elevated : theme.Colors.Surface,
            ForeColor = theme.Colors.Text,
        };
        _list.Columns.Add(L.T("keys.col.action"), 250);
        _list.Columns.Add(L.T("keys.col.current"), 170);
        _list.Columns.Add(L.T("keys.col.default"), 160);

        _status = new Label
        {
            Text = string.Empty,
            Location = new Point(12, 366),
            Size = new Size(616, 22),
            AutoEllipsis = true,
        };

        _assign = new Button { Text = L.T("keys.assign"), Location = new Point(12, 398), Width = 130, Height = 30 };
        _resetOne = new Button { Text = L.T("keys.resetOne"), Location = new Point(150, 398), Width = 150, Height = 30 };
        _resetAll = new Button { Text = L.T("keys.reset"), Location = new Point(308, 398), Width = 118, Height = 30 };
        _ok = new Button { Text = L.T("keys.ok"), Location = new Point(436, 398), Width = 92, Height = 30 };
        _cancel = new Button { Text = L.T("keys.cancel"), Location = new Point(536, 398), Width = 92, Height = 30 };

        _list.SelectedIndexChanged += (_, _) =>
        {
            if (_list.SelectedIndices.Count > 0)
            {
                _selected = _list.SelectedIndices[0];
            }

            UpdateButtons();
        };
        _list.DoubleClick += (_, _) => BeginCapture();
        _list.KeyDown += (_, e) =>
        {
            if (!_capturing && e.KeyCode is Keys.Enter or Keys.F2)
            {
                BeginCapture();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        };
        _assign.Click += (_, _) => BeginCapture();
        _resetOne.Click += (_, _) => ResetSelected();
        _resetAll.Click += (_, _) => ResetAll();
        _ok.Click += (_, _) => Confirm();
        _cancel.Click += (_, _) => CancelDialog();
        _ok.DialogResult = DialogResult.None;
        _cancel.DialogResult = DialogResult.Cancel;

        Controls.AddRange([_hint, _list, _status, _assign, _resetOne, _resetAll, _ok, _cancel]);
        RefreshList();
        SelectIndex(0);
    }

    public KeyMap Original { get; }

    public KeyMap Working => _working;

    public KeyMap? ResultMap { get; private set; }

    public string StatusText => _status.Text;

    public bool ShowStatus => _status.Visible;

    public bool IsCapturing => _capturing;

    public string SelectedCommandId => KeyMap.Commands[Math.Clamp(_selected, 0, KeyMap.Commands.Length - 1)].Id;

    public void SelectCommand(string id)
    {
        int index = Array.FindIndex(KeyMap.Commands, c => c.Id == id);
        if (index < 0)
        {
            return;
        }

        _selected = index;
        SelectIndex(index);
    }

    /// <summary>Starts listening for the replacement shortcut of the selected action.</summary>
    public void BeginCapture()
    {
        if (_selected < 0 || _selected >= KeyMap.Commands.Length)
        {
            return;
        }

        _capturing = true;
        _status.Text = string.Format(L.T("keys.capturePrompt"), L.T(KeyMap.Commands[_selected].LabelKey));
        _status.Visible = true;
        UpdateButtons();
    }

    /// <summary>Stops shortcut capture without changing the working map.</summary>
    public void CancelCapture()
    {
        if (!_capturing)
        {
            return;
        }

        _capturing = false;
        _status.Text = string.Empty;
        UpdateButtons();
    }

    /// <summary>Handles a key press while capture mode is active; returns true when consumed.</summary>
    public bool HandleCaptureKey(Keys keyData)
    {
        if (!_capturing)
        {
            return false;
        }

        int keyCode = (int)(keyData & Keys.KeyCode);
        if (keyCode == (int)Keys.Escape)
        {
            CancelCapture();
            return true;
        }

        if (keyCode is 0 or (int)Keys.ControlKey or (int)Keys.ShiftKey or (int)Keys.Menu or (int)Keys.LWin or (int)Keys.RWin)
        {
            return true;
        }

        string chord = KeyMap.NormalizeChord(keyData);
        if (chord.Length > 0)
        {
            TryCapture(chord, out _);
        }

        return true;
    }

    public bool TryCapture(string chord, out string error)
    {
        string commandId = SelectedCommandId;
        if (!_working.TryBind(commandId, chord, out error))
        {
            ShowCaptureError(chord, error);
            return false;
        }

        _status.Text = string.Format(L.T("keys.captured"), L.T(KeyMap.Commands[_selected].LabelKey), _working.ChordFor(commandId));
        _status.Visible = true;
        _capturing = false;
        RefreshList();
        SelectIndex(_selected);
        return true;
    }

    /// <summary>Restores the default shortcut of the selected action only.</summary>
    public void ResetSelected()
    {
        if (_selected < 0 || _selected >= KeyMap.Commands.Length)
        {
            return;
        }

        string commandId = SelectedCommandId;
        if (!_working.TryReset(commandId, out string error))
        {
            ShowCaptureError(_working.DefaultChordFor(commandId), error);
            return;
        }

        _capturing = false;
        _status.Text = string.Format(L.T("keys.resetOneDone"), L.T(KeyMap.Commands[_selected].LabelKey));
        _status.Visible = true;
        RefreshList();
        SelectIndex(_selected);
    }

    public void ResetAll()
    {
        _capturing = false;
        _working.Reset();
        _status.Text = L.T("keys.resetDone");
        _status.Visible = true;
        RefreshList();
        SelectIndex(_selected);
    }

    public void Confirm()
    {
        _capturing = false;
        ResultMap = KeyMap.FromJson(_working.ToJson());
        DialogResult = DialogResult.OK;
        Close();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_capturing && HandleCaptureKey(keyData))
        {
            return true;
        }

        if (!_capturing && keyData == Keys.Escape)
        {
            CancelDialog();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    private static string CommandLabel(string id)
    {
        KeyCommand? command = KeyMap.Commands.FirstOrDefault(c => string.Equals(c.Id, id, StringComparison.Ordinal));
        return command is null ? id : L.T(command.LabelKey);
    }

    private void CancelDialog()
    {
        ResultMap = null;
        DialogResult = DialogResult.Cancel;
        Close();
    }

    private void ShowCaptureError(string chord, string error)
    {
        if (error.Contains("conflict", StringComparison.OrdinalIgnoreCase))
        {
            string owner = error.Replace("conflict with ", string.Empty, StringComparison.Ordinal);
            _status.Text = string.Format(L.T("keys.conflict"), chord, CommandLabel(owner));
        }
        else
        {
            _status.Text = string.Format(L.T("keys.unknown"), chord);
        }

        _status.Visible = true;
        UpdateButtons();
    }

    private void RefreshList()
    {
        int selected = _selected;
        if (_list.SelectedIndices.Count > 0)
        {
            selected = _list.SelectedIndices[0];
        }

        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (KeyCommand command in KeyMap.Commands)
        {
            var item = new ListViewItem(L.T(command.LabelKey));
            string current = _working.ChordFor(command.Id);
            string fallback = _working.DefaultChordFor(command.Id);
            item.SubItems.Add(current);
            item.SubItems.Add(fallback);
            item.UseItemStyleForSubItems = false;
            item.SubItems[1].ForeColor = string.Equals(current, fallback, StringComparison.Ordinal)
                ? _theme.Colors.Text
                : _theme.Colors.Accent;
            item.SubItems[2].ForeColor = _theme.Colors.TextMuted;
            _list.Items.Add(item);
        }

        _list.EndUpdate();
        if (selected >= 0 && selected < _list.Items.Count)
        {
            SelectIndex(selected);
        }
        else
        {
            UpdateButtons();
        }
    }

    private void SelectIndex(int index)
    {
        if (index < 0 || index >= _list.Items.Count)
        {
            return;
        }

        _selected = index;
        _list.SelectedIndices.Clear();
        _list.SelectedIndices.Add(index);
        if (_list.IsHandleCreated)
        {
            _list.EnsureVisible(index);
        }

        UpdateButtons();
    }

    private void UpdateButtons()
    {
        bool hasSelection = _list.SelectedIndices.Count > 0 && _selected >= 0 && _selected < KeyMap.Commands.Length;
        _list.Enabled = !_capturing;
        _assign.Enabled = !_capturing && hasSelection;
        _resetOne.Enabled = !_capturing && hasSelection && !_working.IsDefault(SelectedCommandId);
        _resetAll.Enabled = !_capturing;
        _ok.Enabled = !_capturing;
        _cancel.Enabled = true;
    }
}
