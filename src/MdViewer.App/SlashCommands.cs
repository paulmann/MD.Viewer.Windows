using System.Text;

namespace MdViewer.App;

/// <summary>W03: one entry of the slash-command menu in the Markdown editor.</summary>
public sealed record SlashCommand(string Id, string LabelKey);

/// <summary>Result of matching a slash trigger against the text before the caret.</summary>
public sealed record SlashMatch(int Start, int Length, IReadOnlyList<SlashCommand> Items);

/// <summary>W03: slash-command model (matching and text insertion), independent of the control.</summary>
public static class SlashCommands
{
    public static readonly SlashCommand[] All =
    [
        new("heading", "slash.heading"),
        new("bullet", "slash.bullet"),
        new("numbered", "slash.numbered"),
        new("table", "slash.table"),
        new("code", "slash.code"),
        new("link", "slash.link"),
        new("quote", "slash.quote"),
    ];

    /// <summary>
    /// A slash opens the menu at the start of a line or after whitespace; the text after
    /// it is a prefix filter and may not contain whitespace.
    /// </summary>
    public static bool TryMatch(string text, int caret, out SlashMatch match)
    {
        match = new SlashMatch(0, 0, []);
        if (string.IsNullOrEmpty(text) || caret <= 0 || caret > text.Length)
        {
            return false;
        }

        int lineStart = text.LastIndexOf('\n', caret - 1) + 1;
        int slash = caret - 1;
        while (slash >= lineStart && text[slash] != '/' && !char.IsWhiteSpace(text[slash]))
        {
            slash--;
        }

        if (slash < lineStart || text[slash] != '/')
        {
            return false;
        }

        if (slash > lineStart && !char.IsWhiteSpace(text[slash - 1]))
        {
            return false;
        }

        string query = text[(slash + 1)..caret];
        if (query.Any(char.IsWhiteSpace))
        {
            return false;
        }

        var items = new List<SlashCommand>();
        foreach (SlashCommand command in All)
        {
            if (query.Length == 0
                || command.Id.StartsWith(query, StringComparison.OrdinalIgnoreCase)
                || L.T(command.LabelKey).Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                items.Add(command);
            }
        }

        if (items.Count == 0)
        {
            return false;
        }

        match = new SlashMatch(slash, caret - slash, items);
        return true;
    }

    /// <summary>Builds the replacement text for a command and the caret offset inside it.</summary>
    public static (string Replacement, int CaretOffset) Build(SlashCommand command, int rows = 2, int cols = 2)
    {
        return command.Id switch
        {
            "heading" => ("# ", 2),
            "bullet" => ("- ", 2),
            "numbered" => ("1. ", 3),
            "code" => ("```\n\n```", 4),
            "link" => ("[text](url)", 1),
            "quote" => ("> ", 2),
            "table" => (BuildTable(Math.Clamp(rows, 1, 50), Math.Clamp(cols, 1, 20)), 2),
            _ => (string.Empty, 0),
        };
    }

    private static string BuildTable(int rows, int cols)
    {
        var sb = new StringBuilder();
        sb.Append("| ").Append(string.Join(" | ", Enumerable.Range(1, cols).Select(i => $"Col {i}"))).Append(" |\n");
        sb.Append("| ").Append(string.Join(" | ", Enumerable.Repeat("---", cols))).Append(" |");
        for (int row = 1; row < rows; row++)
        {
            sb.Append("\n| ").Append(string.Join(" | ", Enumerable.Repeat(string.Empty, cols))).Append(" |");
        }

        return sb.ToString();
    }
}
