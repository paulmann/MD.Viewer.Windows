using MdViewer.App;

namespace MdViewer.Tests;

/// <summary>W03: slash-command menu in the Markdown editor.</summary>
public static class SlashCommandTests
{
    public static void Run()
    {
        Harness.Suite("slash commands");

        Harness.Test("slash at line start or after whitespace opens at least seven commands", () =>
        {
            Harness.True(SlashCommands.All.Length >= 7, "count");
            Harness.True(SlashCommands.TryMatch("/", 1, out SlashMatch all), "bare slash");
            Harness.Equal(SlashCommands.All.Length, all.Items.Count, "all commands");
            Harness.Equal(0, all.Start, "trigger start");
            Harness.True(SlashCommands.TryMatch("text /", 6, out SlashMatch afterSpace), "after space");
            Harness.Equal(5, afterSpace.Start, "start after space");
            Harness.True(SlashCommands.TryMatch("line\n/he", 8, out SlashMatch filtered), "line start filtered");
            Harness.Equal(1, filtered.Items.Count, "heading only");
            Harness.Equal("heading", filtered.Items[0].Id, "heading id");
        });

        Harness.Test("slash inside a word or after whitespace in the query is not a trigger", () =>
        {
            Harness.False(SlashCommands.TryMatch("a/b", 3, out _), "inside word");
            Harness.False(SlashCommands.TryMatch("/heading more", 13, out _), "space ends query");
            Harness.False(SlashCommands.TryMatch("path \\/x", 7, out _), "no whitespace before slash");
            Harness.False(SlashCommands.TryMatch("no trigger here", 15, out _), "no slash");
            Harness.False(SlashCommands.TryMatch(string.Empty, 0, out _), "empty");
        });

        Harness.Test("each command builds the expected Markdown snippet", () =>
        {
            (string r1, int c1) = SlashCommands.Build(Find("heading"));
            Harness.Equal("# ", r1, "heading");
            Harness.Equal(2, c1, "heading caret");
            Harness.Equal("- ", SlashCommands.Build(Find("bullet")).Replacement, "bullet");
            Harness.Equal("1. ", SlashCommands.Build(Find("numbered")).Replacement, "numbered");
            (string code, int codeCaret) = SlashCommands.Build(Find("code"));
            Harness.Equal("```\n\n```", code, "code block");
            Harness.Equal(4, codeCaret, "caret inside code block");
            Harness.Equal("[text](url)", SlashCommands.Build(Find("link")).Replacement, "link");
            Harness.Equal("> ", SlashCommands.Build(Find("quote")).Replacement, "quote");
        });

        Harness.Test("table command honours rows and columns", () =>
        {
            (string table, _) = SlashCommands.Build(Find("table"), rows: 3, cols: 4);
            string[] lines = table.Split('\n');
            Harness.Equal(4, lines.Length, "header + separator + 2 body rows");
            Harness.Contains(lines[0], "Col 4", "four columns");
            Harness.Equal(4, lines[0].Split('|').Length - 2, "header cells");
            Harness.Contains(lines[1], "---", "separator");
            Harness.Equal(4, lines[3].Split('|').Length - 2, "body cells");
        });

        Harness.Test("editor opens the menu on slash, filters by typing and accepts with Enter semantics", () =>
        {
            using var editor = new MarkdownEditor();
            editor.TypeCharacter('/');
            Harness.True(editor.SlashMenuOpen, "open on slash");
            Harness.True(editor.SlashMenuItems.Count >= 7, "all items");
            editor.TypeCharacter('h');
            Harness.True(editor.SlashMenuOpen, "still open");
            Harness.Equal(1, editor.SlashMenuItems.Count, "filtered");
            Harness.Equal("heading", editor.SlashMenuItems[0].Id, "heading selected");
            Harness.True(editor.SlashAccept(), "accepted");
            Harness.False(editor.SlashMenuOpen, "closed");
            Harness.Equal("# ", editor.Text, "heading inserted");
            Harness.Equal(2, editor.CaretPosition.Column - 1, "caret after marker");
        });

        Harness.Test("navigation wraps, Escape closes without inserting", () =>
        {
            using var editor = new MarkdownEditor();
            editor.TypeCharacter('/');
            int first = editor.SlashMenuIndex;
            editor.SlashMove(-1);
            Harness.Equal(editor.SlashMenuItems.Count - 1, editor.SlashMenuIndex, "wraps up");
            editor.SlashMove(1);
            Harness.Equal(first, editor.SlashMenuIndex, "wraps down");
            editor.SlashCancel();
            Harness.False(editor.SlashMenuOpen, "closed on escape");
            Harness.Equal("/", editor.Text, "text untouched");
        });

        Harness.Test("table slash command inserts the chosen size", () =>
        {
            using var editor = new MarkdownEditor();
            editor.TypeCharacter('/');
            for (int i = 0; i < 4; i++)
            {
                editor.TypeCharacter("table"[i]);
            }

            Harness.True(editor.SlashMenuOpen, "table matched");
            Harness.Equal("table", editor.SlashMenuItems[0].Id, "table command");
            Harness.True(editor.SlashAccept(rows: 3, cols: 3), "accepted");
            Harness.Contains(editor.Text, "| Col 1 | Col 2 | Col 3 |", "three columns");
            Harness.Equal(4, editor.Text.Split('\n').Length, "three rows plus separator");
        });

        Harness.Test("table size dialog defaults to 2x2 and clamps", () =>
        {
            using var dialog = new TableSizeDialog();
            Harness.Equal(2, dialog.Rows, "rows");
            Harness.Equal(2, dialog.Columns, "columns");
            dialog.SetSize(100, 0);
            Harness.Equal(50, dialog.Rows, "rows clamped");
            Harness.Equal(1, dialog.Columns, "cols clamped");
        });

        Harness.Test("slash labels exist in all six languages", () =>
        {
            try
            {
                foreach (string language in L.SupportedLanguages)
                {
                    L.Use(language);
                    foreach (SlashCommand command in SlashCommands.All)
                    {
                        string label = L.T(command.LabelKey);
                        Harness.True(label != command.LabelKey && label.Length > 0, $"{language}:{command.LabelKey}");
                    }

                    foreach (string key in new[] { "slash.table.title", "slash.table.rows", "slash.table.cols", "slash.ok", "slash.cancel" })
                    {
                        Harness.True(L.T(key) != key, $"{language}:{key}");
                    }
                }
            }
            finally
            {
                L.Use("en");
            }
        });
    }


    private static SlashCommand Find(string id) => SlashCommands.All.First(c => c.Id == id);
}
