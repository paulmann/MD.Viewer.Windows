using System.Globalization;
using System.Text;

namespace MdViewer.Core.Diagrams;

// ------------------------------------------------------------------ models

public sealed class ErDiagram : MermaidDiagram
{
    public string? Title { get; set; }

    public List<ErEntity> Entities { get; } = [];

    public List<ErRelation> Relations { get; } = [];

    public ErEntity Entity(string name)
    {
        ErEntity? existing = Entities.FirstOrDefault(e => e.Name == name);
        if (existing is not null)
        {
            return existing;
        }

        var created = new ErEntity(name);
        Entities.Add(created);
        return created;
    }
}

public sealed class ErEntity(string name)
{
    public string Name { get; } = name;

    public List<ErAttribute> Attributes { get; } = [];
}

public sealed class ErAttribute(string type, string name, string key, string? comment)
{
    public string Type { get; } = type;

    public string Name { get; } = name;

    /// <summary><c>PK</c>, <c>FK</c>, <c>UK</c> or empty.</summary>
    public string Key { get; } = key;

    public string? Comment { get; } = comment;
}

public sealed class ErRelation(string from, string to, string fromCardinality, string toCardinality, string label)
{
    public string From { get; } = from;

    public string To { get; } = to;

    public string FromCardinality { get; } = fromCardinality;

    public string ToCardinality { get; } = toCardinality;

    public string Label { get; } = label;
}

public sealed class GitGraphDiagram : MermaidDiagram
{
    public string? Title { get; set; }

    public List<string> Branches { get; } = ["main"];

    public List<GitCommit> Commits { get; } = [];
}

public sealed class GitCommit(int lane, int sourceLane, string branch, string label, bool isMerge, string? tag)
{
    public int Lane { get; } = lane;

    public int SourceLane { get; } = sourceLane;

    public string Branch { get; } = branch;

    public string Label { get; } = label;

    public bool IsMerge { get; } = isMerge;

    public string? Tag { get; } = tag;

    public int Order { get; set; }
}

public sealed class MindmapDiagram : MermaidDiagram
{
    public MindNode? Root { get; set; }
}

public sealed class MindNode(string text)
{
    public string Text { get; } = text;

    public List<MindNode> Children { get; } = [];
}

public sealed class TimelineDiagram : MermaidDiagram
{
    public string? Title { get; set; }

    public List<TimelinePeriod> Periods { get; } = [];
}

public sealed class TimelinePeriod(string period)
{
    public string Period { get; } = period;

    public List<string> Events { get; } = [];
}

public sealed class QuadrantDiagram : MermaidDiagram
{
    public string? Title { get; set; }

    public string? XLow { get; set; }

    public string? XHigh { get; set; }

    public string? YLow { get; set; }

    public string? YHigh { get; set; }

    public string?[] Quadrants { get; } = new string?[4];

    public List<QuadrantPoint> Points { get; } = [];
}

public sealed class QuadrantPoint(string label, float x, float y)
{
    public string Label { get; } = label;

    /// <summary>0…1, left to right.</summary>
    public float X { get; } = Math.Clamp(x, 0f, 1f);

    /// <summary>0…1, bottom to top.</summary>
    public float Y { get; } = Math.Clamp(y, 0f, 1f);
}

public sealed class XyChartDiagram : MermaidDiagram
{
    public string? Title { get; set; }

    public string? XLabel { get; set; }

    public string? YLabel { get; set; }

    public List<string> Categories { get; } = [];

    public float Min { get; set; }

    public float Max { get; set; } = 1f;

    public bool HasRange { get; set; }

    public List<float> Bars { get; } = [];

    public List<float> Lines { get; } = [];
}

public sealed class BlockDiagram : MermaidDiagram
{
    public int Columns { get; set; } = 3;

    public List<BlockItem> Blocks { get; } = [];
}

public sealed class BlockItem(string id, string label, int span)
{
    public string Id { get; } = id;

    public string Label { get; } = label;

    public int Span { get; } = Math.Clamp(span, 1, 12);
}

// ----------------------------------------------------------------- parsers

/// <summary>erDiagram: entities with attributes and labelled relationships.</summary>
public static class MermaidEr
{
    public static bool TryParse(string source, out ErDiagram? diagram, out string? error)
    {
        diagram = null;
        error = null;
        var result = new ErDiagram();
        bool sawHeader = false;
        ErEntity? current = null;

        foreach (string raw in source.Replace("\r\n", "\n").Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            if (!sawHeader)
            {
                if (!line.StartsWith("erDiagram", StringComparison.OrdinalIgnoreCase))
                {
                    error = "not an erDiagram";
                    return false;
                }

                sawHeader = true;
                continue;
            }

            if (line.StartsWith("title ", StringComparison.OrdinalIgnoreCase))
            {
                result.Title = MermaidDiagrams.Clean(line[6..]);
                continue;
            }

            if (current is not null)
            {
                if (line == "}")
                {
                    current = null;
                    continue;
                }

                ParseAttribute(line, current);
                continue;
            }

            if (line.EndsWith('{'))
            {
                string name = line[..^1].Trim();
                if (name.Length > 0)
                {
                    current = result.Entity(name);
                }

                continue;
            }

            int colon = line.IndexOf(':');
            string left = colon >= 0 ? line[..colon].Trim() : line;
            string label = colon >= 0 ? MermaidDiagrams.Clean(line[(colon + 1)..]) : string.Empty;

            int connector = left.IndexOf("--", StringComparison.Ordinal);
            int dotted = left.IndexOf("..", StringComparison.Ordinal);
            if (connector < 0 || (dotted >= 0 && dotted < connector))
            {
                connector = dotted;
            }

            if (connector < 0)
            {
                continue;
            }

            string[] leftParts = left[..connector].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string[] rightParts = left[(connector + 2)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (leftParts.Length == 0 || rightParts.Length == 0)
            {
                continue;
            }

            string from = leftParts[0];
            string fromCard = leftParts.Length > 1 ? Cardinality(leftParts[^1]) : "1";
            string to = rightParts[^1];
            string toCard = rightParts.Length > 1 ? Cardinality(rightParts[0]) : "1";
            result.Entity(from);
            result.Entity(to);
            result.Relations.Add(new ErRelation(from, to, fromCard, toCard, label));
        }

        if (!sawHeader || result.Entities.Count == 0)
        {
            error = sawHeader ? "no entities" : "not an erDiagram";
            return false;
        }

        diagram = result;
        return true;
    }

    private static void ParseAttribute(string line, ErEntity entity)
    {
        string comment = string.Empty;
        int quote = line.IndexOf('"');
        if (quote >= 0)
        {
            int close = line.IndexOf('"', quote + 1);
            comment = close > quote ? line[(quote + 1)..close] : line[(quote + 1)..];
            line = line[..quote].Trim();
        }

        string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            return;
        }

        string type = parts[0];
        string name = parts.Length > 1 ? parts[1] : type;
        string key = string.Empty;
        for (int i = 2; i < parts.Length; i++)
        {
            string token = parts[i].Trim('"').ToUpperInvariant();
            if (token is "PK" or "FK" or "UK" or "PK,FK")
            {
                key = token;
                break;
            }
        }

        entity.Attributes.Add(new ErAttribute(type, name, key, comment.Length > 0 ? comment : null));
    }

    internal static string Cardinality(string token)
    {
        bool many = token.Contains('{') || token.Contains('}');
        bool zero = token.Contains('o');
        if (many)
        {
            return zero ? "0..N" : "1..N";
        }

        return zero ? "0..1" : "1";
    }
}

/// <summary>gitGraph: branches, commits, merges and tags.</summary>
public static class MermaidGitGraph
{
    public static bool TryParse(string source, out GitGraphDiagram? diagram, out string? error)
    {
        diagram = null;
        error = null;
        var result = new GitGraphDiagram();
        bool sawHeader = false;
        string current = "main";
        var lastInLane = new Dictionary<string, int>(StringComparer.Ordinal) { ["main"] = -1 };

        foreach (string raw in source.Replace("\r\n", "\n").Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            if (!sawHeader)
            {
                if (!line.StartsWith("gitGraph", StringComparison.OrdinalIgnoreCase))
                {
                    error = "not a gitGraph";
                    return false;
                }

                sawHeader = true;
                continue;
            }

            if (line.StartsWith("title ", StringComparison.OrdinalIgnoreCase))
            {
                result.Title = MermaidDiagrams.Clean(line[6..]);
                continue;
            }

            if (line.StartsWith("branch ", StringComparison.OrdinalIgnoreCase))
            {
                string branch = LineArgument(line, 7);
                if (branch.Length > 0 && !result.Branches.Contains(branch))
                {
                    result.Branches.Add(branch);
                }

                lastInLane.TryAdd(branch, -1);
                current = branch;
                continue;
            }

            if (line.StartsWith("checkout ", StringComparison.OrdinalIgnoreCase) || line.StartsWith("switch ", StringComparison.OrdinalIgnoreCase))
            {
                string branch = LineArgument(line, line.IndexOf(' ') + 1);
                if (result.Branches.Contains(branch))
                {
                    current = branch;
                }

                continue;
            }

            if (line.StartsWith("merge ", StringComparison.OrdinalIgnoreCase))
            {
                string sourceBranch = LineArgument(line, 6);
                string label = ExtractLabel(line);
                int lane = result.Branches.IndexOf(current);
                int sourceLane = result.Branches.IndexOf(sourceBranch);
                var commit = new GitCommit(Math.Max(0, lane), Math.Max(0, sourceLane), current, label.Length > 0 ? label : "merge " + sourceBranch, isMerge: true, tag: null)
                {
                    Order = result.Commits.Count,
                };
                result.Commits.Add(commit);
                lastInLane[current] = commit.Order;
                continue;
            }

            if (line.StartsWith("commit", StringComparison.OrdinalIgnoreCase))
            {
                string label = ExtractLabel(line);
                string? tag = ExtractValue(line, "tag");
                int lane = Math.Max(0, result.Branches.IndexOf(current));
                string display = label.Length > 0 ? label : ExtractValue(line, "id") ?? string.Empty;
                var commit = new GitCommit(lane, lane, current, display, isMerge: false, tag) { Order = result.Commits.Count };
                result.Commits.Add(commit);
                lastInLane[current] = commit.Order;
                continue;
            }
        }

        if (!sawHeader || result.Commits.Count == 0)
        {
            error = sawHeader ? "no commits" : "not a gitGraph";
            return false;
        }

        diagram = result;
        return true;
    }

    private static string LineArgument(string line, int start)
    {
        return start < line.Length ? line[start..].Trim().Split(' ', 2)[0] : string.Empty;
    }

    private static string ExtractLabel(string line)
    {
        return ExtractValue(line, "id") ?? ExtractValue(line, "msg") ?? ExtractValue(line, "message") ?? string.Empty;
    }

    private static string? ExtractValue(string line, string key)
    {
        int index = line.IndexOf(key + ":", StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            return null;
        }

        string rest = line[(index + key.Length + 1)..].TrimStart();
        if (rest.StartsWith('"'))
        {
            int close = rest.IndexOf('"', 1);
            return close > 0 ? rest[1..close] : rest[1..];
        }

        int space = rest.IndexOf(' ');
        return space < 0 ? rest : rest[..space];
    }
}

/// <summary>mindmap: an indentation-defined tree.</summary>
public static class MermaidMindmap
{
    public static bool TryParse(string source, out MindmapDiagram? diagram, out string? error)
    {
        diagram = null;
        error = null;
        bool sawHeader = false;
        MindNode? root = null;
        var stack = new List<(int Indent, MindNode Node)>();

        foreach (string raw in source.Replace("\r\n", "\n").Split('\n'))
        {
            if (raw.Trim().Length == 0 || raw.Trim().StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            if (!sawHeader)
            {
                if (!raw.Trim().StartsWith("mindmap", StringComparison.OrdinalIgnoreCase))
                {
                    error = "not a mindmap";
                    return false;
                }

                sawHeader = true;
                continue;
            }

            int indent = raw.Length - raw.TrimStart().Length;
            string text = CleanNodeText(raw.Trim());
            if (text.Length == 0)
            {
                continue;
            }

            var node = new MindNode(text);
            if (root is null)
            {
                root = node;
                stack.Add((indent, node));
                continue;
            }

            while (stack.Count > 0 && indent <= stack[^1].Indent)
            {
                stack.RemoveAt(stack.Count - 1);
            }

            MindNode parent = stack.Count > 0 ? stack[^1].Node : root;
            parent.Children.Add(node);
            stack.Add((indent, node));
        }

        if (!sawHeader || root is null)
        {
            error = sawHeader ? "empty mindmap" : "not a mindmap";
            return false;
        }

        diagram = new MindmapDiagram { Root = root };
        return true;
    }

    private static string CleanNodeText(string text)
    {
        // id((label)), id[label], id(label), id{{label}}, id))label((, id)label(
        int open = text.IndexOfAny(['(', '[', '{']);
        if (open >= 0)
        {
            char first = text[open];
            char close = first switch
            {
                '(' => ')',
                '[' => ']',
                _ => '}',
            };

            int start = open;
            while (start < text.Length && text[start] == first)
            {
                start++;
            }

            int end = text.LastIndexOf(close);
            while (end > start && text[end - 1] == close)
            {
                end--;
            }

            if (end > start)
            {
                string inner = text[start..end].Trim();
                if (inner.Length > 0)
                {
                    return inner;
                }
            }
        }

        return MermaidDiagrams.Clean(text);
    }
}

/// <summary>timeline: periods with one or more events each.</summary>
public static class MermaidTimeline
{
    public static bool TryParse(string source, out TimelineDiagram? diagram, out string? error)
    {
        diagram = null;
        error = null;
        var result = new TimelineDiagram();
        bool sawHeader = false;

        foreach (string raw in source.Replace("\r\n", "\n").Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            if (!sawHeader)
            {
                if (!line.StartsWith("timeline", StringComparison.OrdinalIgnoreCase))
                {
                    error = "not a timeline";
                    return false;
                }

                sawHeader = true;
                continue;
            }

            if (line.StartsWith("title ", StringComparison.OrdinalIgnoreCase))
            {
                result.Title = MermaidDiagrams.Clean(line[6..]);
                continue;
            }

            string[] parts = line.Split(':');
            string period = parts[0].Trim();
            if (period.Length > 0)
            {
                var entry = new TimelinePeriod(MermaidDiagrams.Clean(period));
                for (int i = 1; i < parts.Length; i++)
                {
                    string ev = MermaidDiagrams.Clean(parts[i]);
                    if (ev.Length > 0)
                    {
                        entry.Events.Add(ev);
                    }
                }

                result.Periods.Add(entry);
                continue;
            }

            if (result.Periods.Count > 0)
            {
                for (int i = 1; i < parts.Length; i++)
                {
                    string ev = MermaidDiagrams.Clean(parts[i]);
                    if (ev.Length > 0)
                    {
                        result.Periods[^1].Events.Add(ev);
                    }
                }
            }
        }

        if (!sawHeader || result.Periods.Count == 0)
        {
            error = sawHeader ? "no periods" : "not a timeline";
            return false;
        }

        diagram = result;
        return true;
    }
}

/// <summary>quadrantChart: labelled points in a four-quadrant plane.</summary>
public static class MermaidQuadrant
{
    public static bool TryParse(string source, out QuadrantDiagram? diagram, out string? error)
    {
        diagram = null;
        error = null;
        var result = new QuadrantDiagram();
        bool sawHeader = false;

        foreach (string raw in source.Replace("\r\n", "\n").Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            if (!sawHeader)
            {
                if (!line.StartsWith("quadrantChart", StringComparison.OrdinalIgnoreCase))
                {
                    error = "not a quadrantChart";
                    return false;
                }

                sawHeader = true;
                continue;
            }

            if (line.StartsWith("title ", StringComparison.OrdinalIgnoreCase))
            {
                result.Title = MermaidDiagrams.Clean(line[6..]);
                continue;
            }

            if (line.StartsWith("x-axis ", StringComparison.OrdinalIgnoreCase))
            {
                SplitAxis(line[7..], out string low, out string high);
                result.XLow = low;
                result.XHigh = high;
                continue;
            }

            if (line.StartsWith("y-axis ", StringComparison.OrdinalIgnoreCase))
            {
                SplitAxis(line[7..], out string low, out string high);
                result.YLow = low;
                result.YHigh = high;
                continue;
            }

            if (line.StartsWith("quadrant-", StringComparison.OrdinalIgnoreCase))
            {
                int space = line.IndexOf(' ');
                if (space > 9 && int.TryParse(line[9..space], out int q) && q >= 1 && q <= 4)
                {
                    result.Quadrants[q - 1] = MermaidDiagrams.Clean(line[(space + 1)..]);
                }

                continue;
            }

            int colon = line.IndexOf(':');
            int open = line.IndexOf('[');
            int close = line.IndexOf(']');
            if (colon > 0 && open > colon && close > open)
            {
                string label = MermaidDiagrams.Clean(line[..colon]);
                string[] coords = line[(open + 1)..close].Split(',', StringSplitOptions.TrimEntries);
                if (coords.Length >= 2
                    && float.TryParse(coords[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)
                    && float.TryParse(coords[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y))
                {
                    result.Points.Add(new QuadrantPoint(label, x, y));
                }
            }
        }

        if (!sawHeader)
        {
            error = "not a quadrantChart";
            return false;
        }

        diagram = result;
        return true;
    }

    private static void SplitAxis(string text, out string low, out string high)
    {
        int arrow = text.IndexOf("-->", StringComparison.Ordinal);
        if (arrow < 0)
        {
            low = MermaidDiagrams.Clean(text);
            high = string.Empty;
            return;
        }

        low = MermaidDiagrams.Clean(text[..arrow]);
        high = MermaidDiagrams.Clean(text[(arrow + 3)..]);
    }
}

/// <summary>xychart-beta: categories with bar and line series.</summary>
public static class MermaidXyChart
{
    public static bool TryParse(string source, out XyChartDiagram? diagram, out string? error)
    {
        diagram = null;
        error = null;
        var result = new XyChartDiagram();
        bool sawHeader = false;

        foreach (string raw in source.Replace("\r\n", "\n").Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            if (!sawHeader)
            {
                if (!line.StartsWith("xychart", StringComparison.OrdinalIgnoreCase))
                {
                    error = "not an xychart";
                    return false;
                }

                sawHeader = true;
                continue;
            }

            if (line.StartsWith("title ", StringComparison.OrdinalIgnoreCase))
            {
                result.Title = MermaidDiagrams.Clean(line[6..]);
                continue;
            }

            if (line.StartsWith("x-axis", StringComparison.OrdinalIgnoreCase))
            {
                string rest = line[6..].Trim();
                int bracket = rest.IndexOf('[');
                if (bracket > 0)
                {
                    result.XLabel = MermaidDiagrams.Clean(rest[..bracket]);
                }

                if (bracket >= 0 && rest.IndexOf(']') is int close && close > bracket)
                {
                    foreach (string item in rest[(bracket + 1)..close].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                    {
                        result.Categories.Add(MermaidDiagrams.Clean(item));
                    }
                }

                continue;
            }

            if (line.StartsWith("y-axis", StringComparison.OrdinalIgnoreCase))
            {
                string rest = line[6..].Trim();
                int arrow = rest.IndexOf("-->", StringComparison.Ordinal);
                if (arrow >= 0)
                {
                    string before = rest[..arrow].Trim();
                    int lastSpace = before.LastIndexOf(' ');
                    string label = lastSpace > 0 ? before[..lastSpace].Trim() : string.Empty;
                    string minText = lastSpace > 0 ? before[(lastSpace + 1)..] : before;
                    string maxText = rest[(arrow + 3)..].Trim();
                    result.YLabel = label.Length > 0 ? MermaidDiagrams.Clean(label) : null;
                    if (float.TryParse(minText, NumberStyles.Float, CultureInfo.InvariantCulture, out float min)
                        && float.TryParse(maxText, NumberStyles.Float, CultureInfo.InvariantCulture, out float max)
                        && max > min)
                    {
                        result.Min = min;
                        result.Max = max;
                        result.HasRange = true;
                    }
                }
                else
                {
                    result.YLabel = MermaidDiagrams.Clean(rest);
                }

                continue;
            }

            if (line.StartsWith("bar", StringComparison.OrdinalIgnoreCase))
            {
                ParseSeries(line[3..], result.Bars);
                continue;
            }

            if (line.StartsWith("line", StringComparison.OrdinalIgnoreCase))
            {
                ParseSeries(line[4..], result.Lines);
            }
        }

        if (!sawHeader || (result.Bars.Count == 0 && result.Lines.Count == 0))
        {
            error = sawHeader ? "no series" : "not an xychart";
            return false;
        }

        if (!result.HasRange)
        {
            float max = result.Bars.Concat(result.Lines).DefaultIfEmpty(1f).Max();
            float min = MathF.Min(0f, result.Bars.Concat(result.Lines).DefaultIfEmpty(0f).Min());
            result.Min = min;
            result.Max = max > min ? max : min + 1f;
        }

        if (result.Categories.Count == 0)
        {
            int count = Math.Max(result.Bars.Count, result.Lines.Count);
            for (int i = 0; i < count; i++)
            {
                result.Categories.Add((i + 1).ToString(CultureInfo.InvariantCulture));
            }
        }

        diagram = result;
        return true;
    }

    private static void ParseSeries(string text, List<float> target)
    {
        int open = text.IndexOf('[');
        int close = text.IndexOf(']');
        if (open < 0 || close <= open)
        {
            return;
        }

        foreach (string item in text[(open + 1)..close].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (float.TryParse(item, NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
            {
                target.Add(value);
            }
        }
    }
}

/// <summary>block-beta: a simple grid of labelled blocks.</summary>
public static class MermaidBlockBeta
{
    public static bool TryParse(string source, out BlockDiagram? diagram, out string? error)
    {
        diagram = null;
        error = null;
        var result = new BlockDiagram();
        bool sawHeader = false;

        foreach (string raw in source.Replace("\r\n", "\n").Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            if (!sawHeader)
            {
                if (!line.StartsWith("block", StringComparison.OrdinalIgnoreCase))
                {
                    error = "not a block diagram";
                    return false;
                }

                sawHeader = true;
                continue;
            }

            if (line.StartsWith("columns", StringComparison.OrdinalIgnoreCase))
            {
                if (int.TryParse(line[7..].Trim(), out int columns) && columns is > 0 and <= 12)
                {
                    result.Columns = Math.Clamp(columns, 1, 12);
                }

                continue;
            }

            if (line.StartsWith("style", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("classDef", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("class ", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("end", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            ParseRow(line, result);
        }

        if (!sawHeader || result.Blocks.Count == 0)
        {
            error = sawHeader ? "no blocks" : "not a block diagram";
            return false;
        }

        diagram = result;
        return true;
    }

    private static void ParseRow(string line, BlockDiagram result)
    {
        int i = 0;
        while (i < line.Length)
        {
            while (i < line.Length && char.IsWhiteSpace(line[i]))
            {
                i++;
            }

            if (i >= line.Length)
            {
                break;
            }

            int start = i;
            while (i < line.Length && (char.IsLetterOrDigit(line[i]) || line[i] is '_' or '-'))
            {
                i++;
            }

            string id = line[start..i];
            if (id.Length == 0)
            {
                i++;
                continue;
            }

            string label = id;
            if (i < line.Length && line[i] is '[' or '(' or '{')
            {
                char open = line[i];
                char close = open switch { '[' => ']', '(' => ')', _ => '}' };
                int end = line.IndexOf(close, i + 1);
                if (end > i)
                {
                    label = MermaidDiagrams.Clean(line[(i + 1)..end]);
                    i = end + 1;
                }
            }

            int span = 1;
            if (i < line.Length && line[i] == ':')
            {
                int spanStart = i + 1;
                int spanEnd = spanStart;
                while (spanEnd < line.Length && char.IsAsciiDigit(line[spanEnd]))
                {
                    spanEnd++;
                }

                if (spanEnd > spanStart && int.TryParse(line[spanStart..spanEnd], out int parsed))
                {
                    span = parsed;
                }

                i = spanEnd;
            }

            result.Blocks.Add(new BlockItem(id, label, span));
            _ = new StringBuilder();
        }
    }
}
