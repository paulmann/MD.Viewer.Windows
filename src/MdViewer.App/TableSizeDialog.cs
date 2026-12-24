using System.Drawing;
using System.Windows.Forms;

namespace MdViewer.App;

/// <summary>W03: asks for the dimensions of the table inserted by the /table command.</summary>
public sealed class TableSizeDialog : Form
{
    private readonly NumericUpDown _rows;
    private readonly NumericUpDown _cols;

    public TableSizeDialog()
    {
        Text = L.T("slash.table.title");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(320, 150);
        Font = new Font("Segoe UI", 9.5f);
        BackColor = SystemColors.Window;
        ForeColor = SystemColors.ControlText;

        var rowsLabel = new Label { Text = L.T("slash.table.rows"), AutoSize = true, Location = new Point(20, 24) };
        _rows = new NumericUpDown { Minimum = 1, Maximum = 50, Value = 2, Location = new Point(140, 20), Width = 120 };
        var colsLabel = new Label { Text = L.T("slash.table.cols"), AutoSize = true, Location = new Point(20, 58) };
        _cols = new NumericUpDown { Minimum = 1, Maximum = 20, Value = 2, Location = new Point(140, 54), Width = 120 };
        var ok = new Button { Text = L.T("slash.ok"), DialogResult = DialogResult.OK, Location = new Point(112, 106), Width = 88 };
        var cancel = new Button { Text = L.T("slash.cancel"), DialogResult = DialogResult.Cancel, Location = new Point(208, 106), Width = 88 };

        Controls.AddRange([rowsLabel, _rows, colsLabel, _cols, ok, cancel]);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    public int Rows => (int)_rows.Value;

    public int Columns => (int)_cols.Value;

    /// <summary>Test hook: sets the spinners without showing the dialog.</summary>
    public void SetSize(int rows, int cols)
    {
        _rows.Value = Math.Clamp(rows, (int)_rows.Minimum, (int)_rows.Maximum);
        _cols.Value = Math.Clamp(cols, (int)_cols.Minimum, (int)_cols.Maximum);
    }
}
