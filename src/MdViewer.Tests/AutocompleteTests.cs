using MdViewer.App;
using MdViewer.Core.Formulas;
using MdViewer.Core.Markdown;

namespace MdViewer.Tests;

/// <summary>W13: editor completion model (anchors, files, emoji, TeX) and editor wiring.</summary>
public static class AutocompleteTests
{
    public static void Run()
    {
        Harness.Suite("editor completion");

        var context = new CompletionContext
        {
            Anchors = ["intro", "details", "installation"],
            Files = ["notes.md", "picture.png"],
        };

        Harness.Test("link targets complete anchors and files", () =>
        {
            CompletionState? anchor = EditorCompletion.GetState("See [x](#int", 12, context);
            Harness.True(anchor is not null, "anchor state");
            Harness.Equal(CompletionKind.Anchor, anchor!.Kind, "anchor kind");
            Harness.Equal(8, anchor.Start, "trigger start");
            Harness.Equal(1, anchor.Items.Count, "one anchor");
            Harness.Equal("#intro", anchor.Items[0].Insert, "anchor insert");

            CompletionState? file = EditorCompletion.GetState("[x](no", 6, context);
            Harness.True(file is not null, "file state");
            Harness.True(file!.Items.Any(i => i.Insert == "notes.md"), "file suggestion");

            CompletionState? all = EditorCompletion.GetState("[x](", 4, context);
            Harness.True(all is not null && all.Items.Count == 5, "anchors + files listed");
            Harness.False(EditorCompletion.GetState("[x](https://", 12, context) is { Items.Count: > 0 }, "no completion for url with space? https has no match");
        });

        Harness.Test("emoji and TeX commands complete from their vocabularies", () =>
        {
            string emojiName = Emoji.Names.OrderBy(n => n, StringComparer.Ordinal).First();
            string prefix = emojiName[..Math.Min(2, emojiName.Length)];
            CompletionState? emoji = EditorCompletion.GetState(":" + prefix, 1 + prefix.Length, context);
            Harness.True(emoji is not null, "emoji state");
            Harness.Equal(CompletionKind.Emoji, emoji!.Kind, "emoji kind");
            Harness.True(emoji.Items.Any(i => i.Insert == ":" + emojiName + ":"), "emoji insert");

            string commandName = MathSymbols.CommandNames.OrderBy(n => n, StringComparer.Ordinal).First(n => n.Length >= 2);
            string cmdPrefix = commandName[..2];
            CompletionState? tex = EditorCompletion.GetState("\\" + cmdPrefix, 1 + cmdPrefix.Length, context);
            Harness.True(tex is not null, "tex state");
            Harness.Equal(CompletionKind.Command, tex!.Kind, "command kind");
            Harness.True(tex.Items.Any(i => i.Insert == "\\" + commandName), "command insert");
        });

        Harness.Test("editor opens completion, navigates and accepts with Enter/Tab semantics", () =>
        {
            using var editor = new MarkdownEditor { CompletionContext = context };
            foreach (char c in "[go](#int")
            {
                editor.TypeCharacter(c);
            }

            Harness.True(editor.CompletionOpen, "open on link target");
            Harness.Equal(1, editor.CompletionItems.Count, "one candidate");
            Harness.Equal("#intro", editor.CompletionItems[0].Insert, "candidate");
            Harness.True(editor.CompletionAccept(), "accepted");
            Harness.False(editor.CompletionOpen, "closed");
            Harness.True(editor.Text.StartsWith("[go](#intro"), "text replaced");
        });

        Harness.Test("navigation wraps and Escape closes without changing text", () =>
        {
            using var editor = new MarkdownEditor { CompletionContext = context };
            foreach (char c in "[x](#")
            {
                editor.TypeCharacter(c);
            }

            Harness.True(editor.CompletionOpen, "open");
            Harness.Equal(3, editor.CompletionItems.Count, "three anchors");
            editor.CompletionMove(-1);
            Harness.Equal(2, editor.CompletionIndex, "wraps up");
            editor.CompletionMove(1);
            Harness.Equal(0, editor.CompletionIndex, "wraps down");
            editor.CompletionCancel();
            Harness.False(editor.CompletionOpen, "closed");
            Harness.True(editor.Text.StartsWith("[x](#"), "text unchanged");
        });

        Harness.Test("MainForm supplies document anchors to the editor context", () =>
        {
            string temp = Path.Combine(Path.GetTempPath(), "mdview-comp-" + Guid.NewGuid().ToString("N"));
            string? previousOverride = AppSettings.DirectoryOverride;
            try
            {
                Directory.CreateDirectory(temp);
                string path = Path.Combine(temp, "doc.md");
                File.WriteAllText(path, "# Introduction\n\n## Details\n\nText\n");
                AppSettings.DirectoryOverride = Path.Combine(temp, "profile");
                using var form = new MainForm(new AppSettings());
                form.OpenFile(path);
                Harness.True(form.Editor.CompletionContext.Anchors.Contains("introduction"), "anchor supplied");
                Harness.True(form.Editor.CompletionContext.Anchors.Contains("details"), "second anchor");
                Harness.True(form.Editor.CompletionContext.Files.Contains("doc.md"), "local file supplied");
            }
            finally
            {
                AppSettings.DirectoryOverride = previousOverride;
                if (Directory.Exists(temp))
                {
                    Directory.Delete(temp, true);
                }
            }
        });
    }
}
