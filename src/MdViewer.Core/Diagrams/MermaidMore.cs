using System.Globalization;
using System.Text.RegularExpressions;

namespace MdViewer.Core.Diagrams;

// W01: native models for the Mermaid diagram families that used to be rejected as
// "not supported yet". Every parser is tolerant: an odd line is skipped, never thrown.

public sealed class SankeyDiagram : MermaidDiagram
{
    public List<string> Nodes { get; } = [];

    public List<SankeyLink> Links { get; } = [];
}

public sealed record SankeyLink(string From, string To, double Value);

public sealed class RadarDiagram : MermaidDiagram
{
    public string? Title { get; set; }

    public List<string> Axes { get; } = [];

    public List<RadarSeries> Series { get; } = [];
}

public sealed record RadarSeries(string Name, List<double> Values);

public sealed class TreemapDiagram : MermaidDiagram
{
    public List<TreemapItem> Items { get; } = [];
}

public sealed record TreemapItem(string Label, double Value);

public sealed class KanbanDiagram : MermaidDiagram
{
    public List<KanbanColumn> Columns { get; } = [];
}

public sealed class KanbanColumn(string title)
{
    public string Title { get; } = title;

    public List<string> Cards { get; } = [];
}

public sealed class PacketDiagram : MermaidDiagram
{
    public string? Title { get; set; }

    public List<PacketField> Fields { get; } = [];
}

public sealed record PacketField(int Start, int End, string Label)
{
    public int Bits => End - Start + 1;
}

public sealed class RequirementDiagram : MermaidDiagram
{
    public List<RequirementItem> Items { get; } = [];
}

public sealed class RequirementItem(string name)
{
    public string Name { get; } = name;

    public string Kind { get; set; } = "requirement";

    public string Id { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    public string Risk { get; set; } = string.Empty;

    public string VerifyMethod { get; set; } = string.Empty;
}

public sealed class ArchitectureDiagram : MermaidDiagram
{
    public List<ArchService> Services { get; } = [];

    public List<ArchEdge> Edges { get; } = [];
}

public sealed record ArchService(string Id, string Label);

public sealed record ArchEdge(string From, string To, string Label);

public sealed class C4Diagram : MermaidDiagram
{
    public string? Title { get; set; }

    public List<C4Node> Nodes { get; } = [];

    public List<C4Edge> Edges { get; } = [];
}

public sealed record C4Node(string Kind, string Alias, string Label, string Description);

public sealed record C4Edge(string From, string To, string Label);

public sealed class ZenUmlDiagram : MermaidDiagram
{
    public string? Title { get; set; }

    public List<string> Participants { get; } = [];

    public List<ZenUmlStep> Steps { get; } = [];
}

public sealed record ZenUmlStep(string From, string To, string Text);

public static class MermaidMore
{
    private static readonly Regex PacketRange = new(@"^\s*(\d+)\s*(?:-\s*(\d+))?\s*:\s*(.+)$", RegexOptions.Compiled);
    private static readonly Regex ArrowCall = new(@"^\s*(\w+)\s*\(([^)]*)\)\s*$", RegexOptions.Compiled);

    public static bool TryParse(string keyword, string source, out MermaidDiagram? diagram, out string? error)
    {
        diagram = null;
        error = null;
        string[] lines = source.Replace("\r\n", "\n").Split('\n');

        switch (keyword)
        {
            case "sankey-beta" or "sankey":
                diagram = ParseSankey(lines);
                return true;
            case "radar-beta" or "radar":
                diagram = ParseRadar(lines);
                return true;
            case "treemap-beta" or "treemap":
                diagram = ParseTreemap(lines);
                return true;
            case "kanban":
                diagram = ParseKanban(lines);
                return true;
            case "packet-beta" or "packet":
                diagram = ParsePacket(lines);
                return true;
            case "requirementdiagram" or "requirement":
                diagram = ParseRequirement(lines);
                return true;
            case "architecture-beta" or "architecture":
                diagram = ParseArchitecture(lines);
                return true;
            case "c4context" or "c4container" or "c4component" or "c4dynamic" or "c4deployment" or "c4":
                diagram = ParseC4(lines);
                return true;
            case "zenuml":
                diagram = ParseZenUml(lines);
                return true;
        }

        error = $"unknown diagram type: {keyword}";
        return false;
    }

    private static IEnumerable<string> Body(string[] lines)
    {
        bool first = true;
        foreach (string raw in lines)
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            if (first)
            {
                first = false;
                continue;
            }

            yield return raw;
        }
    }

    private static string Unquote(string value)
    {
        string text = value.Trim();
        if (text.Length >= 2 && (text[0] == '"' && text[^1] == '"' || text[0] == '\'' && text[^1] == '\''))
        {
            text = text[1..^1];
        }

        return MermaidDiagrams.Clean(text);
    }

    // ------------------------------------------------------------------ sankey

    private static SankeyDiagram ParseSankey(string[] lines)
    {
        var diagram = new SankeyDiagram();
        foreach (string raw in Body(lines))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            string[] parts = line.Split(',');
            if (parts.Length < 3)
            {
                continue;
            }

            string from = Unquote(parts[0]);
            string to = Unquote(parts[1]);
            if (from.Length == 0 || to.Length == 0)
            {
                continue;
            }

            if (!double.TryParse(parts[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double value) || value < 0)
            {
                value = 0;
            }

            if (!diagram.Nodes.Contains(from)) diagram.Nodes.Add(from);
            if (!diagram.Nodes.Contains(to)) diagram.Nodes.Add(to);
            diagram.Links.Add(new SankeyLink(from, to, value));
        }

        return diagram;
    }

    // ------------------------------------------------------------------- radar

    private static RadarDiagram ParseRadar(string[] lines)
    {
        var diagram = new RadarDiagram();
        foreach (string raw in Body(lines))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.StartsWith("title", StringComparison.OrdinalIgnoreCase))
            {
                diagram.Title = Unquote(line[5..]);
                continue;
            }

            if (line.StartsWith("axis", StringComparison.OrdinalIgnoreCase))
            {
                string rest = line[4..].Trim();
                int bracket = rest.IndexOf('[');
                if (bracket >= 0 && rest.EndsWith(']'))
                {
                    diagram.Axes.Add(Unquote(rest[(bracket + 1)..^1]));
                }
                else
                {
                    string label = Unquote(rest);
                    if (label.Length > 0) diagram.Axes.Add(label);
                }

                continue;
            }

            if (line.StartsWith("curve", StringComparison.OrdinalIgnoreCase))
            {
                string rest = line[5..].Trim();
                int open = rest.LastIndexOf('{');
                int close = rest.LastIndexOf('}');
                if (open >= 0 && close > open)
                {
                    string prefix = rest[..open].Trim();
                    int bracket = prefix.IndexOf('[');
                    string name = bracket >= 0 && prefix.EndsWith(']')
                        ? Unquote(prefix[(bracket + 1)..^1])
                        : Unquote(prefix.TrimEnd(']').Split('[')[0]);
                    var values = new List<double>();
                    foreach (string part in rest[(open + 1)..close].Split([',', ' '], StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out double v))
                        {
                            values.Add(v);
                        }
                    }

                    diagram.Series.Add(new RadarSeries(name.Length > 0 ? name : $"series-{diagram.Series.Count + 1}", values));
                }

                continue;
            }

            int colon = line.IndexOf(':');
            if (colon > 0 && !line.StartsWith("show", StringComparison.OrdinalIgnoreCase))
            {
                string rest = line[(colon + 1)..].Trim();
                var values = new List<double>();
                foreach (string part in rest.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries))
                {
                    if (double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out double v))
                    {
                        values.Add(v);
                    }
                }

                if (values.Count > 0)
                {
                    diagram.Series.Add(new RadarSeries(Unquote(line[..colon]), values));
                }
            }
        }

        return diagram;
    }

    // ----------------------------------------------------------------- treemap

    private static TreemapDiagram ParseTreemap(string[] lines)
    {
        var diagram = new TreemapDiagram();
        foreach (string raw in Body(lines))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            int colon = line.LastIndexOf(':');
            if (colon <= 0)
            {
                continue;
            }

            string label = Unquote(line[..colon]);
            if (label.Length == 0)
            {
                continue;
            }

            if (!double.TryParse(line[(colon + 1)..].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double value) || value <= 0)
            {
                value = 1;
            }

            diagram.Items.Add(new TreemapItem(label, value));
        }

        return diagram;
    }

    // ------------------------------------------------------------------ kanban

    private static KanbanDiagram ParseKanban(string[] lines)
    {
        var diagram = new KanbanDiagram();
        KanbanColumn? current = null;
        foreach (string raw in Body(lines))
        {
            if (raw.Trim().Length == 0 || raw.Trim().StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            bool indented = raw.Length > 0 && (raw[0] == ' ' || raw[0] == '\t');
            string line = raw.Trim();

            if (!indented)
            {
                string title = line;
                int bracket = line.IndexOf('[');
                if (bracket >= 0 && line.EndsWith(']'))
                {
                    title = line[(bracket + 1)..^1];
                }

                current = new KanbanColumn(Unquote(title));
                diagram.Columns.Add(current);
                continue;
            }

            if (current is null)
            {
                current = new KanbanColumn("Todo");
                diagram.Columns.Add(current);
            }

            string card = line;
            int open = line.IndexOf('[');
            if (open >= 0 && line.EndsWith(']'))
            {
                card = line[(open + 1)..^1];
            }

            card = Unquote(card);
            if (card.Length > 0)
            {
                current.Cards.Add(card);
            }
        }

        return diagram;
    }

    // ------------------------------------------------------------------ packet

    private static PacketDiagram ParsePacket(string[] lines)
    {
        var diagram = new PacketDiagram();
        foreach (string raw in Body(lines))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.StartsWith("title", StringComparison.OrdinalIgnoreCase))
            {
                diagram.Title = Unquote(line[5..]);
                continue;
            }

            Match match = PacketRange.Match(line);
            if (!match.Success)
            {
                continue;
            }

            int start = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            int end = match.Groups[2].Success
                ? int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture)
                : start;
            if (end < start)
            {
                (start, end) = (end, start);
            }

            diagram.Fields.Add(new PacketField(start, end, Unquote(match.Groups[3].Value)));
        }

        return diagram;
    }

    // ------------------------------------------------------------- requirement

    private static RequirementDiagram ParseRequirement(string[] lines)
    {
        var diagram = new RequirementDiagram();
        RequirementItem? current = null;
        string pendingKind = "requirement";
        foreach (string raw in Body(lines))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.EndsWith('{'))
            {
                string head = line[..^1].Trim();
                int space = head.IndexOf(' ');
                if (space > 0)
                {
                    pendingKind = head[..space].ToLowerInvariant();
                    current = new RequirementItem(Unquote(head[(space + 1)..])) { Kind = pendingKind };
                    diagram.Items.Add(current);
                }

                continue;
            }

            if (line == "}")
            {
                current = null;
                continue;
            }

            if (current is null)
            {
                continue;
            }

            int colon = line.IndexOf(':');
            if (colon <= 0)
            {
                continue;
            }

            string key = line[..colon].Trim().ToLowerInvariant();
            string value = Unquote(line[(colon + 1)..]);
            switch (key)
            {
                case "id":
                    current.Id = value;
                    break;
                case "text":
                    current.Text = value;
                    break;
                case "risk":
                    current.Risk = value;
                    break;
                case "verifymethod":
                case "verify":
                    current.VerifyMethod = value;
                    break;
            }
        }

        return diagram;
    }

    // ------------------------------------------------------------ architecture

    private static ArchitectureDiagram ParseArchitecture(string[] lines)
    {
        var diagram = new ArchitectureDiagram();
        foreach (string raw in Body(lines))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.Contains("-->", StringComparison.Ordinal))
            {
                string[] ends = line.Split("-->", 2, StringSplitOptions.TrimEntries);
                string from = CleanEdgeEndpoint(ends[0]);
                string to = CleanEdgeEndpoint(ends[1]);
                if (from.Length > 0 && to.Length > 0)
                {
                    diagram.Edges.Add(new ArchEdge(from, to, string.Empty));
                }

                continue;
            }

            if (line.StartsWith("service", StringComparison.OrdinalIgnoreCase) || line.StartsWith("group", StringComparison.OrdinalIgnoreCase))
            {
                int bracket = line.IndexOf('[');
                if (bracket < 0 || !line.EndsWith(']'))
                {
                    continue;
                }

                string head = line[..bracket].Trim();
                string[] tokens = head.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
                string id = tokens.Length > 1 ? tokens[1] : $"node{diagram.Services.Count + 1}";
                int paren = id.IndexOf('(');
                if (paren > 0) id = id[..paren];
                diagram.Services.Add(new ArchService(id, Unquote(line[(bracket + 1)..^1])));
            }
        }

        return diagram;
    }

    private static string CleanEdgeEndpoint(string value)
    {
        string text = value.Trim();
        if (text.StartsWith("--", StringComparison.Ordinal)) text = text[2..];
        int end = text.IndexOf("--", StringComparison.Ordinal);
        if (end >= 0) text = text[..end];
        return text.Trim();
    }

    // --------------------------------------------------------------------- C4

    private static C4Diagram ParseC4(string[] lines)
    {
        var diagram = new C4Diagram();
        foreach (string raw in Body(lines))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.StartsWith("title", StringComparison.OrdinalIgnoreCase))
            {
                diagram.Title = Unquote(line[5..]);
                continue;
            }

            int paren = line.IndexOf('(');
            if (paren > 0 && line.EndsWith(')'))
            {
                string kind = line[..paren].Trim();
                string[] args = SplitArguments(line[(paren + 1)..^1]);
                bool relation = kind.StartsWith("Rel", StringComparison.OrdinalIgnoreCase) || kind.StartsWith("BiRel", StringComparison.OrdinalIgnoreCase);
                if (relation && args.Length >= 2)
                {
                    diagram.Edges.Add(new C4Edge(args[0], args[1], args.Length >= 3 ? Unquote(args[2]) : string.Empty));
                    continue;
                }

                if (kind.StartsWith("Person", StringComparison.OrdinalIgnoreCase)
                    || kind.StartsWith("System", StringComparison.OrdinalIgnoreCase)
                    || kind.StartsWith("Container", StringComparison.OrdinalIgnoreCase)
                    || kind.StartsWith("Component", StringComparison.OrdinalIgnoreCase)
                    || kind.StartsWith("Node", StringComparison.OrdinalIgnoreCase))
                {
                    string alias = args.Length > 0 ? Unquote(args[0]) : $"n{diagram.Nodes.Count + 1}";
                    string label = args.Length > 1 ? Unquote(args[1]) : alias;
                    string description = args.Length > 2 ? Unquote(args[2]) : string.Empty;
                    diagram.Nodes.Add(new C4Node(kind, alias, label, description));
                }
            }
        }

        return diagram;
    }

    private static string[] SplitArguments(string text)
    {
        var parts = new List<string>();
        var current = new System.Text.StringBuilder();
        bool quoted = false;
        char quote = '\0';
        foreach (char c in text)
        {
            if (quoted)
            {
                current.Append(c);
                if (c == quote) quoted = false;
                continue;
            }

            if (c == '"' || c == '\'')
            {
                quoted = true;
                quote = c;
                current.Append(c);
                continue;
            }

            if (c == ',')
            {
                parts.Add(current.ToString().Trim());
                current.Clear();
                continue;
            }

            current.Append(c);
        }

        if (current.Length > 0) parts.Add(current.ToString().Trim());
        return [.. parts];
    }

    // ----------------------------------------------------------------- zenuml

    private static ZenUmlDiagram ParseZenUml(string[] lines)
    {
        var diagram = new ZenUmlDiagram();
        foreach (string raw in Body(lines))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal) || line == "}" || line.StartsWith("if", StringComparison.Ordinal) || line.StartsWith("while", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.StartsWith("title", StringComparison.OrdinalIgnoreCase))
            {
                diagram.Title = Unquote(line[5..]);
                continue;
            }

            if (line.StartsWith('@'))
            {
                AddParticipant(diagram, Unquote(line[1..]));
                continue;
            }

            if (line.StartsWith("participant", StringComparison.OrdinalIgnoreCase))
            {
                AddParticipant(diagram, Unquote(line[11..]));
                continue;
            }

            int arrow = line.IndexOf("->", StringComparison.Ordinal);
            if (arrow > 0)
            {
                string from = Unquote(line[..arrow]);
                string rest = line[(arrow + 2)..];
                int colon = rest.IndexOf(':');
                string to = colon >= 0 ? rest[..colon].Trim() : rest.Trim();
                string text = colon >= 0 ? Unquote(rest[(colon + 1)..]) : string.Empty;
                if (from.Length > 0 && to.Length > 0)
                {
                    AddParticipant(diagram, from);
                    AddParticipant(diagram, to);
                    diagram.Steps.Add(new ZenUmlStep(from, to, text));
                }

                continue;
            }

            Match call = ArrowCall.Match(line);
            if (call.Success)
            {
                diagram.Steps.Add(new ZenUmlStep(diagram.Participants.Count > 0 ? diagram.Participants[0] : "Client", call.Groups[1].Value, Unquote(call.Groups[2].Value)));
            }
        }

        return diagram;
    }

    private static void AddParticipant(ZenUmlDiagram diagram, string name)
    {
        if (name.Length > 0 && !diagram.Participants.Contains(name))
        {
            diagram.Participants.Add(name);
        }
    }
}
