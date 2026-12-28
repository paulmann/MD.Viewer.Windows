using MdViewer.Core.Markdown;
using MdViewer.Render;
using MdViewer.Render.Layout;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>Safe HTML subset (kbd, mark, sub, sup, br, details) becomes native nodes.</summary>
public static class SafeHtmlTests
{
    public static void Run()
    {
        Harness.Suite("safe html subset");

        Harness.Test("kbd, mark, sub and sup parse into native inlines", () =>
        {
            Inline[] kbd = Inlines("Press <kbd>Ctrl</kbd> now");
            Harness.True(kbd.OfType<KbdInline>().Any(k => k.Text == "Ctrl"), "kbd inline");

            Inline[] mark = Inlines("A <mark>highlighted</mark> word");
            StyledInline marked = mark.OfType<StyledInline>().Single();
            Harness.Equal(InlineStyle.Mark, marked.Style, "mark style");

            Inline[] sub = Inlines("H<sub>2</sub>O");
            Harness.Equal(InlineStyle.Subscript, sub.OfType<StyledInline>().Single().Style, "subscript");

            Inline[] sup = Inlines("x<sup>2</sup>");
            Harness.Equal(InlineStyle.Superscript, sup.OfType<StyledInline>().Single().Style, "superscript");
        });

        Harness.Test("br becomes a hard line break", () =>
        {
            Inline[] inlines = Inlines("one<br>two<br/>three");
            Harness.Equal(2, inlines.OfType<LineBreakInline>().Count(), "two breaks");
            Harness.True(inlines.OfType<LineBreakInline>().All(b => b.Hard), "hard breaks");
        });

        Harness.Test("details and summary become a native block with parsed children", () =>
        {
            const string markdown = """
                <details>
                <summary>More **info**</summary>

                Body paragraph with *emphasis*.

                - item
                </details>
                """;
            MarkdownDocument document = new MarkdownParser().Parse(markdown);
            DetailsBlock details = document.Blocks.OfType<DetailsBlock>().Single();
            Harness.Equal("More info", InlineParser.PlainText(details.Summary), "summary text");
            Harness.True(details.Children.OfType<ParagraphBlock>().Any(), "paragraph child");
            Harness.True(details.Children.OfType<ListBlock>().Any(), "list child");
            Harness.False(document.Blocks.OfType<HtmlBlock>().Any(), "not left as raw html");
        });

        Harness.Test("details renders as a native card and is selectable", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse("<details><summary>Summary line</summary>\n\nBody text here.\n</details>\n");
            using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetDocument(document);
            DocumentLayout layout = renderer.EnsureLayout(700f)!;
            DetailsVisual visual = layout.Blocks.OfType<DetailsVisual>().Single();
            Harness.True(visual.Height > 30f, $"height {visual.Height}");
            TextSelectionMap map = TextSelectionMap.Build(layout);
            Harness.Contains(map.Text, "Summary line", "summary in selection map");
            Harness.Contains(map.Text, "Body text here.", "body in selection map");
        });

        Harness.Test("inline HTML export keeps the safe tags", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse("Press <kbd>Enter</kbd> and see <mark>this</mark>.\n");
            string html = HtmlExporter.ToHtml(document);
            Harness.Contains(html, "<kbd>Enter</kbd>", "kbd html");
            Harness.Contains(html, "<mark>this</mark>", "mark html");
            string text = InlineParser.PlainText(document.Blocks.OfType<ParagraphBlock>().First().Inlines);
            Harness.Contains(text, "Enter", "plain text keeps key label");
        });

        Harness.Test("unknown raw HTML is still not executed", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse("<div onclick=\"x\">danger</div>\n");
            Harness.True(document.Blocks.OfType<HtmlBlock>().Any(), "raw html stays a source card");
        });
    }


    private static Inline[] Inlines(string markdown)
    {
        MarkdownDocument document = new MarkdownParser().Parse(markdown);
        return document.Blocks.OfType<ParagraphBlock>().First().Inlines;
    }
}
