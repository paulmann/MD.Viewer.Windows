using System.Drawing;
using System.Text;
using MdViewer.Render.Text;

namespace MdViewer.Render.Layout;

/// <summary>One run of selectable text with its absolute rectangle in layout coordinates.</summary>
public sealed class SelectableRun
{
    public required Run Run { get; init; }

    /// <summary>Character offset of the run inside its line.</summary>
    public required int Start { get; init; }

    /// <summary>Absolute left edge of the run in layout coordinates.</summary>
    public required float X { get; init; }

    public required float Width { get; init; }

    public float End => X + Width;
}

/// <summary>A visually laid-out line of selectable text.</summary>
public sealed class SelectableLine
{
    public List<SelectableRun> Runs { get; } = [];

    public string Text { get; set; } = string.Empty;

    public float Left { get; set; }

    public float Right { get; set; }

    public float Top { get; set; }

    public float Height { get; set; }

    public float Bottom => Top + Height;

    /// <summary>Global character offset of the first character of the line.</summary>
    public int Start { get; set; }

    public int End => Start + Text.Length;
}

/// <summary>
/// Flattens the measured layout into a linear, copyable text with per-character geometry.
/// Used by the rendered view for selection, copy and keyboard navigation.
/// </summary>
public sealed class TextSelectionMap
{
    private readonly StringBuilder _text = new();

    public List<SelectableLine> Lines { get; } = [];

    /// <summary>Selected document text; lines are joined with '\n'.</summary>
    public string Text => Lines.Count == 0 ? string.Empty : _text.ToString(0, Math.Max(0, _text.Length - 1));

    public int Length => Lines.Count == 0 ? 0 : _text.Length - 1;

    public static TextSelectionMap Build(DocumentLayout layout)
    {
        var map = new TextSelectionMap();
        foreach (BlockLayout block in layout.Blocks)
        {
            block.CollectText(map);
        }

        return map;
    }

    /// <summary>Adds all shaped lines of a block starting at (<paramref name="left"/>, <paramref name="top"/>).</summary>
    public void AddShaped(ShapedText text, float left, float top)
    {
        float y = top;
        foreach (ShapedLine line in text.Lines)
        {
            AddRuns(line.Runs, left, y, line.Height, line.Width);
            y += line.Height;
        }
    }

    /// <summary>Adds one line of positioned runs.</summary>
    public void AddRuns(IReadOnlyList<Run> runs, float left, float top, float height, float lineWidth = 0f)
    {
        var line = new SelectableLine { Top = top, Height = height, Start = _text.Length };
        var sb = new StringBuilder();
        float minX = float.MaxValue;
        float maxX = float.MinValue;
        float prevEnd = float.MinValue;

        foreach (Run run in runs)
        {
            if (run.Text.Length == 0)
            {
                continue;
            }

            float runX = left + run.X;

            // The shaper turns spaces into horizontal gaps instead of runs: put a
            // single space back where the gap between neighbouring runs says so.
            if (sb.Length > 0)
            {
                float gap = runX - prevEnd;
                float em = MathF.Max(1f, run.Style.Font.Size);
                if (gap > em * 0.16f)
                {
                    sb.Append(' ');
                }
            }

            line.Runs.Add(new SelectableRun
            {
                Run = run,
                Start = sb.Length,
                X = runX,
                Width = run.Width,
            });
            sb.Append(run.Text);
            minX = MathF.Min(minX, runX);
            maxX = MathF.Max(maxX, runX + run.Width);
            prevEnd = runX + run.Width;
        }

        if (sb.Length == 0)
        {
            return;
        }

        line.Text = sb.ToString();
        line.Left = minX == float.MaxValue ? left : minX;
        line.Right = maxX == float.MinValue ? MathF.Max(left, left + lineWidth) : MathF.Max(maxX, left + lineWidth);
        if (line.Right < line.Left)
        {
            line.Right = line.Left;
        }

        Lines.Add(line);
        _text.Append(line.Text).Append('\n');
    }

    /// <summary>Finds the line containing a global character offset (binary search).</summary>
    public int LineIndexAt(int offset)
    {
        int lo = 0;
        int hi = Lines.Count - 1;
        int found = 0;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            SelectableLine line = Lines[mid];
            if (offset < line.Start)
            {
                hi = mid - 1;
            }
            else
            {
                found = mid;
                if (offset <= line.End)
                {
                    return mid;
                }

                lo = mid + 1;
            }
        }

        return Math.Clamp(found, 0, Math.Max(0, Lines.Count - 1));
    }

    /// <summary>Finds the line whose box is nearest to a layout point.</summary>
    public SelectableLine? NearestLine(float y)
    {
        SelectableLine? best = null;
        float bestDistance = float.MaxValue;
        foreach (SelectableLine line in Lines)
        {
            if (y >= line.Top && y <= line.Bottom)
            {
                return line;
            }

            float distance = y < line.Top ? line.Top - y : y - line.Bottom;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = line;
            }
        }

        return best;
    }
}
