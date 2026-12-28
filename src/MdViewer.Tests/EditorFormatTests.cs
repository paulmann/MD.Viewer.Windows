using System.Drawing;
using MdViewer.App;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>Rich editor actions: formatting, auto-pairs, smart Enter, line operations.</summary>
public static class EditorFormatTests
{
    public static void Run()
    {
        Harness.Suite("editor formatting");

        Harness.Test("bold wraps the selection and keeps the text", () =>
        {
            using MarkdownEditor editor = MakeEditor("hello world", 0);
            editor.SetSelection(0, 5);
            editor.ApplyFormat(FormatKind.Bold);
            Harness.Equal("**hello** world", editor.Text, "bold");
            editor.SetSelection(0, 9);
            editor.ApplyFormat(FormatKind.Bold);
            Harness.Equal("hello world", editor.Text, "second toggle removes the markers");
        });

        Harness.Test("headings toggle on the current line", () =>
        {
            using MarkdownEditor editor = MakeEditor("Title\nbody", 0);
            editor.ApplyFormat(FormatKind.Heading2);
            Harness.Equal("## Title\nbody", editor.Text, "heading added");
            editor.GoToOffset(0);
            editor.ApplyFormat(FormatKind.Heading2);
            Harness.Equal("Title\nbody", editor.Text, "same level removed");
            editor.GoToOffset(0);
            editor.ApplyFormat(FormatKind.Heading1);
            Harness.Equal("# Title\nbody", editor.Text, "level changed");
        });

        Harness.Test("lists toggle as a block and number consecutively", () =>
        {
            using MarkdownEditor editor = MakeEditor("one\ntwo", 0);
            editor.SetSelection(0, editor.Text.Length);
            editor.ApplyFormat(FormatKind.NumberedList);
            Harness.Equal("1. one\n2. two", editor.Text, "numbered");
            editor.SetSelection(0, editor.Text.Length);
            editor.ApplyFormat(FormatKind.NumberedList);
            Harness.Equal("one\ntwo", editor.Text, "numbered removed");
            editor.SetSelection(0, editor.Text.Length);
            editor.ApplyFormat(FormatKind.TaskList);
            Harness.Equal("- [ ] one\n- [ ] two", editor.Text, "tasks");
            editor.SetSelection(0, editor.Text.Length);
            editor.ApplyFormat(FormatKind.Quote);
            Harness.Equal("> - [ ] one\n> - [ ] two", editor.Text, "quote");
        });

        Harness.Test("checkbox toggles on the current line", () =>
        {
            using MarkdownEditor editor = MakeEditor("- [ ] task", 3);
            editor.ApplyFormat(FormatKind.ToggleTask);
            Harness.Equal("- [x] task", editor.Text, "checked");
            editor.ApplyFormat(FormatKind.ToggleTask);
            Harness.Equal("- [ ] task", editor.Text, "unchecked");
        });

        Harness.Test("auto-pairs insert both characters and step over the twin", () =>
        {
            using MarkdownEditor editor = MakeEditor(string.Empty, 0);
            editor.TypeCharacter('(');
            Harness.Equal("()", editor.Text, "brackets paired");
            Harness.Equal(1, editor.CaretIndex, "caret inside");
            editor.TypeCharacter('a');
            editor.TypeCharacter(')');
            Harness.Equal("(a)", editor.Text, "closing bracket steps over");
            Harness.Equal(3, editor.CaretIndex, "caret after");
            editor.TypeCharacter('*');
            Harness.Equal("(a)**", editor.Text, "asterisk paired");
            editor.TypeCharacter('*');
            Harness.Equal("(a)**", editor.Text, "asterisk steps over");
            Harness.Equal(5, editor.CaretIndex, "caret after second asterisk");
        });

        Harness.Test("typing a pair character wraps the selection", () =>
        {
            using MarkdownEditor editor = MakeEditor("word", 0);
            editor.SetSelection(0, 4);
            editor.TypeCharacter('*');
            Harness.Equal("*word*", editor.Text, "wrapped");
        });

        Harness.Test("smart Enter continues and exits lists, tasks and quotes", () =>
        {
            using MarkdownEditor editor = MakeEditor("- item", 6);
            editor.InsertNewline();
            Harness.Equal("- item\n- ", editor.Text, "bullet continued");
            editor.InsertNewline();
            Harness.Equal("- item\n", editor.Text, "empty bullet exits list");

            editor.Text = "1. first";
            editor.GoToOffset(editor.Text.Length);
            editor.InsertNewline();
            Harness.Equal("1. first\n2. ", editor.Text, "number incremented");

            editor.Text = "- [ ] task";
            editor.GoToOffset(editor.Text.Length);
            editor.InsertNewline();
            Harness.Equal("- [ ] task\n- [ ] ", editor.Text, "task continued");
            editor.InsertNewline();
            Harness.Equal("- [ ] task\n", editor.Text, "empty task exits list");

            editor.Text = "> quote";
            editor.GoToOffset(editor.Text.Length);
            editor.InsertNewline();
            Harness.Equal("> quote\n> ", editor.Text, "quote continued");
            editor.InsertNewline();
            Harness.Equal("> quote\n", editor.Text, "empty quote exits quote");
        });

        Harness.Test("code block fence closes on Enter", () =>
        {
            using MarkdownEditor editor = MakeEditor("```cs", 5);
            editor.InsertNewline();
            Harness.Equal("```cs\n\n```", editor.Text, "fence closed");
            Harness.Equal(6, editor.CaretIndex, "caret in the body");
        });

        Harness.Test("line operations move and duplicate lines", () =>
        {
            using MarkdownEditor editor = MakeEditor("one\ntwo", 5);
            editor.MoveLines(-1);
            Harness.Equal("two\none", editor.Text, "moved up");
            Harness.Equal(1, editor.CaretIndex, "caret followed the line");
            editor.MoveLines(1);
            Harness.Equal("one\ntwo", editor.Text, "moved down");
            editor.GoToOffset(1);
            editor.DuplicateLine();
            Harness.Equal("one\none\ntwo", editor.Text, "duplicated");
        });

        Harness.Test("block wrappers produce valid Markdown", () =>
        {
            using MarkdownEditor editor = MakeEditor(string.Empty, 0);
            editor.ApplyFormat(FormatKind.MathBlock);
            Harness.Equal("$$\n\n$$", editor.Text, "math block");
            Harness.Equal(3, editor.CaretIndex, "caret inside math block");

            editor.Text = "x + y";
            editor.SetSelection(0, 5);
            editor.ApplyFormat(FormatKind.CodeBlock);
            Harness.Equal("```\nx + y\n```", editor.Text, "code block wraps selection");

            editor.Text = string.Empty;
            editor.GoToOffset(0);
            editor.ApplyFormat(FormatKind.Table);
            Harness.Contains(editor.Text, "| Column 1 | Column 2 |", "table header");
            Harness.Contains(editor.Text, "| --- | --- |", "table delimiter");
        });
    }


    private static MarkdownEditor MakeEditor(string text, int caret = 0)
    {
        var editor = new MarkdownEditor { Size = new Size(700, 400) };
        editor.ApplyTheme(ThemeCatalog.Light, new MdViewer.Render.Text.FontBook(1f));
        editor.Text = text;
        editor.GoToOffset(caret);
        return editor;
    }
}
