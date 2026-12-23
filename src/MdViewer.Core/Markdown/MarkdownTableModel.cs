using System.Text;

namespace MdViewer.Core.Markdown;

/// <summary>A GFM pipe table model: read the table under the caret, edit it, write it back.</summary>
public sealed class MarkdownTableModel
{
    public List<string> Headers { get; } = [];

    /// <summary>Per-column delimiter cells: <c>---</c>, <c>:---</c>, <c>---:</c> or <c>:---:</c>.</summary>
    public List<string> Aligns { get; } = [];

    public List<List<string>> Rows { get; } = [];

    public int ColumnCount => Headers.Count;

    public static MarkdownTableModel Create(int columns = 3, int rows = 2)
    {
        var model = new MarkdownTableModel();
        for (int c = 0; c < Math.Max(1, columns); c++)
        {
            model.Headers.Add("Column " + (c + 1));
            model.Aligns.Add("---");
        }

        for (int r = 0; r < Math.Max(0, rows); r++)
        {
            model.AddRow();
        }

        return model;
    }

    public static bool TryParse(IReadOnlyList<string> lines, out MarkdownTableModel? model)
    {
        model = null;
        var parsed = new List<List<string>>();
        foreach (string line in lines)
        {
            if (line.Trim().Length == 0)
            {
                continue;
            }

            parsed.Add(SplitRow(line));
        }

        if (parsed.Count < 2 || !IsDelimiterRow(parsed[1]))
        {
            return false;
        }

        var result = new MarkdownTableModel();
        int columns = Math.Max(parsed[0].Count, parsed[1].Count);
        for (int c = 0; c < columns; c++)
        {
            result.Headers.Add(c < parsed[0].Count ? parsed[0][c] : string.Empty);
            result.Aligns.Add(NormalizeAlign(c < parsed[1].Count ? parsed[1][c] : "---"));
        }

        for (int r = 2; r < parsed.Count; r++)
        {
            var row = new List<string>();
            for (int c = 0; c < columns; c++)
            {
                row.Add(c < parsed[r].Count ? parsed[r][c] : string.Empty);
            }

            result.Rows.Add(row);
        }

        model = result;
        return true;
    }

    public string ToMarkdown()
    {
        var sb = new StringBuilder();
        AppendRow(sb, Headers);
        sb.Append('|');
        for (int c = 0; c < ColumnCount; c++)
        {
            sb.Append(' ').Append(Aligns[c]).Append(" |");
        }

        sb.AppendLine();
        foreach (List<string> row in Rows)
        {
            AppendRow(sb, row);
        }

        return sb.ToString().TrimEnd('\r', '\n');
    }

    private void AppendRow(StringBuilder sb, IReadOnlyList<string> cells)
    {
        sb.Append('|');
        for (int c = 0; c < ColumnCount; c++)
        {
            string cell = c < cells.Count ? cells[c] : string.Empty;
            sb.Append(' ').Append(EscapeCell(cell)).Append(" |");
        }

        sb.AppendLine();
    }

    public List<string> AddRow()
    {
        var row = new List<string>(ColumnCount);
        for (int c = 0; c < ColumnCount; c++)
        {
            row.Add(string.Empty);
        }

        Rows.Add(row);
        return row;
    }

    public void AddColumn(string header = "Column")
    {
        Headers.Add(header);
        Aligns.Add("---");
        foreach (List<string> row in Rows)
        {
            row.Add(string.Empty);
        }
    }

    public bool RemoveRow(int index)
    {
        if (index < 0 || index >= Rows.Count)
        {
            return false;
        }

        Rows.RemoveAt(index);
        return true;
    }

    public bool RemoveColumn(int index)
    {
        if (index < 0 || index >= ColumnCount || ColumnCount <= 1)
        {
            return false;
        }

        Headers.RemoveAt(index);
        Aligns.RemoveAt(index);
        foreach (List<string> row in Rows)
        {
            if (index < row.Count)
            {
                row.RemoveAt(index);
            }
        }

        return true;
    }

    public static bool IsTableLine(string line) => line.TrimStart().StartsWith('|');

    private static bool IsDelimiterRow(IReadOnlyList<string> cells)
    {
        if (cells.Count == 0)
        {
            return false;
        }

        foreach (string cell in cells)
        {
            string value = cell.Trim();
            int dashes = value.Count(c => c == '-');
            if (dashes < 1)
            {
                return false;
            }

            foreach (char c in value)
            {
                if (c is not ('-' or ':'))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static string NormalizeAlign(string cell)
    {
        string value = cell.Trim();
        bool left = value.StartsWith(':');
        bool right = value.EndsWith(':');
        return (left, right) switch
        {
            (true, true) => ":---:",
            (true, false) => ":---",
            (false, true) => "---:",
            _ => "---",
        };
    }

    private static List<string> SplitRow(string line)
    {
        string trimmed = line.Trim();
        if (trimmed.StartsWith('|'))
        {
            trimmed = trimmed[1..];
        }

        if (trimmed.EndsWith('|') && !trimmed.EndsWith("\\|", StringComparison.Ordinal))
        {
            trimmed = trimmed[..^1];
        }

        var cells = new List<string>();
        var cell = new StringBuilder();
        for (int i = 0; i < trimmed.Length; i++)
        {
            char c = trimmed[i];
            if (c == '\\' && i + 1 < trimmed.Length && trimmed[i + 1] == '|')
            {
                cell.Append('|');
                i++;
            }
            else if (c == '|')
            {
                cells.Add(cell.ToString().Trim());
                cell.Clear();
            }
            else
            {
                cell.Append(c);
            }
        }

        cells.Add(cell.ToString().Trim());
        return cells;
    }

    private static string EscapeCell(string value) =>
        value.Replace("|", "\\|", StringComparison.Ordinal).Replace("\r", string.Empty, StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);
}
