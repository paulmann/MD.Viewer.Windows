using System.Globalization;
using System.Text.RegularExpressions;

namespace MdViewer.Core.Diagrams;

// W01: native models for the Mermaid diagram families that used to be rejected as
// "not supported yet". Every parser is tolerant: an odd line is skipped, never thrown.
public sealed class SankeyDiagram : MermaidDiagram
{
    public string? Title { get; set; }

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
    public const int MaxBits = 4096;

    public string? Title { get; set; }

    public List<PacketField> Fields { get; } = [];

    public int Bits => Fields.Count == 0 ? 0 : Fields.Max(f => f.End) + 1;
}

public sealed record PacketField(int Start, int End, string Label)
{
    public int Bits => End - Start + 1;
}

public sealed class RequirementDiagram : MermaidDiagram
{
    public List<RequirementItem> Items { get; } = [];

    public List<RequirementEdge> Edges { get; } = [];
}

public sealed record RequirementEdge(string From, string To, string Label);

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

    public List<ArchGroup> Groups { get; } = [];

    public List<ArchEdge> Edges { get; } = [];
}

public sealed record ArchGroup(string Id, string Title);

public sealed record ArchService(string Id, string Label, string? Group = null);

public sealed record ArchEdge(string From, string To, string Label);

public sealed class C4Diagram : MermaidDiagram
{
    public string? Title { get; set; }

    public List<C4Node> Nodes { get; } = [];

    public List<C4Edge> Edges { get; } = [];
}

public sealed record C4Node(string Kind, string Alias, string Label, string Description);

public sealed record C4Edge(string From, string To, string Label, bool Dashed = false);

public sealed class ZenUmlDiagram : MermaidDiagram
{
    public string? Title { get; set; }

    public List<string> Participants { get; } = [];

    public List<ZenUmlStep> Steps { get; } = [];
}

public sealed record ZenUmlStep(string From, string To, string Text, bool Reply = false);

public static class MermaidMore
{
    private static readonly Regex PacketRange = new(@"^\s*(\d+)\s*(?:-\s*(\d+))?\s*:\s*(.+)$", RegexOptions.Compiled, TimeSpan.FromSeconds(1));
    private static readonly Regex ArrowCall = new(@"^\s*(\w+)\s*\(([^)]*)\)\s*$", RegexOptions.Compiled, TimeSpan.FromSeconds(1));
    private static readonly Regex RequirementRelation = new(@"^\s*(\S+)\s*-\s*([\w ]+?)\s*->\s*(\S+)\s*$", RegexOptions.Compiled, TimeSpan.FromSeconds(1));

    public static bool TryParse(string keyword, string source, out MermaidDiagram? diagram, out string? error)
    {
        diagram = null;
        error = null;
        if (!HeaderMatches(keyword, source))
        {
            error = $"foreign diagram header for '{keyword}'";
            return false;
        }

        string[] lines = source.Replace("\r\n", "\n").Split('\n');
        MermaidDiagram? parsed;
        bool ok;
        switch (keyword)
        {
            case "sankey-beta" or "sankey":
                ok = ParseSankey(lines, out SankeyDiagram? sankey, out error);
                parsed = sankey;
                break;
            case "radar-beta" or "radar":
                ok = ParseRadar(lines, out RadarDiagram? radar, out error);
                parsed = radar;
                break;
            case "treemap-beta" or "treemap":
                ok = ParseTreemap(lines, out TreemapDiagram? treemap, out error);
                parsed = treemap;
                break;
            case "kanban":
                ok = ParseKanban(lines, out KanbanDiagram? kanban, out error);
                parsed = kanban;
                break;
            case "packet-beta" or "packet":
                ok = ParsePacket(lines, out PacketDiagram? packet, out error);
                parsed = packet;
                break;
            case "requirementdiagram" or "requirement":
                ok = ParseRequirement(lines, out RequirementDiagram? requirement, out error);
                parsed = requirement;
                break;
            case "architecture-beta" or "architecture":
                ok = ParseArchitecture(lines, out ArchitectureDiagram? architecture, out error);
                parsed = architecture;
                break;
            case "c4context" or "c4container" or "c4component" or "c4dynamic" or "c4deployment" or "c4":
                ok = ParseC4(lines, out C4Diagram? c4, out error);
                parsed = c4;
                break;
            case "zenuml":
                ok = ParseZenUml(lines, out ZenUmlDiagram? zen, out error);
                parsed = zen;
                break;
            default:
                error = $"unknown diagram type: {keyword}";
                return false;
        }

        if (ok)
        {
            diagram = parsed;
        }

        return ok;
    }

    private static bool HeaderMatches(string keyword, string source)
    {
        foreach (string raw in source.Replace("\r\n", "\n").Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            string header = line.Split([' ', '\t'], 2, StringSplitOptions.RemoveEmptyEntries)[0].ToLowerInvariant();
            return keyword switch
            {
                "sankey-beta" or "sankey" => header is "sankey-beta" or "sankey",
                "radar-beta" or "radar" => header is "radar-beta" or "radar",
                "treemap-beta" or "treemap" => header is "treemap-beta" or "treemap",
                "kanban" => header == "kanban",
                "packet-beta" or "packet" => header is "packet-beta" or "packet",
                "requirementdiagram" or "requirement" => header is "requirementdiagram" or "requirement",
                "architecture-beta" or "architecture" => header is "architecture-beta" or "architecture",
                "c4context" or "c4container" or "c4component" or "c4dynamic" or "c4deployment" or "c4"
                    => header is "c4context" or "c4container" or "c4component" or "c4dynamic" or "c4deployment" or "c4",
                "zenuml" => header == "zenuml",
                _ => false,
            };
        }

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
        if (text.Length >= 2 && ((text[0] == '"' && text[^1] == '"') || (text[0] == '\'' && text[^1] == '\'')))
        {
            text = text[1..^1];
        }

        return MermaidDiagrams.Clean(text);
    }

    // ------------------------------------------------------------------ sankey
    private static bool ParseSankey(string[] lines, out SankeyDiagram? diagram, out string? error)
    {
        var result = new SankeyDiagram();
        diagram = null;
        error = null;
        foreach (string raw in Body(lines))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.StartsWith("title", StringComparison.OrdinalIgnoreCase))
            {
                result.Title = Unquote(line[5..]);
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

            if (!double.TryParse(parts[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
                || !double.IsFinite(value)
                || value < 0)
            {
                error = $"bad value for '{from}' -> '{to}': {parts[2].Trim()}";
                return false;
            }

            if (!result.Nodes.Contains(from))
            {
                result.Nodes.Add(from);
            }

            if (!result.Nodes.Contains(to))
            {
                result.Nodes.Add(to);
            }

            result.Links.Add(new SankeyLink(from, to, value));
        }

        if (result.Links.Count == 0)
        {
            error = "no links";
            return false;
        }

        diagram = result;
        return true;
    }

    // ------------------------------------------------------------------- radar
    private static bool ParseRadar(string[] lines, out RadarDiagram? diagram, out string? error)
    {
        var result = new RadarDiagram();
        diagram = null;
        error = null;
        foreach (string raw in Body(lines))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.StartsWith("title", StringComparison.OrdinalIgnoreCase))
            {
                result.Title = Unquote(line[5..]);
                continue;
            }

            if (line.StartsWith("axis", StringComparison.OrdinalIgnoreCase))
            {
                string rest = line[4..].Trim();
                foreach (string part in rest.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    int bracket = part.IndexOf('[');
                    string label = bracket >= 0 && part.EndsWith(']')
                        ? Unquote(part[(bracket + 1)..^1])
                        : Unquote(part);
                    if (label.Length > 0)
                    {
                        result.Axes.Add(label);
                    }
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

                    result.Series.Add(new RadarSeries(name.Length > 0 ? name : $"series-{result.Series.Count + 1}", values));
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
                    result.Series.Add(new RadarSeries(Unquote(line[..colon]), values));
                }
            }
        }

        if (result.Axes.Count < 3)
        {
            error = $"radar needs at least 3 axes (found {result.Axes.Count})";
            return false;
        }

        diagram = result;
        return true;
    }

    // ----------------------------------------------------------------- treemap
    private static bool ParseTreemap(string[] lines, out TreemapDiagram? diagram, out string? error)
    {
        var result = new TreemapDiagram();
        diagram = null;
        error = null;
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

            if (!double.TryParse(line[(colon + 1)..].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
                || !double.IsFinite(value)
                || value <= 0)
            {
                continue;
            }

            result.Items.Add(new TreemapItem(label, value));
        }

        diagram = result;
        return true;
    }

    // ------------------------------------------------------------------ kanban
    private static bool ParseKanban(string[] lines, out KanbanDiagram? diagram, out string? error)
    {
        var result = new KanbanDiagram();
        diagram = null;
        error = null;
        int columnIndent = -1;
        KanbanColumn? current = null;
        foreach (string raw in Body(lines))
        {
            string trimmed = raw.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            int indent = 0;
            while (indent < raw.Length && (raw[indent] == ' ' || raw[indent] == '\t'))
            {
                indent++;
            }

            if (columnIndent < 0)
            {
                columnIndent = indent;
            }

            if (indent <= columnIndent)
            {
                columnIndent = Math.Min(columnIndent, indent);
                string title = trimmed;
                int bracket = trimmed.IndexOf('[');
                if (bracket >= 0 && trimmed.EndsWith(']'))
                {
                    title = trimmed[(bracket + 1)..^1];
                }

                current = new KanbanColumn(Unquote(title));
                result.Columns.Add(current);
                continue;
            }

            if (current is null)
            {
                current = new KanbanColumn("Todo");
                result.Columns.Add(current);
            }

            string card = trimmed;
            int open = trimmed.IndexOf('[');
            if (open >= 0 && trimmed.EndsWith(']'))
            {
                card = trimmed[(open + 1)..^1];
            }

            card = Unquote(card);
            if (card.Length > 0)
            {
                current.Cards.Add(card);
            }
        }

        diagram = result;
        return true;
    }

    // ------------------------------------------------------------------ packet
    private static bool ParsePacket(string[] lines, out PacketDiagram? diagram, out string? error)
    {
        var result = new PacketDiagram();
        diagram = null;
        error = null;
        foreach (string raw in Body(lines))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.StartsWith("title", StringComparison.OrdinalIgnoreCase))
            {
                result.Title = Unquote(line[5..]);
                continue;
            }

            Match match = PacketRange.Match(line);
            if (!match.Success)
            {
                continue;
            }

            if (!int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int start))
            {
                continue;
            }

            int end = start;
            if (match.Groups[2].Success
                && !int.TryParse(match.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out end))
            {
                continue;
            }

            if (start < 0 || end < start || end >= PacketDiagram.MaxBits)
            {
                continue;
            }

            result.Fields.Add(new PacketField(start, end, Unquote(match.Groups[3].Value)));
        }

        diagram = result;
        return true;
    }

    // ------------------------------------------------------------- requirement
    private static bool ParseRequirement(string[] lines, out RequirementDiagram? diagram, out string? error)
    {
        var result = new RequirementDiagram();
        diagram = null;
        error = null;
        RequirementItem? current = null;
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
                    string kind = head[..space].ToLowerInvariant();
                    current = new RequirementItem(Unquote(head[(space + 1)..])) { Kind = kind };
                    result.Items.Add(current);
                }

                continue;
            }

            if (line == "}")
            {
                current = null;
                continue;
            }

            Match relation = RequirementRelation.Match(line);
            if (relation.Success)
            {
                result.Edges.Add(new RequirementEdge(
                    relation.Groups[1].Value,
                    relation.Groups[3].Value,
                    relation.Groups[2].Value));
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

        diagram = result;
        return true;
    }

    // ------------------------------------------------------------ architecture
    private static bool ParseArchitecture(string[] lines, out ArchitectureDiagram? diagram, out string? error)
    {
        var result = new ArchitectureDiagram();
        diagram = null;
        error = null;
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
                    result.Edges.Add(new ArchEdge(from, to, string.Empty));
                }

                continue;
            }

            bool isGroup = line.StartsWith("group", StringComparison.OrdinalIgnoreCase);
            bool isService = line.StartsWith("service", StringComparison.OrdinalIgnoreCase);
            if (!isGroup && !isService)
            {
                continue;
            }

            int bracket = line.IndexOf('[');
            int close = bracket >= 0 ? line.IndexOf(']', bracket) : -1;
            if (bracket < 0 || close < 0)
            {
                continue;
            }

            string label = Unquote(line[(bracket + 1)..close]);
            string tail = line[(close + 1)..].Trim();
            string? group = null;
            if (tail.StartsWith("in ", StringComparison.OrdinalIgnoreCase))
            {
                group = tail[3..].Trim();
            }

            string head = line[..bracket].Trim();
            string[] tokens = head.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            string id = tokens.Length > 1 ? tokens[1] : $"node{result.Services.Count + 1}";
            int paren = id.IndexOf('(');
            if (paren > 0)
            {
                id = id[..paren];
            }

            if (isGroup)
            {
                result.Groups.Add(new ArchGroup(id, label));
            }
            else
            {
                result.Services.Add(new ArchService(id, label, group));
            }
        }

        diagram = result;
        return true;
    }

    private static string CleanEdgeEndpoint(string value)
    {
        string text = value.Trim();
        if (text.StartsWith("--", StringComparison.Ordinal))
        {
            text = text[2..];
        }

        int end = text.IndexOf("--", StringComparison.Ordinal);
        if (end >= 0)
        {
            text = text[..end];
        }

        text = text.Trim();
        int colon = text.IndexOf(':');
        if (colon > 0)
        {
            string left = text[..colon];
            string right = text[(colon + 1)..];
            if (right.Length is > 0 and <= 2 && right.All(char.IsLetter))
            {
                text = left;
            }
            else if (left.Length is > 0 and <= 2 && left.All(char.IsLetter))
            {
                text = right;
            }
        }

        return text.Trim();
    }

    // --------------------------------------------------------------------- C4
    private static bool ParseC4(string[] lines, out C4Diagram? diagram, out string? error)
    {
        var result = new C4Diagram();
        diagram = null;
        error = null;
        foreach (string raw in Body(lines))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.StartsWith("title", StringComparison.OrdinalIgnoreCase))
            {
                result.Title = Unquote(line[5..]);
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
                    bool dashed = kind.Contains("_D", StringComparison.OrdinalIgnoreCase);
                    result.Edges.Add(new C4Edge(args[0], args[1], args.Length >= 3 ? Unquote(args[2]) : string.Empty, dashed));
                    continue;
                }

                if (kind.StartsWith("Person", StringComparison.OrdinalIgnoreCase)
                    || kind.StartsWith("System", StringComparison.OrdinalIgnoreCase)
                    || kind.StartsWith("Container", StringComparison.OrdinalIgnoreCase)
                    || kind.StartsWith("Component", StringComparison.OrdinalIgnoreCase)
                    || kind.StartsWith("Node", StringComparison.OrdinalIgnoreCase))
                {
                    string alias = args.Length > 0 ? Unquote(args[0]) : $"n{result.Nodes.Count + 1}";
                    string label = args.Length > 1 ? Unquote(args[1]) : alias;
                    string description = args.Length > 2 ? Unquote(args[2]) : string.Empty;
                    result.Nodes.Add(new C4Node(kind, alias, label, description));
                }
            }
        }

        diagram = result;
        return true;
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
                if (c == quote)
                {
                    quoted = false;
                }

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

        if (current.Length > 0)
        {
            parts.Add(current.ToString().Trim());
        }

        return [.. parts];
    }

    // ----------------------------------------------------------------- zenuml
    private static bool ParseZenUml(string[] lines, out ZenUmlDiagram? diagram, out string? error)
    {
        var result = new ZenUmlDiagram();
        diagram = null;
        error = null;
        foreach (string raw in Body(lines))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal) || line == "}" || line.StartsWith("if", StringComparison.Ordinal) || line.StartsWith("while", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.StartsWith("title", StringComparison.OrdinalIgnoreCase))
            {
                result.Title = Unquote(line[5..]);
                continue;
            }

            if (line.StartsWith('@'))
            {
                AddParticipant(result, Unquote(line[1..]));
                continue;
            }

            if (line.StartsWith("participant", StringComparison.OrdinalIgnoreCase))
            {
                AddParticipant(result, Unquote(line[11..]));
                continue;
            }

            int replyArrow = line.IndexOf("-->", StringComparison.Ordinal);
            int arrow = replyArrow >= 0 ? replyArrow : line.IndexOf("->", StringComparison.Ordinal);
            if (arrow > 0)
            {
                bool reply = replyArrow >= 0;
                string from = Unquote(line[..arrow]);
                string rest = line[(arrow + (reply ? 3 : 2))..];
                int colon = rest.IndexOf(':');
                string to = colon >= 0 ? rest[..colon].Trim() : rest.Trim();
                string text = colon >= 0 ? Unquote(rest[(colon + 1)..]) : string.Empty;
                if (from.Length > 0 && to.Length > 0)
                {
                    AddParticipant(result, from);
                    AddParticipant(result, to);
                    result.Steps.Add(new ZenUmlStep(from, to, text, reply));
                }

                continue;
            }

            Match call = ArrowCall.Match(line);
            if (call.Success)
            {
                result.Steps.Add(new ZenUmlStep(result.Participants.Count > 0 ? result.Participants[0] : "Client", call.Groups[1].Value, Unquote(call.Groups[2].Value)));
            }
        }

        diagram = result;
        return true;
    }

    private static void AddParticipant(ZenUmlDiagram diagram, string name)
    {
        if (name.Length > 0 && !diagram.Participants.Contains(name))
        {
            diagram.Participants.Add(name);
        }
    }
}
