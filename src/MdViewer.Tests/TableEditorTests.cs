using System.Drawing;
using MdViewer.App;
using MdViewer.Core.Markdown;
using MdViewer.Render.Text;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>Markdown table model and the editor integration around the caret.</summary>
public static class TableEditorTests
{
    public static void Run()
    {
        Harness.Suite("table editor");

        Harness.Test("table model parses alignment and cell escapes", () =>
        {
            string[] lines =
            [
                "| Name | Value | Note |",
                "| :--- | ---: | :---: |",
                "| A | 1 | a\\|b |",
                "| B | 2 | plain |",
            ];
            Harness.True(MarkdownTableModel.TryParse(lines, out MarkdownTableModel? model), "parsed");
            Harness.Equal(3, model!.ColumnCount, "columns");
            Harness.Equal("---:", model.Aligns[1], "right align");
            Harness.Equal(":---:", model.Aligns[2], "center align");
            Harness.Equal("a|b", model.Rows[0][2], "escaped pipe decoded");
            string rendered = model.ToMarkdown();
            Harness.Contains(rendered, "| Name | Value | Note |", "header");
            Harness.Contains(rendered, "| :--- | ---: | :---: |", "delimiters");
            Harness.Contains(rendered, "a\\|b", "pipe escaped again");
        });

        Harness.Test("table model adds and removes rows and columns", () =>
        {
            MarkdownTableModel model = MarkdownTableModel.Create(2, 1);
            model.AddRow();
            Harness.Equal(2, model.Rows.Count, "rows after add");
            model.AddColumn("Extra");
            Harness.Equal(3, model.ColumnCount, "columns after add");
            Harness.Equal(3, model.Rows[0].Count, "row widened");
            Harness.True(model.RemoveColumn(2), "column removed");
            Harness.Equal(2, model.ColumnCount, "back to two columns");
            Harness.False(model.RemoveRow(99), "bad row index ignored");
            Harness.True(model.RemoveRow(1), "row removed");
            Harness.Equal(1, model.Rows.Count, "one row left");
        });

        Harness.Test("editor finds the table under the caret and replaces it", () =>
        {
            var editor = new MarkdownEditor { Size = new Size(600, 400) };
            editor.ApplyTheme(ThemeCatalog.Light, new FontBook(1f));
            editor.Text = "Intro paragraph.\n\n| A | B |\n| --- | --- |\n| 1 | 2 |\n\nAfter text.";
            int caret = editor.Text.IndexOf("| 1 | 2 |", StringComparison.Ordinal);
            editor.GoToOffset(caret + 3);
            var span = editor.TableAtCaret();
            Harness.True(span is not null, "table found");
            Harness.Equal("A", span!.Value.Model.Headers[0], "header A");
            Harness.Equal("1", span.Value.Model.Rows[0][0], "cell 1");

            span.Value.Model.AddColumn("C");
            span.Value.Model.Rows[0][2] = "3";
            editor.ReplaceRange(span.Value.Start, span.Value.Length, span.Value.Model.ToMarkdown());
            Harness.Contains(editor.Text, "| A | B | C |", "header updated");
            Harness.Contains(editor.Text, "| 1 | 2 | 3 |", "row updated");
            Harness.Contains(editor.Text, "Intro paragraph.", "text before kept");
            Harness.Contains(editor.Text, "After text.", "text after kept");
            editor.Dispose();
        });

        Harness.Test("editor returns no table outside a table", () =>
        {
            var editor = new MarkdownEditor { Size = new Size(600, 400) };
            editor.Text = "plain paragraph\n\n| not a table |\n";
            editor.GoToOffset(2);
            Harness.True(editor.TableAtCaret() is null, "no table at paragraph");
            editor.Dispose();
        });
    }
}
