using MdViewer.Core.Formulas;
using MdViewer.Core.Markdown;

namespace MdViewer.App;

public enum CompletionKind
{
    Anchor,
    File,
    Emoji,
    Command,
}

public sealed record CompletionItem(string Label, string Insert, CompletionKind Kind);

public sealed record CompletionState(int Start, string Prefix, CompletionKind Kind, IReadOnlyList<CompletionItem> Items);

/// <summary>Sources for editor completion supplied by the host window.</summary>
public sealed class CompletionContext
{
    public IReadOnlyList<string> Anchors { get; init; } = [];

    public IReadOnlyList<string> Files { get; init; } = [];

    public static CompletionContext Empty { get; } = new();
}

/// <summary>
/// W13: completion model for the Markdown editor. Triggers:
/// <c>](</c> link target → document anchors (<c>#id</c>) and local files,
/// <c>:name</c> → emoji, <c>\command</c> → TeX commands.
/// </summary>
public static class EditorCompletion
{
    public const int MaxItems = 20;

    public static CompletionState? GetState(string text, int caret, CompletionContext? context)
    {
        context ??= CompletionContext.Empty;
        if (string.IsNullOrEmpty(text) || caret <= 0 || caret > text.Length)
        {
            return null;
        }

        // 1. link target: after "](" with no whitespace or ")" before the caret.
        int linkStart = -1;
        for (int i = caret - 1; i >= 0; i--)
        {
            char c = text[i];
            if (c == ')' || char.IsWhiteSpace(c))
            {
                break;
            }

            if (c == '(' && i > 0 && text[i - 1] == ']')
            {
                linkStart = i + 1;
                break;
            }
        }

        if (linkStart >= 0)
        {
            string prefix = text[linkStart..caret];
            var items = new List<CompletionItem>();
            if (prefix.StartsWith('#'))
            {
                string query = prefix[1..];
                foreach (string anchor in context.Anchors)
                {
                    if (anchor.Contains(query, StringComparison.OrdinalIgnoreCase))
                    {
                        items.Add(new CompletionItem("#" + anchor, "#" + anchor, CompletionKind.Anchor));
                    }
                }

                items = items.Take(MaxItems).ToList();
                return items.Count == 0 ? null : new CompletionState(linkStart, prefix, CompletionKind.Anchor, items);
            }

            foreach (string file in context.Files)
            {
                if (file.Contains(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    items.Add(new CompletionItem(file, file, CompletionKind.File));
                }
            }

            foreach (string anchor in context.Anchors)
            {
                if (("#" + anchor).Contains(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    items.Add(new CompletionItem("#" + anchor, "#" + anchor, CompletionKind.Anchor));
                }
            }

            items = items.Take(MaxItems).ToList();
            return items.Count == 0 ? null : new CompletionState(linkStart, prefix, CompletionKind.File, items);
        }

        // 2. emoji: ":prefix" after start/whitespace/open bracket.
        int colon = -1;
        for (int i = caret - 1; i >= 0 && caret - i <= 32; i--)
        {
            char c = text[i];
            if (c == ':')
            {
                colon = i;
                break;
            }

            if (!char.IsLetterOrDigit(c) && c != '_' && c != '+' && c != '-')
            {
                break;
            }
        }

        if (colon >= 0 && colon < caret - 1 && colon - 1 < caret && (colon == 0 || char.IsWhiteSpace(text[colon - 1]) || text[colon - 1] is '(' or '[' or '"' or '\''))
        {
            string query = text[(colon + 1)..caret];
            if (query.Length > 0)
            {
                var items = new List<CompletionItem>();
                foreach (string name in Emoji.Names)
                {
                    if (name.StartsWith(query, StringComparison.OrdinalIgnoreCase))
                    {
                        items.Add(new CompletionItem(":" + name + ":", ":" + name + ":", CompletionKind.Emoji));
                    }
                }

                items = items.Take(MaxItems).ToList();
                if (items.Count > 0)
                {
                    return new CompletionState(colon, ":" + query, CompletionKind.Emoji, items);
                }
            }
        }

        // 3. TeX command: "\prefix".
        int backslash = -1;
        for (int i = caret - 1; i >= 0 && caret - i <= 32; i--)
        {
            char c = text[i];
            if (c == '\\')
            {
                backslash = i;
                break;
            }

            if (!char.IsLetter(c))
            {
                break;
            }
        }

        if (backslash >= 0 && backslash < caret - 1)
        {
            string query = text[(backslash + 1)..caret];
            if (query.Length > 0)
            {
                var items = new List<CompletionItem>();
                foreach (string command in MathSymbols.CommandNames)
                {
                    if (command.StartsWith(query, StringComparison.OrdinalIgnoreCase))
                    {
                        items.Add(new CompletionItem("\\" + command, "\\" + command, CompletionKind.Command));
                    }
                }

                items = items.Take(MaxItems).ToList();
                if (items.Count > 0)
                {
                    return new CompletionState(backslash, "\\" + query, CompletionKind.Command, items);
                }
            }
        }

        return null;
    }
}
