using MdViewer.Core.Markdown;
using MdViewer.Render;
using MdViewer.Render.Layout;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>П.17: line numbers in code cards, diff highlighting, collapsing and numbered copy.</summary>
public static class CodeBlockTests
{
    public static void Run()
    {
        Harness.Suite("code blocks");

        Harness.Test("line numbers add a gutter and number each line", () =>
        {
            DocumentLayout layout = Layout(Fence("text", 12), new RenderSettings { CodeLineNumbers = true }, out MarkdownRenderer renderer);
            using (renderer)
            {
                var code = (CodeVisual)layout.Blocks[0];
                Harness.True(code.LineNumbers, "numbers enabled");
                Harness.True(code.Gutter > 0f, "gutter reserved");
                Harness.Equal(12, code.Lines.Count, "line count");
                Harness.Equal(1, code.Lines[0].Number, "first number");
                Harness.Equal(12, code.Lines[^1].Number, "last number");
                Harness.True(code.Lines[0].Runs.Count > 0 && code.Lines[0].Runs[0].X >= code.Gutter - 0.01f, "runs shifted past the gutter");
            }
        });

        Harness.Test("line numbers are off by default", () =>
        {
            DocumentLayout layout = Layout(Fence("text", 3), null, out MarkdownRenderer renderer);
            using (renderer)
            {
                var code = (CodeVisual)layout.Blocks[0];
                Harness.False(code.LineNumbers, "numbers disabled");
                Harness.Equal(0f, code.Gutter, "no gutter");
                Harness.True(code.Lines[0].Runs[0].X < 1f, "runs start at zero");
            }
        });

        Harness.Test("numbered copy right-aligns line numbers", () =>
        {
            Harness.Equal("1  alpha\n2  beta\n3  gamma", CodeNumberSample("alpha\nbeta\ngamma"), "three lines");
            Harness.Equal(
                " 1  a\n 2  b\n 3  c\n 4  d\n 5  e\n 6  f\n 7  g\n 8  h\n 9  i\n10  j\n11  k",
                CodeNumberSample("a\nb\nc\nd\ne\nf\ng\nh\ni\nj\nk"),
                "width from line count");
        });

        Harness.Test("diff lines carry semantic colours", () =>
        {
            const string markdown = "```diff\n@@ -1,2 +1,2 @@\n-old line\n+new line\n context\n```\n";
            DocumentLayout layout = Layout(markdown, null, out MarkdownRenderer renderer);
            using (renderer)
            {
                var code = (CodeVisual)layout.Blocks[0];
                Harness.Equal(CodeDiffKind.Hunk, code.Lines[0].Diff, "hunk");
                Harness.Equal(CodeDiffKind.Removed, code.Lines[1].Diff, "removed");
                Harness.Equal(CodeDiffKind.Added, code.Lines[2].Diff, "added");
                Harness.Equal(CodeDiffKind.None, code.Lines[3].Diff, "context");

                Palette palette = ThemeCatalog.Light.Colors;
                Harness.True(code.Lines[0].Runs[0].Style.Color == palette.DiffHunkText, "hunk colour");
                Harness.True(code.Lines[1].Runs[0].Style.Color == palette.DiffDelText, "removed colour");
                Harness.True(code.Lines[2].Runs[0].Style.Color == palette.DiffAddText, "added colour");
                Harness.True(code.Lines[3].Runs[0].Style.Color == palette.CodeText, "context keeps code colour");
            }
        });

        Harness.Test("long code blocks collapse to a preview when enabled", () =>
        {
            string markdown = Fence("csharp", 40);
            DocumentLayout collapsedLayout = Layout(markdown, new RenderSettings { CollapseCode = true }, out MarkdownRenderer collapsedRenderer);
            using (collapsedRenderer)
            {
                var collapsed = (CodeVisual)collapsedLayout.Blocks[0];
                Harness.True(collapsed.Collapsible, "collapsed");
                Harness.True(collapsed.CanCollapse, "can collapse");
                Harness.Equal(12, collapsed.Lines.Count, "preview lines");
                Harness.Equal(28, collapsed.HiddenLines, "hidden lines");
                Harness.True(collapsed.CollapseBarHeight > 0f, "collapse bar");

                DocumentLayout fullLayout = Layout(markdown, new RenderSettings { CollapseCode = false }, out MarkdownRenderer fullRenderer);
                using (fullRenderer)
                {
                    var full = (CodeVisual)fullLayout.Blocks[0];
                    Harness.False(full.Collapsible, "not collapsed when disabled");
                    Harness.Equal(40, full.Lines.Count, "all lines shown");
                    Harness.True(collapsed.Height < full.Height, "collapsed card is shorter");
                }
            }
        });

        Harness.Test("expanding a collapsed block shows every line again", () =>
        {
            DocumentLayout layout = Layout(Fence("csharp", 40), new RenderSettings { CollapseCode = true }, out MarkdownRenderer renderer);
            using (renderer)
            {
                var collapsed = (CodeVisual)layout.Blocks[0];
                string anchor = collapsed.AnchorId ?? string.Empty;
                Harness.True(anchor.Length > 0, "anchor exists");

                renderer.ToggleCodeExpanded(anchor);
                var expanded = (CodeVisual)renderer.EnsureLayout(760f)!.Blocks[0];
                Harness.False(expanded.Collapsible, "expanded");
                Harness.Equal(40, expanded.Lines.Count, "full line count");

                renderer.ToggleCodeExpanded(anchor);
                var again = (CodeVisual)renderer.EnsureLayout(760f)!.Blocks[0];
                Harness.True(again.Collapsible, "collapsed again");
                Harness.Equal(12, again.Lines.Count, "preview again");
            }
        });

        Harness.Test("short code blocks are never collapsed", () =>
        {
            DocumentLayout layout = Layout(Fence("csharp", 10), new RenderSettings { CollapseCode = true }, out MarkdownRenderer renderer);
            using (renderer)
            {
                var code = (CodeVisual)layout.Blocks[0];
                Harness.False(code.Collapsible, "short block stays open");
                Harness.False(code.CanCollapse, "short block cannot collapse");
                Harness.Equal(10, code.Lines.Count, "all lines");
            }
        });
    }


    private static DocumentLayout Layout(string markdown, RenderSettings? settings, out MarkdownRenderer renderer, float width = 760f)
    {
        renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f) { Settings = settings ?? new RenderSettings() };
        renderer.SetDocument(new MarkdownParser().Parse(markdown));
        return renderer.EnsureLayout(width)!;
    }

    private static string Fence(string language, int lines)
    {
        var sb = new System.Text.StringBuilder("```" + language + "\n");
        for (int i = 1; i <= lines; i++)
        {
            sb.Append("line ").Append(i).Append('\n');
        }

        sb.Append("```\n");
        return sb.ToString();
    }

    private static string CodeNumberSample(string text) =>
        MdViewer.App.DocumentView.NumberedCode(text);
}
