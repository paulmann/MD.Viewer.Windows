using System.Text;
using System.Text.RegularExpressions;

namespace MdViewer.Core.Diagrams;

/// <summary>
/// Adapters that translate other diagram languages — Graphviz DOT, D2 and a
/// PlantUML sequence/class subset — into the Mermaid subset the viewer renders
/// natively. A failed conversion falls back to the plain code card.
/// </summary>
public static class DiagramAdapters
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);

    public static bool IsDiagramLanguage(string? language) =>
        language?.Trim().ToLowerInvariant() is "dot" or "graphviz" or "d2" or "plantuml" or "puml";

    public static bool TryConvert(string? language, string source, out string mermaid, out string? error)
    {
        error = null;
        mermaid = string.Empty;
        string lang = language?.Trim().ToLowerInvariant() ?? string.Empty;
        return lang switch
        {
            "dot" or "graphviz" => TryDot(source, out mermaid, out error),
            "d2" => TryD2(source, out mermaid, out error),
            "plantuml" or "puml" => TryPlantUml(source, out mermaid, out error),
            _ => Fail("not a diagram language", out error),
        };
    }

    private static bool Fail(string message, out string? error)
    {
        error = message;
        return false;
    }

    // -------------------------------------------------------------------- DOT
    private static bool TryDot(string source, out string mermaid, out string? error)
    {
        mermaid = string.Empty;
        error = null;
        string text = Regex.Replace(source, @"//[^\n]*", string.Empty, RegexOptions.None, RegexTimeout);
        text = Regex.Replace(text, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline, RegexTimeout);
        if (text.Trim().Length == 0)
        {
            return Fail("empty DOT source", out error);
        }

        bool digraph = text.Contains("digraph", StringComparison.OrdinalIgnoreCase);
        var labels = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (Match match in Regex.Matches(text, @"([A-Za-z_][A-Za-z0-9_]*)\s*\[([^\]]*)\]", RegexOptions.None, RegexTimeout))
        {
            Match label = Regex.Match(match.Groups[2].Value, "label\\s*=\\s*\"([^\"]*)\"", RegexOptions.None, RegexTimeout);
            if (label.Success)
            {
                labels[match.Groups[1].Value] = label.Groups[1].Value;
            }
        }

        string withoutAttributes = Regex.Replace(text, @"\[[^\]]*\]", string.Empty, RegexOptions.None, RegexTimeout);
        string pattern = digraph
            ? @"([A-Za-z_][A-Za-z0-9_]*)\s*->\s*([A-Za-z_][A-Za-z0-9_]*)"
            : @"([A-Za-z_][A-Za-z0-9_]*)\s*--\s*([A-Za-z_][A-Za-z0-9_]*)";

        var sb = new StringBuilder("graph LR\n");
        int edges = 0;
        foreach (Match match in Regex.Matches(withoutAttributes, pattern, RegexOptions.None, RegexTimeout))
        {
            string from = match.Groups[1].Value;
            string to = match.Groups[2].Value;
            sb.Append(NodeToken(from, labels)).Append(" --> ").AppendLine(NodeToken(to, labels));
            edges++;
        }

        if (edges == 0)
        {
            return Fail("no edges in DOT source", out error);
        }

        mermaid = sb.ToString();
        return true;
    }

    private static string NodeToken(string name, IReadOnlyDictionary<string, string> labels) =>
        labels.TryGetValue(name, out string? label)
            ? name + "[\"" + label.Replace("\"", "'", StringComparison.Ordinal) + "\"]"
            : name;

    // --------------------------------------------------------------------- D2
    private static bool TryD2(string source, out string mermaid, out string? error)
    {
        mermaid = string.Empty;
        error = null;
        var labels = new Dictionary<string, string>(StringComparer.Ordinal);
        var edges = new List<(string From, string To, string? Label)>();
        string[] lines = source.Replace("\r\n", "\n").Split('\n');
        bool inBlock = false;

        foreach (string raw in lines)
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            if (line.EndsWith('{'))
            {
                inBlock = true;
                continue;
            }

            if (line == "}")
            {
                inBlock = false;
                continue;
            }

            if (inBlock)
            {
                continue;
            }

            int arrow = line.IndexOf("->", StringComparison.Ordinal);
            if (arrow > 0)
            {
                string left = line[..arrow].Trim();
                string right = line[(arrow + 2)..].Trim();
                string? label = null;
                int colon = right.IndexOf(':');
                if (colon >= 0)
                {
                    label = Unquote(right[(colon + 1)..].Trim());
                    right = right[..colon].Trim();
                }

                if (left.Length > 0 && right.Length > 0)
                {
                    edges.Add((left, right, label));
                }

                continue;
            }

            int labelColon = line.IndexOf(':');
            if (labelColon > 0)
            {
                string key = line[..labelColon].Trim();
                string value = Unquote(line[(labelColon + 1)..].Trim());
                if (key is "direction" or "shape" or "style" or "classes" or "vars" or "label" or "icon" or "near")
                {
                    continue;
                }

                if (value.Length > 0)
                {
                    labels[key] = value;
                }
            }
        }

        if (edges.Count == 0)
        {
            return Fail("no connections in D2 source", out error);
        }

        var sb = new StringBuilder("graph LR\n");
        foreach ((string from, string to, string? label) in edges)
        {
            sb.Append(NodeToken(from, labels));
            sb.Append(label is { Length: > 0 } ? " -->|" + label.Replace("|", "/", StringComparison.Ordinal).Replace("\"", "'", StringComparison.Ordinal) + "| " : " --> ");
            sb.AppendLine(NodeToken(to, labels));
        }

        mermaid = sb.ToString();
        return true;
    }

    private static string Unquote(string value)
    {
        string result = value.Trim();
        if (result.Length >= 2 && ((result[0] == '"' && result[^1] == '"') || (result[0] == '\'' && result[^1] == '\'')))
        {
            result = result[1..^1];
        }

        return result;
    }

    // --------------------------------------------------------------- PlantUML
    private static bool TryPlantUml(string source, out string mermaid, out string? error)
    {
        mermaid = string.Empty;
        error = null;
        string[] lines = source.Replace("\r\n", "\n").Split('\n');
        bool isClass = lines.Any(l => l.TrimStart().StartsWith("class ", StringComparison.OrdinalIgnoreCase));
        return isClass ? TryPlantUmlClass(lines, out mermaid, out error) : TryPlantUmlSequence(lines, out mermaid, out error);
    }

    private static bool TryPlantUmlSequence(string[] lines, out string mermaid, out string? error)
    {
        mermaid = string.Empty;
        error = null;
        var sb = new StringBuilder("sequenceDiagram\n");
        int messages = 0;
        var messageRegex = new Regex(@"^\s*(?<from>[A-Za-z0-9_][A-Za-z0-9_ ]*?)\s*(?<arrow>-->>|->>|-->|->|--x|-x)\s*(?<to>[A-Za-z0-9_][A-Za-z0-9_ ]*?)\s*(?::\s*(?<text>.*))?$", RegexOptions.None, RegexTimeout);

        foreach (string raw in lines)
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('@') || line.StartsWith("skinparam", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("!", StringComparison.Ordinal) || line.StartsWith("hide ", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (line.StartsWith("title ", StringComparison.OrdinalIgnoreCase) || line is "autonumber")
            {
                sb.AppendLine(line);
                continue;
            }

            if (line.StartsWith("participant ", StringComparison.OrdinalIgnoreCase) || line.StartsWith("actor ", StringComparison.OrdinalIgnoreCase))
            {
                int attr = line.IndexOf(" as ", StringComparison.OrdinalIgnoreCase);
                if (attr > 0)
                {
                    sb.Append("participant ").AppendLine(line[(attr + 4)..].Trim());
                }

                continue;
            }

            if (line.StartsWith("activate ", StringComparison.OrdinalIgnoreCase) || line.StartsWith("deactivate ", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            Match match = messageRegex.Match(line);
            if (match.Success)
            {
                string from = match.Groups["from"].Value.Trim();
                string to = match.Groups["to"].Value.Trim();
                string arrow = match.Groups["arrow"].Value;
                string text = match.Groups["text"].Success ? match.Groups["text"].Value.Trim() : string.Empty;
                string mermaidArrow = arrow switch
                {
                    "-->" or "-->>" => "-->>",
                    "->" or "->>" => "->>",
                    "-x" or "--x" => "-x",
                    _ => "->>",
                };
                sb.Append(from).Append(mermaidArrow).Append(to).Append(": ").AppendLine(text.Length > 0 ? text : " ");
                messages++;
                continue;
            }

            if (line.StartsWith("note ", StringComparison.OrdinalIgnoreCase) || line is "loop" or "end"
                || line.StartsWith("loop ", StringComparison.OrdinalIgnoreCase) || line.StartsWith("alt ", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("opt ", StringComparison.OrdinalIgnoreCase) || line.StartsWith("else", StringComparison.OrdinalIgnoreCase))
            {
                sb.AppendLine(line);
            }
        }

        if (messages == 0)
        {
            return Fail("no sequence messages in PlantUML source", out error);
        }

        mermaid = sb.ToString();
        return true;
    }

    private static bool TryPlantUmlClass(string[] lines, out string mermaid, out string? error)
    {
        mermaid = string.Empty;
        error = null;
        var sb = new StringBuilder("classDiagram\n");
        int classes = 0;
        int depth = 0;
        var relation = new Regex(@"(?<left>[A-Za-z_][A-Za-z0-9_]*)\s*(?<rel><\|--|\*--|o--|\.\.>|-->)\s*(?<right>[A-Za-z_][A-Za-z0-9_]*)\s*(?::\s*(?<label>.*))?$", RegexOptions.None, RegexTimeout);

        foreach (string raw in lines)
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('@') || line.StartsWith("skinparam", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith('!') || line.StartsWith("hide ", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (depth > 0)
            {
                if (line == "}")
                {
                    depth = 0;
                    sb.AppendLine("}");
                    continue;
                }

                string member = line.TrimEnd(';');
                sb.AppendLine("    " + member);
                continue;
            }

            if (line.StartsWith("class ", StringComparison.OrdinalIgnoreCase) || line.StartsWith("interface ", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("abstract ", StringComparison.OrdinalIgnoreCase))
            {
                classes++;
                if (line.EndsWith('{'))
                {
                    sb.AppendLine(line[..^1].Trim() + " {");
                    depth = 1;
                }
                else
                {
                    sb.AppendLine(line);
                }

                continue;
            }

            Match match = relation.Match(line);
            if (match.Success)
            {
                string label = match.Groups["label"].Success ? match.Groups["label"].Value.Trim() : string.Empty;
                sb.Append(match.Groups["left"].Value).Append(' ').Append(match.Groups["rel"].Value).Append(' ').Append(match.Groups["right"].Value);
                if (label.Length > 0)
                {
                    sb.Append(" : ").Append(label);
                }

                sb.AppendLine();
            }
        }

        if (classes == 0)
        {
            return Fail("no classes in PlantUML source", out error);
        }

        mermaid = sb.ToString();
        return true;
    }
}
