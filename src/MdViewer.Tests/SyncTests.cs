using System.Drawing;
using System.Reflection;
using MdViewer.App;
using MdViewer.Core.Markdown;
using MdViewer.Render;
using MdViewer.Render.Layout;
using MdViewer.Render.Text;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>Editor ↔ preview synchronisation primitives: line map, viewport and click events.</summary>
public static class SyncTests
{
    public static void Run()
    {
        Harness.Suite("editor-preview sync");

        Harness.Test("source line map converts lines to layout Y and back", () =>
        {
            const string markdown = "# Heading\n\nFirst paragraph.\n\nSecond paragraph.\n\n```cs\nvar x = 1;\n```\n";
            MarkdownDocument document = new MarkdownParser().Parse(markdown);
            using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetDocument(document);
            DocumentLayout layout = renderer.EnsureLayout(700f)!;

            BlockLayout paragraph = layout.Blocks.OfType<TextVisual>().First(b => b.Source is ParagraphBlock p && p.LineNumber == 3);
            float top = SourceLineMap.TopForLine(layout, 3);
            Harness.True(MathF.Abs(top - paragraph.Top) < 1f, $"line 3 maps to its paragraph ({top} vs {paragraph.Top})");

            int back = SourceLineMap.LineForY(layout, paragraph.Top + 2f);
            Harness.Equal(3, back, "layout Y maps back to the source line");

            float headTop = SourceLineMap.TopForLine(layout, 1);
            Harness.True(headTop <= paragraph.Top, "heading is above the paragraph");
        });

        Harness.Test("editor reports the first visible line and scrolls the viewport", () =>
        {
            var editor = new MarkdownEditor { Size = new Size(500, 200) };
            editor.ApplyTheme(ThemeCatalog.Light, new FontBook(1f));
            editor.Text = string.Join("\n", Enumerable.Range(1, 80).Select(i => $"line {i}"));
            int events = 0;
            editor.ViewportChanged += (_, _) => events++;
            editor.ScrollViewportToLine(40);
            Harness.True(events >= 1, "viewport event raised");
            Harness.True(editor.FirstVisibleLine > 5 && editor.FirstVisibleLine <= 40, $"first visible line {editor.FirstVisibleLine}");
            Harness.Equal(0, editor.CaretIndex, "caret did not move");
            editor.Dispose();
        });

        Harness.Test("plain click on the rendered page raises PositionClicked with layout Y", () =>
        {
            var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetDocument(new MarkdownParser().Parse("Hello plain text.\n"));
            var view = new DocumentView { Renderer = renderer, Size = new Size(900, 600) };
            view.RebindLayout();
            try
            {
                float captured = -1f;
                view.PositionClicked += (_, y) => captured = y;
                MethodInfo? onMouseUp = typeof(DocumentView).GetMethod("OnMouseUp", BindingFlags.Instance | BindingFlags.NonPublic);
                Harness.True(onMouseUp is not null, "OnMouseUp found");
                onMouseUp!.Invoke(view, [new MouseEventArgs(MouseButtons.Left, 1, 240, 40, 0)]);
                Harness.True(captured >= 0f, $"position reported ({captured})");
            }
            finally
            {
                view.Dispose();
                renderer.Dispose();
            }
        });
    }
}
