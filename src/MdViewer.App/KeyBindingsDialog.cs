using System.Drawing;
using System.Windows.Forms;
using MdViewer.Render.Theming;

namespace MdViewer.App;

/// <summary>W15: dialog that edits a copy of the key map (Cancel is isolated, OK publishes it).</summary>
public sealed class KeyBindingsDialog : Form
{
    private readonly KeyMap _working;
    private readonly Theme _theme;
    private readonly DataGridView _list;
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
            BackColor = theme.Colors.Surface,
        };

        _list = new DataGridView
        {
            Location = new Point(12, 58),
            Size = new Size(616, 301),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            AllowUserToOrderColumns = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false,
            ColumnHeadersHeight = 28,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            EnableHeadersVisualStyles = false,
            BackgroundColor = theme.IsDark ? theme.Colors.Elevated : theme.Colors.Surface,
            GridColor = theme.Colors.Border,
            BorderStyle = BorderStyle.FixedSingle,
            ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = theme.IsDark ? theme.Colors.Canvas : theme.Colors.Elevated,
                ForeColor = theme.Colors.TextMuted,
                SelectionBackColor = theme.IsDark ? theme.Colors.Canvas : theme.Colors.Elevated,
                Alignment = DataGridViewContentAlignment.MiddleLeft,
            },
            DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = theme.IsDark ? theme.Colors.Elevated : theme.Colors.Surface,
                ForeColor = theme.Colors.Text,
                SelectionBackColor = theme.Colors.AccentSoft,
                SelectionForeColor = theme.Colors.Text,
                Font = new Font("Segoe UI", 9.5f),
            },
            RowTemplate = { Height = 28 },
        };
        _list.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = L.T("keys.col.action"), FillWeight = 34, SortMode = DataGridViewColumnSortMode.NotSortable });
        _list.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = L.T("keys.col.current"), FillWeight = 33, SortMode = DataGridViewColumnSortMode.NotSortable });
        _list.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = L.T("keys.col.default"), FillWeight = 33, SortMode = DataGridViewColumnSortMode.NotSortable });

        _status = new Label
        {
            Text = string.Empty,
            Location = new Point(12, 366),
            Size = new Size(616, 22),
            AutoEllipsis = true,
            ForeColor = theme.Colors.Text,
            BackColor = theme.Colors.Surface,
        };

        _assign = MakeButton(L.T("keys.assign"), 12, 130);
        _resetOne = MakeButton(L.T("keys.resetOne"), 150, 150);
        _resetAll = MakeButton(L.T("keys.reset"), 308, 118);
        _ok = MakeButton(L.T("keys.ok"), 436, 92);
        _cancel = MakeButton(L.T("keys.cancel"), 536, 92);

        _list.SelectionChanged += (_, _) =>
        {
            if (_list.SelectedRows.Count > 0)
            {
                _selected = _list.SelectedRows[0].Index;
            }

            UpdateButtons();
        };
        _list.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                BeginCapture();
            }
        };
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

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        WindowChrome.Apply(Handle, _theme.IsDark, _theme.Colors.Surface, _theme.Colors.Text);
    }

    private ThemeButton MakeButton(string text, int x, int width)
    {
        return new ThemeButton(text, _theme)
        {
            Location = new Point(x, 398),
            Width = width,
            Height = 30,
        };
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
        if (_list.SelectedRows.Count > 0)
        {
            selected = _list.SelectedRows[0].Index;
        }

        _list.Rows.Clear();
        foreach (KeyCommand command in KeyMap.Commands)
        {
            string current = _working.ChordFor(command.Id);
            string fallback = _working.DefaultChordFor(command.Id);
            int rowIndex = _list.Rows.Add(L.T(command.LabelKey), current, fallback);
            DataGridViewRow row = _list.Rows[rowIndex];
            Color currentColor = string.Equals(current, fallback, StringComparison.Ordinal)
                ? _theme.Colors.Text
                : _theme.Colors.Accent;
            row.Cells[1].Style.ForeColor = currentColor;
            row.Cells[1].Style.SelectionForeColor = currentColor;
            row.Cells[2].Style.ForeColor = _theme.Colors.TextMuted;
            row.Cells[2].Style.SelectionForeColor = _theme.Colors.TextMuted;
        }

        if (selected >= 0 && selected < _list.Rows.Count)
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
        if (index < 0 || index >= _list.Rows.Count)
        {
            return;
        }

        _selected = index;
        _list.ClearSelection();
        _list.CurrentCell = _list.Rows[index].Cells[0];
        _list.Rows[index].Selected = true;
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        bool hasSelection = _selected >= 0 && _selected < KeyMap.Commands.Length && _list.Rows.Count > 0;
        _list.Enabled = !_capturing;
        _assign.Enabled = !_capturing && hasSelection;
        _resetOne.Enabled = !_capturing && hasSelection && !_working.IsDefault(SelectedCommandId);
        _resetAll.Enabled = !_capturing;
        _ok.Enabled = !_capturing;
        _cancel.Enabled = true;
    }
}
