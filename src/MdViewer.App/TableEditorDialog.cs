using System.Drawing;
using System.Windows.Forms;
using MdViewer.Core.Markdown;
using MdViewer.Render.Theming;

namespace MdViewer.App;

/// <summary>Modal table editor: edit headers and cells in a grid, add/remove rows and columns.</summary>
public sealed class TableEditorDialog : Form
{
    private readonly Theme _theme;
    private readonly MarkdownTableModel _model;
    private readonly DataGridView _grid;
    private readonly Label _hint;

    public TableEditorDialog(Theme theme, MarkdownTableModel model)
    {
        _theme = theme;
        _model = model;
        Text = L.T("table.title");
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(660, 420);
        MinimumSize = new Size(520, 320);
        BackColor = theme.Colors.Surface;
        ForeColor = theme.Colors.Text;
        Font = new Font("Segoe UI", 9.5f);

        _hint = new Label
        {
            Text = L.T("table.hint"),
            AutoSize = false,
            Location = new Point(16, 12),
            Size = new Size(ClientSize.Width - 32, 22),
            ForeColor = theme.Colors.TextMuted,
            BackColor = theme.Colors.Surface,
        };

        _grid = new DataGridView
        {
            Location = new Point(16, 40),
            Size = new Size(ClientSize.Width - 32, ClientSize.Height - 110),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = theme.IsDark ? theme.Colors.Elevated : Color.White,
            GridColor = theme.Colors.Border,
            BorderStyle = BorderStyle.FixedSingle,
            EditMode = DataGridViewEditMode.EditOnEnter,
            SelectionMode = DataGridViewSelectionMode.CellSelect,
        };
        _grid.DefaultCellStyle.BackColor = theme.IsDark ? theme.Colors.Elevated : Color.White;
        _grid.DefaultCellStyle.ForeColor = theme.Colors.Text;
        _grid.DefaultCellStyle.SelectionBackColor = theme.Colors.AccentSoft;
        _grid.DefaultCellStyle.SelectionForeColor = theme.Colors.Text;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = theme.Colors.TableHeaderBg;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = theme.Colors.Text;
        _grid.EnableHeadersVisualStyles = false;

        Populate();

        int buttonY = ClientSize.Height - 54;
        int x = 16;
        Button Make(string text, Action onClick, int width = 118)
        {
            var button = new Button
            {
                Text = text,
                Location = new Point(x, buttonY),
                Size = new Size(width, 30),
                FlatStyle = FlatStyle.System,
            };
            button.Click += (_, _) => onClick();
            Controls.Add(button);
            x += width + 8;
            return button;
        }

        Make(L.T("table.addRow"), () => Mutate(() => _model.AddRow(), _grid.Rows.Count + 1, 0));
        Make(L.T("table.addColumn"), () => Mutate(() => _model.AddColumn(), -1, _grid.Columns.Count + 1));
        Make(L.T("table.removeRow"), () =>
        {
            int row = _grid.CurrentCell?.RowIndex ?? (_grid.Rows.Count - 1);
            if (row >= 0)
            {
                Mutate(() => _model.RemoveRow(row), Math.Max(0, row - 1), 0);
            }
        });
        Make(L.T("table.removeColumn"), () =>
        {
            int column = _grid.CurrentCell?.ColumnIndex ?? (_grid.Columns.Count - 1);
            if (column >= 0)
            {
                Mutate(() => _model.RemoveColumn(column), 0, Math.Max(0, column - 1));
            }
        });

        var ok = new Button
        {
            Text = L.T("table.apply"),
            Location = new Point(ClientSize.Width - 16 - 92, buttonY),
            Size = new Size(92, 30),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            FlatStyle = FlatStyle.System,
        };
        ok.Click += (_, _) =>
        {
            ReadGrid();
            DialogResult = DialogResult.OK;
            Close();
        };

        var cancel = new Button
        {
            Text = L.T("replace.close"),
            Location = new Point(ClientSize.Width - 16 - 92 - 100, buttonY),
            Size = new Size(92, 30),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            FlatStyle = FlatStyle.System,
            DialogResult = DialogResult.Cancel,
        };

        Controls.AddRange([_hint, _grid, ok, cancel]);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    /// <summary>The edited model after OK.</summary>
    public MarkdownTableModel Result => _model;

    private void Populate()
    {
        _grid.Rows.Clear();
        _grid.Columns.Clear();
        for (int c = 0; c < _model.ColumnCount; c++)
        {
            _grid.Columns.Add("c" + c, "C" + (c + 1));
            _grid.Columns[c].SortMode = DataGridViewColumnSortMode.NotSortable;
        }

        // Row 0 is the header row; styling below marks it as such.
        var rows = new List<string[]> { _model.Headers.ToArray() };
        foreach (List<string> row in _model.Rows)
        {
            rows.Add(row.ToArray());
        }

        foreach (string[] cells in rows)
        {
            int index = _grid.Rows.Add();
            for (int c = 0; c < _model.ColumnCount; c++)
            {
                _grid.Rows[index].Cells[c].Value = c < cells.Length ? cells[c] : string.Empty;
            }
        }

        if (_grid.Rows.Count > 0)
        {
            _grid.Rows[0].DefaultCellStyle.Font = new Font(_grid.Font, FontStyle.Bold);
            _grid.Rows[0].DefaultCellStyle.BackColor = _theme.IsDark ? _theme.Colors.Elevated : Color.FromArgb(245, 247, 250);
            _grid.Rows[0].DefaultCellStyle.ForeColor = _theme.Colors.Text;
        }
    }

    private void ReadGrid()
    {
        _model.Headers.Clear();
        _model.Rows.Clear();
        for (int c = 0; c < _grid.Columns.Count; c++)
        {
            _model.Headers.Add(CellText(0, c));
        }

        while (_model.Aligns.Count < _grid.Columns.Count)
        {
            _model.Aligns.Add("---");
        }

        for (int r = 1; r < _grid.Rows.Count; r++)
        {
            var row = new List<string>();
            for (int c = 0; c < _grid.Columns.Count; c++)
            {
                row.Add(CellText(r, c));
            }

            _model.Rows.Add(row);
        }
    }

    private string CellText(int row, int column) =>
        row >= 0 && row < _grid.Rows.Count && column >= 0 && column < _grid.Columns.Count
            ? (_grid.Rows[row].Cells[column].Value?.ToString() ?? string.Empty)
            : string.Empty;

    private void Mutate(Action apply, int selectRow, int selectColumn)
    {
        ReadGrid();
        apply();
        Populate();
        if (_grid.Rows.Count > 0 && _grid.Columns.Count > 0)
        {
            int row = Math.Clamp(selectRow, 0, _grid.Rows.Count - 1);
            int column = Math.Clamp(selectColumn, 0, _grid.Columns.Count - 1);
            _grid.CurrentCell = _grid.Rows[row].Cells[column];
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        WindowChrome.Apply(Handle, _theme.IsDark, _theme.Colors.Surface, _theme.Colors.Text);
    }
}
