using MdViewer.Core.Diagrams;
using MdViewer.Core.Markdown;
using MdViewer.Render;
using MdViewer.Render.Layout;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>W07: LRU diagram cache, viewport culling and the 120 KB render benchmark.</summary>
public static class RenderCacheTests
{
    public static void Run()
    {
        Harness.Suite("render cache & lazy paint");

        Harness.Test("diagram model cache reuses models and evicts least recently used", () =>
        {
            var cache = new DiagramModelCache(2);
            const string a = "graph TD\n A --> B";
            const string b = "graph TD\n C --> D";
            const string c = "graph TD\n E --> F";
            Harness.True(cache.TryParse(a, out MermaidDiagram? first, out _), "a parsed");
            Harness.True(cache.TryParse(b, out _, out _), "b parsed");
            Harness.Equal(2, cache.Count, "capacity reached");
            Harness.True(cache.TryParse(a, out MermaidDiagram? again, out _), "a hit");
            Harness.True(ReferenceEquals(first, again), "same model instance");
            Harness.Equal(1L, cache.Hits, "one hit");
            Harness.True(cache.TryParse(c, out _, out _), "c parsed");
            Harness.Equal(2, cache.Count, "still bounded");
            long missesBefore = cache.Misses;
            long hitsBefore = cache.Hits;
            cache.TryParse(a, out _, out _);
            Harness.Equal(hitsBefore + 1, cache.Hits, "a kept");
            cache.TryParse(b, out _, out _);
            Harness.Equal(missesBefore + 1, cache.Misses, "b was evicted (LRU)");
        });

        Harness.Test("layout engine reuses cached diagram models across layouts", () =>
        {
            const string source = "graph TD\n A[One] --> B[Two]";
            var document = new MarkdownParser().Parse("```mermaid\n" + source + "\n```");
            using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetDocument(document);
            renderer.EnsureLayout(700f);
            long hits = MermaidDiagrams.Cache.Hits;
            renderer.Invalidate();
            renderer.EnsureLayout(700f);
            Harness.True(MermaidDiagrams.Cache.Hits > hits, "cache hit on re-layout");
        });

        Harness.Test("paint visits only blocks intersecting the viewport", () =>
        {
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < 120; i++)
            {
                text.Append("Paragraph ").Append(i).Append(" with enough text to take a line or two.\n\n");
            }

            var document = new MarkdownParser().Parse(text.ToString());
            using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetDocument(document);
            DocumentLayout layout = renderer.EnsureLayout(700f)!;
            Harness.True(layout.Blocks.Count >= 100, $"blocks {layout.Blocks.Count}");
            using var bitmap = renderer.RenderToBitmap(700f, maxHeight: 200);
            Harness.True(renderer.LastPaintedBlocks > 0, "painted something");
            Harness.True(renderer.LastPaintedBlocks < layout.Blocks.Count / 4, $"culled: {renderer.LastPaintedBlocks} of {layout.Blocks.Count}");
        });

        Harness.Test("120 KB document lays out with a median under one second", () =>
        {
            string section = string.Concat(Enumerable.Repeat(
                "## Section\n\nA paragraph with **bold**, *italic*, `code`, and a [link](https://example.com/page).\n\n- item one\n- item two\n\n| A | B |\n|---|---|\n| 1 | 2 |\n\n",
                12));
            var sb = new System.Text.StringBuilder(section.Length * 8);
            while (sb.Length < 120 * 1024)
            {
                sb.Append(section);
            }

            string markdown = sb.ToString();
            Harness.True(markdown.Length >= 120 * 1024, "size");
            var times = new List<double>();
            for (int i = 0; i < 3; i++)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                MarkdownDocument document = new MarkdownParser().Parse(markdown);
                using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
                renderer.SetDocument(document);
                DocumentLayout layout = renderer.EnsureLayout(760f)!;
                sw.Stop();
                Harness.True(layout.Blocks.Count > 0, "layout produced blocks");
                times.Add(sw.Elapsed.TotalMilliseconds);
            }

            times.Sort();
            double median = times[1];
            Harness.True(median < 1000.0, $"median {median:0} ms (runs {times[0]:0}/{times[1]:0}/{times[2]:0})");
        });
    }
}
