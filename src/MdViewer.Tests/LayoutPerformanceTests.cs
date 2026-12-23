using MdViewer.Core.Markdown;
using MdViewer.Render;
using MdViewer.Render.Layout;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>Incremental layout reuse and background layout computation.</summary>
public static class LayoutPerformanceTests
{
    public static void Run()
    {
        Harness.Suite("incremental & background layout");

        Harness.Test("block signatures distinguish styles and match identical content", () =>
        {
            MarkdownDocument a = new MarkdownParser().Parse("Hello **bold** world");
            MarkdownDocument b = new MarkdownParser().Parse("Hello **bold** world");
            MarkdownDocument c = new MarkdownParser().Parse("Hello *bold* world");
            string sa = BlockSignatures.Of(a.Blocks[0]);
            string sb = BlockSignatures.Of(b.Blocks[0]);
            string sc = BlockSignatures.Of(c.Blocks[0]);
            Harness.True(sa.Length > 0, "signature exists");
            Harness.Equal(sa, sb, "identical content");
            Harness.True(sa != sc, "different emphasis changes the signature");
        });

        Harness.Test("unchanged blocks are reused when one paragraph changes", () =>
        {
            string[] paragraphs = Enumerable.Range(0, 12).Select(i => "Paragraph number " + i + " with some words to wrap nicely across the column width.").ToArray();
            MarkdownDocument first = new MarkdownParser().Parse(string.Join("\n\n", paragraphs));
            using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetDocument(first);
            DocumentLayout layout1 = renderer.EnsureLayout(700f)!;

            paragraphs[5] = "Changed paragraph with different words entirely, long enough to keep the layout interesting.";
            MarkdownDocument second = new MarkdownParser().Parse(string.Join("\n\n", paragraphs));
            renderer.SetDocument(second);
            DocumentLayout layout2 = renderer.EnsureLayout(700f)!;

            int reused = 0;
            int fresh = 0;
            for (int i = 0; i < layout2.Blocks.Count; i++)
            {
                if (ReferenceEquals(layout1.Blocks[i], layout2.Blocks[i]))
                {
                    reused++;
                }
                else
                {
                    fresh++;
                }
            }

            Harness.Equal(1, fresh, "only the changed paragraph is laid out again");
            Harness.Equal(11, reused, "unchanged paragraphs are reused");

            // Positions must match a from-scratch layout of the same document.
            using var freshRenderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            freshRenderer.SetDocument(second);
            DocumentLayout expected = freshRenderer.EnsureLayout(700f)!;
            Harness.Equal(expected.Blocks.Count, layout2.Blocks.Count, "same block count");
            for (int i = 0; i < expected.Blocks.Count; i++)
            {
                Harness.True(MathF.Abs(expected.Blocks[i].Top - layout2.Blocks[i].Top) < 0.5f, $"top of block {i}");
                Harness.True(MathF.Abs(expected.Blocks[i].Height - layout2.Blocks[i].Height) < 0.5f, $"height of block {i}");
            }
        });

        Harness.Test("width change discards the reuse cache", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse("# Title\n\nParagraph with enough words to wrap over lines at both widths.\n");
            using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetDocument(document);
            DocumentLayout first = renderer.EnsureLayout(700f)!;
            MarkdownDocument again = new MarkdownParser().Parse("# Title\n\nParagraph with enough words to wrap over lines at both widths.\n");
            renderer.SetDocument(again);
            DocumentLayout second = renderer.EnsureLayout(500f)!;
            Harness.False(ReferenceEquals(first.Blocks[0], second.Blocks[0]), "no reuse across widths");
        });

        Harness.Test("theme change discards the reuse cache", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse("A paragraph.\n");
            using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetDocument(document);
            DocumentLayout first = renderer.EnsureLayout(700f)!;
            renderer.SetTheme(ThemeCatalog.Dark);
            MarkdownDocument again = new MarkdownParser().Parse("A paragraph.\n");
            renderer.SetDocument(again);
            DocumentLayout second = renderer.EnsureLayout(700f)!;
            Harness.False(ReferenceEquals(first.Blocks[0], second.Blocks[0]), "no reuse after theme change");
        });

        Harness.Test("background layout matches the synchronous result and supports cancellation", () =>
        {
            string markdown = string.Join("\n\n", Enumerable.Range(0, 30).Select(i => $"## Section {i}\n\nText {i} with **bold** and `code`."));
            MarkdownDocument document = new MarkdownParser().Parse(markdown);

            using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetDocument(document);
            DocumentLayout sync = renderer.EnsureLayout(700f)!;

            using BackgroundLayoutResult background = BackgroundLayout.Compute(
                document, ThemeCatalog.Light, new RenderSettings(), 700f, 1f, allowRemoteImages: false);
            Harness.Equal(sync.Blocks.Count, background.Layout.Blocks.Count, "same block count");
            Harness.True(MathF.Abs(sync.Height - background.Layout.Height) < 1f, "same height");

            using var cts = new CancellationTokenSource();
            cts.Cancel();
            bool threw = false;
            try
            {
                using BackgroundLayoutResult canceled = BackgroundLayout.Compute(document, ThemeCatalog.Light, new RenderSettings(), 700f, 1f, false, cts.Token);
            }
            catch (OperationCanceledException)
            {
                threw = true;
            }

            Harness.True(threw, "cancellation honoured");
        });

        Harness.Test("adopted layout is returned without recomputation", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse("Adopted paragraph.\n");
            using BackgroundLayoutResult background = BackgroundLayout.Compute(document, ThemeCatalog.Light, new RenderSettings(), 700f, 1f, false);
            using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.AdoptLayout(document, background.Layout, 700f);
            DocumentLayout? ensured = renderer.EnsureLayout(700f);
            Harness.True(ReferenceEquals(background.Layout, ensured), "adopted layout kept");
        });
    }
}
