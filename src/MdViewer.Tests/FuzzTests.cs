using System.Diagnostics;
using System.Text;
using MdViewer.Core.Diagrams;
using MdViewer.Core.Markdown;
using MdViewer.Render;
using MdViewer.Render.Layout;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>W14: deterministic fuzz (fixed seed), GDI/memory soak and the 120 KB render benchmark.</summary>
public static class FuzzTests
{
    private const int Seed = 20261224;

    private static readonly string[] Fragments =
    [
        "# Heading", "## Sub", "### Deep", string.Empty, "Paragraph with **bold**, *italic*, `code`, ~~strike~~ and $x^2$.",
        "- item", "1. numbered", "> quote", "```", "```csharp", "    indented", "| A | B |", "|---|---|", "| 1 | 2 |",
        "[link](https://example.com/a)", "![img](pic.png)", "<div>html</div>", "<script>alert(1)</script>",
        "$$\\frac{a}{b}$$", "```mermaid\ngraph TD\n A-->B\n```", "---", "[^1]: footnote", "text [^1]",
        "- [x] done", "term :: definition", "%%comment", "<details><summary>x</summary>y</details>",
        "\t tabbed", "\\* escaped", "😀 emoji :smile:", "a\u0007b", "]]](((", "***", "____", "````",
    ];

    private static readonly string[] DiagramSeeds =
    [
        "graph TD", "sequenceDiagram", "pie", "classDiagram", "gantt", "journey", "erDiagram", "gitGraph",
        "mindmap", "timeline", "quadrantChart", "xychart-beta", "block-beta", "sankey-beta", "radar-beta",
        "treemap-beta", "kanban", "packet-beta", "requirementDiagram", "architecture-beta", "C4Context", "zenuml",
        "unknownThing",
    ];

    public static void Run()
    {
        Harness.Suite("fuzz, soak & benchmark");

        Harness.Test("fuzz: 2000 deterministic Markdown inputs never throw", () =>
        {
            var random = new Random(Seed);
            int parsed = 0;
            for (int i = 0; i < 2000; i++)
            {
                var sb = new StringBuilder();
                int parts = random.Next(1, 12);
                for (int p = 0; p < parts; p++)
                {
                    if (random.Next(4) == 0)
                    {
                        sb.Append((char)random.Next(32, 0x2FFF));
                    }
                    else
                    {
                        sb.Append(Fragments[random.Next(Fragments.Length)]);
                    }

                    sb.Append(random.Next(3) == 0 ? "\n" : "\n\n");
                }

                try
                {
                    MarkdownDocument document = new MarkdownParser().Parse(sb.ToString());
                    _ = document.Blocks.Length;
                    parsed++;
                    if (i % 40 == 0)
                    {
                        using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
                        renderer.SetDocument(document);
                        _ = renderer.EnsureLayout(600f);
                    }
                }
                catch (Exception ex)
                {
                    throw new AssertionException($"markdown fuzz input #{i} threw {ex.GetType().Name}: {ex.Message}\n{sb}");
                }
            }

            Harness.Equal(2000, parsed, "all parsed");
        });

        Harness.Test("fuzz: 300 deterministic diagram inputs never throw", () =>
        {
            var random = new Random(Seed + 1);
            for (int i = 0; i < 300; i++)
            {
                var sb = new StringBuilder(DiagramSeeds[random.Next(DiagramSeeds.Length)]).Append('\n');
                int lines = random.Next(0, 8);
                for (int l = 0; l < lines; l++)
                {
                    sb.Append(random.Next(3) switch
                    {
                        0 => "A --> B\n",
                        1 => "  " + (char)random.Next(33, 126) + " -> x\n",
                        _ => "node[\"Label " + random.Next(100) + "\"] : " + random.Next(100) + "\n",
                    });
                }

                try
                {
                    MermaidDiagrams.TryParse(sb.ToString(), out MermaidDiagram? _, out string? _);
                }
                catch (Exception ex)
                {
                    throw new AssertionException($"diagram fuzz input #{i} threw {ex.GetType().Name}: {ex.Message}");
                }
            }
        });

        Harness.Test("fuzz: 300 junk DOCX payloads fail cleanly as FormatException", () =>
        {
            var random = new Random(Seed + 2);
            int rejected = 0;
            for (int i = 0; i < 300; i++)
            {
                byte[] bytes = new byte[random.Next(0, 512)];
                random.NextBytes(bytes);
                try
                {
                    _ = DocxImporter.FromDocx(bytes);
                }
                catch (FormatException)
                {
                    rejected++;
                }
                catch (Exception ex)
                {
                    throw new AssertionException($"junk DOCX #{i} threw {ex.GetType().Name} instead of FormatException: {ex.Message}");
                }
            }

            Harness.True(rejected > 280, $"rejected {rejected} of 300");
        });

        Harness.Test("soak: repeated layout/render/dispose keeps memory bounded", () =>
        {
            string markdown = "# Soak\n\nA paragraph with **bold** and a [link](https://example.com).\n\n- one\n- two\n\n| A | B |\n|---|---|\n| 1 | 2 |\n";
            MarkdownDocument document = new MarkdownParser().Parse(markdown);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            long before = GC.GetTotalMemory(true);
            for (int i = 0; i < 60; i++)
            {
                using var renderer = new MarkdownRenderer(i % 2 == 0 ? ThemeCatalog.Light : ThemeCatalog.Dark, 1f);
                renderer.SetDocument(document);
                _ = renderer.EnsureLayout(700f);
                using var bitmap = renderer.RenderToBitmap(700f, maxHeight: 400);
            }

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            long after = GC.GetTotalMemory(true);
            long delta = after - before;
            Harness.True(delta < 80L * 1024 * 1024, $"memory growth {delta / (1024 * 1024)} MB");
        });

        Harness.Test("benchmark: 120 KB render layout median under one second", () =>
        {
            string section = string.Concat(Enumerable.Repeat("## Section\n\nText with **bold**, *italic*, `code` and a [link](https://example.com/).\n\n- a\n- b\n\n", 10));
            var sb = new StringBuilder();
            while (sb.Length < 120 * 1024)
            {
                sb.Append(section);
            }

            string markdown = sb.ToString();
            var times = new List<double>();
            for (int i = 0; i < 3; i++)
            {
                var sw = Stopwatch.StartNew();
                MarkdownDocument document = new MarkdownParser().Parse(markdown);
                using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
                renderer.SetDocument(document);
                _ = renderer.EnsureLayout(780f);
                sw.Stop();
                times.Add(sw.Elapsed.TotalMilliseconds);
            }

            times.Sort();
            Harness.True(times[1] < 1000.0, $"median {times[1]:0} ms");
        });
    }
}
