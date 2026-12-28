using System.Drawing;
using MdViewer.App;
using MdViewer.Core.Markdown;
using MdViewer.Render;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>Selection, copy and hit-testing of the rendered document view.</summary>
public static class SelectionTests
{
    public static void Run()
    {
        Harness.Suite("selection");

        Harness.Test("select all yields the rendered text in reading order", () =>
        {
            var (renderer, view) = MakeView("# Title\n\nHello **bold** world.\n\n- First item\n- Second item\n");
            try
            {
                view.SelectAll();
                Harness.True(view.HasSelection, "selection exists");
                string text = view.SelectedText;
                Harness.Equal("Title\nHello bold world.\nFirst item\nSecond item", text, "selected text");
                Harness.Equal(text, view.SelectionMap!.Text, "map text matches");
            }
            finally
            {
                view.Dispose();
                renderer.Dispose();
            }
        });

        Harness.Test("hit test maps a point to the character offset of the line", () =>
        {
            var (renderer, view) = MakeView("Hello world.\n");
            try
            {
                var map = view.SelectionMap!;
                var line = map.Lines.Single(l => l.Text.Contains("Hello"));
                int offset = view.HitTestText(new PointF(line.Left + 1f, line.Top + (line.Height / 2f)));
                Harness.Equal(line.Start, offset, "click at line start");
                view.SelectRange(offset, offset + 5);
                Harness.Equal("Hello", view.SelectedText, "word selection");
            }
            finally
            {
                view.Dispose();
                renderer.Dispose();
            }
        });

        Harness.Test("selection spans paragraphs and code blocks", () =>
        {
            var (renderer, view) = MakeView("# Head\n\nParagraph one.\n\n```cs\nvar x = 1;\n```\n");
            try
            {
                var map = view.SelectionMap!;
                string text = map.Text;
                int start = text.IndexOf("Paragraph", StringComparison.Ordinal);
                int end = text.IndexOf("var x = 1;", StringComparison.Ordinal) + "var x = 1;".Length;
                Harness.True(start >= 0 && end > start, "offsets found");
                view.SelectRange(start, end);
                string selected = view.SelectedText;
                Harness.Contains(selected, "Paragraph one.", "paragraph in selection");
                Harness.Contains(selected, "var x = 1;", "code in selection");
                Harness.True(view.SelectionRectangles().Count >= 2, "selection rectangles per line");
            }
            finally
            {
                view.Dispose();
                renderer.Dispose();
            }
        });

        Harness.Test("selection covers table cells and quotes", () =>
        {
            var (renderer, view) = MakeView("| Name | Value |\n| --- | --- |\n| Alpha | 42 |\n\n> Quoted text\n");
            try
            {
                string text = view.SelectionMap!.Text;
                Harness.Contains(text, "Name", "table header");
                Harness.Contains(text, "Alpha", "table cell");
                Harness.Contains(text, "Quoted text", "quote text");
            }
            finally
            {
                view.Dispose();
                renderer.Dispose();
            }
        });

        Harness.Test("copy selection puts the selected text on the clipboard", () =>
        {
            var (renderer, view) = MakeView("Copy **me** please.\n");
            try
            {
                int start = view.SelectionMap!.Text.IndexOf("please", StringComparison.Ordinal);
                view.SelectRange(start, start + 6);
                Harness.True(view.CopySelection(), "copied");
                string copied = string.Empty;
                for (int attempt = 0; attempt < 40 && copied.Length == 0; attempt++)
                {
                    copied = Clipboard.GetText(TextDataFormat.UnicodeText);
                    if (copied.Length == 0)
                    {
                        Thread.Sleep(25);
                    }
                }

                Harness.Equal("please", copied, "clipboard text");
                view.ClearSelection();
                Harness.False(view.HasSelection, "cleared");
                Harness.Equal(string.Empty, view.SelectedText, "empty selection text");
            }
            finally
            {
                view.Dispose();
                renderer.Dispose();
            }
        });
    }


    private static (MarkdownRenderer Renderer, DocumentView View) MakeView(string markdown)
    {
        var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
        renderer.SetDocument(new MarkdownParser().Parse(markdown));
        var view = new DocumentView { Renderer = renderer, Size = new Size(1000, 700) };
        view.RebindLayout();
        return (renderer, view);
    }
}
