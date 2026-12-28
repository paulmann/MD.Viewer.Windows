using System.Diagnostics;
using System.Text;
using MdViewer.Core.Diagrams;
using MdViewer.Core.Formulas;
using MdViewer.Core.Markdown;
using MdViewer.Render;
using MdViewer.Render.Formulas;
using MdViewer.Render.Text;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>
/// П.16: CommonMark delimiter stack for emphasis, HTML5 entities, multi-line setext
/// headings, plus deterministic fuzzing of the parser/TeX/Mermaid and a size benchmark.
/// </summary>
public static class ParserRobustnessTests
{
    public static void Run()
    {
        Harness.Suite("parser: CommonMark emphasis");

        Harness.Test("intraword underscores stay literal", () =>
        {
            Inline[] inlines = ParagraphInlines("foo_bar_baz");
            Harness.Equal(1, inlines.Length, "one text node");
            Harness.True(inlines[0] is TextInline { Text: "foo_bar_baz" }, "literal underscores");
            Harness.Equal("foo__bar__baz", AstDump.Inline(ParagraphInlines("foo__bar__baz")), "double underscores literal");
        });

        Harness.Test("intraword asterisks still emphasise", () =>
        {
            Inline[] inlines = ParagraphInlines("foo*bar*baz");
            Harness.Equal(3, inlines.Length, "three nodes");
            Harness.True(inlines[0] is TextInline { Text: "foo" }, "prefix");
            Harness.True(
                inlines[1] is StyledInline { Style: InlineStyle.Emphasis } emphasis
                    && emphasis.Children is [TextInline { Text: "bar" }],
                "emphasis");
            Harness.True(inlines[2] is TextInline { Text: "baz" }, "suffix");
        });

        Harness.Test("leading/trailing underscores only match at word boundaries", () =>
        {
            Inline[] inlines = ParagraphInlines("_foo_bar_baz_");
            Harness.Equal(1, inlines.Length, "single styled node");
            var styled = (StyledInline)inlines[0];
            Harness.Equal(InlineStyle.Emphasis, styled.Style, "emphasis");
            Harness.Equal("foo_bar_baz", AstDump.Inline(styled.Children), "inner underscores kept");
        });

        Harness.Test("rule of three resolves *foo**bar**baz*", () =>
        {
            Inline[] inlines = ParagraphInlines("*foo**bar**baz*");
            Harness.Equal(1, inlines.Length, "one emphasis node");
            var emphasis = (StyledInline)inlines[0];
            Harness.Equal(InlineStyle.Emphasis, emphasis.Style, "outer emphasis");
            Harness.Equal(3, emphasis.Children.Length, "three children");
            Harness.True(emphasis.Children[1] is StyledInline { Style: InlineStyle.Strong }, "inner strong");
            Harness.Equal("*foo**bar**baz*", AstDump.Inline(inlines), "round-trip");
        });

        Harness.Test("triple emphasis splits into strong then emphasis", () =>
        {
            Harness.Equal("***foo** bar*", AstDump.Inline(ParagraphInlines("***foo** bar*")), "***foo** bar*");
            Harness.Equal("*foo **bar***", AstDump.Inline(ParagraphInlines("*foo **bar***")), "*foo **bar***");

            Inline[] first = ParagraphInlines("***foo** bar*");
            var outer = (StyledInline)first[0];
            Harness.Equal(InlineStyle.Emphasis, outer.Style, "outer is emphasis");
            Harness.True(outer.Children[0] is StyledInline { Style: InlineStyle.Strong }, "inner is strong");
            Harness.Equal(" bar", ((TextInline)outer.Children[1]).Text, "trailing text");
        });

        Harness.Test("foo***bar***baz nests strong inside emphasis", () =>
        {
            Inline[] inlines = ParagraphInlines("foo***bar***baz");
            Harness.Equal(3, inlines.Length, "three nodes");
            var emphasis = (StyledInline)inlines[1];
            Harness.Equal(InlineStyle.Emphasis, emphasis.Style, "emphasis");
            Harness.True(emphasis.Children is [StyledInline { Style: InlineStyle.Strong }], "strong inside");
            Harness.Equal("foo***bar***baz", AstDump.Inline(inlines), "round-trip");
        });

        Harness.Test("nested emphasis around punctuation", () =>
        {
            Inline[] inlines = ParagraphInlines("*(*foo*)*");
            Harness.Equal(1, inlines.Length, "one node");
            var outer = (StyledInline)inlines[0];
            Harness.Equal(InlineStyle.Emphasis, outer.Style, "outer");
            Harness.Equal("(", ((TextInline)outer.Children[0]).Text, "open paren");
            Harness.True(outer.Children[1] is StyledInline { Style: InlineStyle.Emphasis }, "inner emphasis");
            Harness.Equal(")", ((TextInline)outer.Children[2]).Text, "close paren");
        });

        Harness.Test("partial closer consumes what it can", () =>
        {
            Inline[] inlines = ParagraphInlines("**foo*");
            Harness.Equal(2, inlines.Length, "literal star plus emphasis");
            Harness.Equal("*", ((TextInline)inlines[0]).Text, "leftover opener");
            Harness.True(inlines[1] is StyledInline { Style: InlineStyle.Emphasis }, "emphasis");
            Harness.Equal("**foo*", AstDump.Inline(inlines), "round-trip");
        });

        Harness.Test("spaces and unclosed runs stay literal", () =>
        {
            Harness.Equal("a * b * c", AstDump.Inline(ParagraphInlines("a * b * c")), "spaced single");
            Harness.Equal("** foo**", AstDump.Inline(ParagraphInlines("** foo**")), "opener followed by space");
            Harness.Equal("*foo", AstDump.Inline(ParagraphInlines("*foo")), "unclosed");
            Harness.Equal("~~gone~~", AstDump.Inline(ParagraphInlines("~~gone~~")), "strikethrough still works");
            Harness.Equal("==hi==", AstDump.Inline(ParagraphInlines("==hi==")), "mark still works");
        });

        Harness.Suite("parser: HTML5 entities");

        Harness.Test("named HTML5 entities decode", () =>
        {
            Harness.Equal("… — ½ Œ Α ≠ ⇌", Entities.Decode("&hellip; &mdash; &frac12; &OElig; &Alpha; &ne; &rightleftharpoons;"), "named");
            Harness.Equal("→ ⋯ ■", Entities.Decode("&rarr; &cdots; &blacksquare;"), "arrows and dots");
        });

        Harness.Test("numeric entities follow HTML5 rules", () =>
        {
            Harness.Equal("\uFFFD \uFFFD \uFFFD A 😀", Entities.Decode("&#0; &#xD800; &#x110000; &#65; &#x1F600;"), "numeric");
            Harness.Equal("&#;", Entities.Decode("&#;"), "empty number stays verbatim");
        });

        Harness.Test("unknown and unterminated entities stay verbatim", () =>
        {
            Harness.Equal("&notanentity; &amp", Entities.Decode("&notanentity; &amp"), "verbatim");
            Harness.Equal("5 < 6 ≠ 7", AstDump.Inline(ParagraphInlines("5 &lt; 6 &ne; 7")), "decoded in markdown text");
            Inline[] code = ParagraphInlines("`&amp;`");
            Harness.True(code is [CodeInline { Text: "&amp;" }], "code spans are not decoded");
        });

        Harness.Suite("parser: setext headings");

        Harness.Test("setext underline ignores text length", () =>
        {
            Harness.Equal("h1 #title: Title", Dump("Title\n===================="), "long underline");
            Harness.Equal("h2 #subtitle: Subtitle", Dump("Subtitle\n----------------"), "long dash underline");
            Harness.Equal("h1 #title: Title", Dump("Title\n   ==="), "indented underline");
        });

        Harness.Test("setext heading spans several lines", () =>
        {
            MarkdownDocument document = Parse("First line\nsecond line\n---\n");
            Harness.Equal(1, document.Blocks.Length, "one block");
            var heading = (HeadingBlock)document.Blocks[0];
            Harness.Equal(2, heading.Level, "level two");
            Harness.Equal("First line second line", heading.Text, "multi-line text");
        });

        Harness.Test("dashes with spaces stay a thematic break", () =>
        {
            MarkdownDocument document = Parse("Title\n- - -\n");
            Harness.Equal(2, document.Blocks.Length, "paragraph + rule");
            Harness.True(document.Blocks[0] is ParagraphBlock, "paragraph first");
            Harness.True(document.Blocks[1] is ThematicBreakBlock, "rule second");
            Harness.Equal("hr", Dump("---"), "bare rule");
        });

        Harness.Suite("parser: fuzzing");

        Harness.Test("random markdown never throws in parse and export", () =>
        {
            string[] tokens = BuildMarkdownTokens();
            var random = new Random(20260419);
            for (int run = 0; run < 300; run++)
            {
                string source = RandomText(random, tokens, 6 + random.Next(48));
                MarkdownDocument document = Parse(source);
                _ = HtmlExporter.ToHtml(document, "fuzz");
                _ = PlainTextExporter.ToText(document);
                MarkdownDocument alternate = Parse(source, new MarkdownOptions
                {
                    DoubleLineBreaks = false,
                    SmartPunctuation = true,
                    Footnotes = true,
                    Tables = true,
                    Math = true,
                    Mermaid = true,
                });
                Harness.True(true, "parsed");
            }
        });

        Harness.Test("random markdown lays out without throwing", () =>
        {
            string[] tokens = BuildMarkdownTokens();
            var random = new Random(424242);
            using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            for (int run = 0; run < 30; run++)
            {
                string source = RandomText(random, tokens, 6 + random.Next(30));
                renderer.SetDocument(Parse(source));
                Harness.True(renderer.EnsureLayout(640f) is not null, $"layout {run}");
            }
        });

        Harness.Test("random TeX never throws in parser or typesetter", () =>
        {
            string[] tokens = BuildTexTokens();
            var random = new Random(777);
            var fonts = new FontBook(1f);
            var layout = new MathLayout(fonts, ThemeCatalog.Light.Colors.Text);
            for (int run = 0; run < 400; run++)
            {
                string tex = RandomText(random, tokens, 1 + random.Next(24));
                MathLines lines = MathParser.Parse(tex, display: run % 3 == 0);
                if (run < 80)
                {
                    MathBox box = layout.Build(lines, 20f, display: run % 3 == 0);
                    Harness.True(box.Width >= 0, "typeset box");
                }
            }

            fonts.Dispose();
        });

        Harness.Test("random Mermaid and diagram adapter input never throws", () =>
        {
            string[] tokens = BuildMermaidTokens();
            var random = new Random(31337);
            string[] languages = ["dot", "graphviz", "d2", "plantuml", "puml"];
            for (int run = 0; run < 300; run++)
            {
                string source = RandomText(random, tokens, 1 + random.Next(24));
                MermaidDiagrams.TryParse(source, out _, out _);
                string language = languages[run % languages.Length];
                if (DiagramAdapters.TryConvert(language, source, out string converted, out _))
                {
                    Harness.True(converted.Length > 0, "converted text");
                    MermaidDiagrams.TryParse(converted, out _, out _);
                }
            }
        });

        Harness.Suite("parser: benchmark");

        Harness.Test("large document: parse, layout and HTML export stay within budget", () =>
        {
            string markdown = BuildBenchmarkDocument(sections: 400);
            var stopwatch = Stopwatch.StartNew();
            MarkdownDocument document = new MarkdownParser().Parse(markdown);
            stopwatch.Stop();
            long parseMs = stopwatch.ElapsedMilliseconds;

            using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetDocument(document);
            stopwatch.Restart();
            Harness.True(renderer.EnsureLayout(760f) is not null, "layout produced");
            stopwatch.Stop();
            long layoutMs = stopwatch.ElapsedMilliseconds;

            stopwatch.Restart();
            string html = HtmlExporter.ToHtml(document, "benchmark");
            stopwatch.Stop();
            long htmlMs = stopwatch.ElapsedMilliseconds;

            if (Harness.Verbose)
            {
                Console.WriteLine($"    {markdown.Length / 1024} KB: parse {parseMs} ms, layout {layoutMs} ms, html {htmlMs} ms");
            }

            Harness.True(document.Blocks.Length >= 400, $"blocks parsed ({document.Blocks.Length})");
            Harness.True(html.Length > markdown.Length, "html produced");
            Harness.True(parseMs < 4000, $"parse took {parseMs} ms");
            Harness.True(layoutMs < 15000, $"layout took {layoutMs} ms");
            Harness.True(htmlMs < 4000, $"html export took {htmlMs} ms");
        });
    }


    private static MarkdownDocument Parse(string markdown, MarkdownOptions? options = null) =>
        new MarkdownParser().Parse(markdown, options);

    private static Inline[] ParagraphInlines(string markdown, MarkdownOptions? options = null) =>
        ((ParagraphBlock)Parse(markdown, options).Blocks[0]).Inlines;

    private static string Dump(string markdown) => AstDump.Blocks(Parse(markdown).Blocks);

    private static string RandomText(Random random, string[] tokens, int count)
    {
        var sb = new StringBuilder(count * 6);
        for (int i = 0; i < count; i++)
        {
            sb.Append(tokens[random.Next(tokens.Length)]);
        }

        return sb.ToString();
    }

    private static string[] BuildMarkdownTokens() =>
    [
        "*", "**", "***", "_", "__", "~", "~~", "=", "==", "^", "`", "``", "[", "]", "(", ")", "![", "<", ">",
        "&amp;", "&#0;", "&bogus;", "\\", "|", "$", "$$", "@", "#", "##", "###", "-", "+", "1.", "---", "***\n",
        "===\n", "```\n", "~~~\n", "    ", "  ", "\t", "\n", "\n\n", "text", "слово", "word ", "foo_bar_baz",
        "http://x.io", "javascript:alert(1)", "<b>", "</b>", "<kbd>", "</kbd>", "<details>", "<summary>", "</details>",
        "<script>", "</script>", "[^1]", "^[note]", "[TOC]", "[ref]: https://e.com", "mermaid\n graph TD\n A-->B\n",
        "$$\n\\frac{a}{b}\n$$", "\u00A0", "😀", "«", "»", ":", "::", ":smile:", "\r\n", "\\*", "&lt;", "&#x1F600;",
    ];

    private static string[] BuildTexTokens() =>
    [
        "\\frac", "{", "}", "\\sqrt", "[", "]", "\\left", "\\right", "(", ")", "^", "_", "x", "1", "+", "-", "=",
        "\\alpha", "\\sum", "\\int", "\\begin{matrix}", "\\end{matrix}", "&", "\\\\", "\\text", "\\mathbb", "\\unknown",
        "$", "\\(", "\\[", "\\,", "\\!", "\\;", " ", "\n", "∫", "α", "\\overline", "\\hat", "\\vec", "\\binom",
    ];

    private static string[] BuildMermaidTokens() =>
    [
        "graph TD\n", "flowchart LR\n", "sequenceDiagram\n", "classDiagram\n", "erDiagram\n", "pie\n", "gantt\n",
        "journey\n", "mindmap\n", "timeline\n", "quadrantChart\n", "xychart-beta\n", "block-beta\n", "gitGraph\n",
        "A", "B", "C", " ", "-->", "---", "->>", "-->>", ":", "|x|", "[", "]", "(", ")", "{", "}", "\"", "'", "\n",
        "subgraph", "end", "participant", "class", "state", "note", "loop", "alt", "else", "%%", ";", "`",
        "digraph G {", "a -> b", "a [label=\"x\"]", "d2: ", "shape: circle", "a -> b: label", "@startuml", "@enduml",
    ];

    private static string BuildBenchmarkDocument(int sections)
    {
        var sb = new StringBuilder(sections * 900);
        sb.AppendLine("# Benchmark document");
        sb.AppendLine();
        for (int i = 0; i < sections; i++)
        {
            sb.Append("## Section ").Append(i).AppendLine(": *emphasis* and **strong** text");
            sb.AppendLine();
            sb.AppendLine("A paragraph with a [link](https://example.com/page), `inline code`, 5 &lt; 6 and a footnote[^1].");
            sb.AppendLine("Second line of the paragraph with words that wrap across the reading column so the shaper does real work.");
            sb.AppendLine();
            sb.AppendLine("- item one with **bold**");
            sb.AppendLine("- item two with `code`");
            sb.AppendLine("- item three");
            sb.AppendLine();
            sb.AppendLine("```csharp");
            sb.AppendLine("public static int Add(int a, int b) => a + b; // row " + i);
            sb.AppendLine("```");
            sb.AppendLine();
            sb.AppendLine("| Name | Value |");
            sb.AppendLine("| --- | ---: |");
            sb.AppendLine("| alpha | " + i + " |");
            sb.AppendLine("| beta | " + (i * 2) + " |");
            sb.AppendLine();
            sb.AppendLine("> A quote line mentioning $x^2 + y^2 = z^2$ inline math.");
            sb.AppendLine();
        }

        sb.AppendLine("[^1]: Footnote text.");
        return sb.ToString();
    }
}
