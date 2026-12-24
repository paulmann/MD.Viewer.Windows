using MdViewer.Core.Markdown;
using MdViewer.Render;

namespace MdViewer.Tests;

/// <summary>Standalone HTML export with formulas and diagrams rendered to images.</summary>
public static class HtmlRenderExportTests
{
    public static void Run()
    {
        Harness.Suite("html rendered export");

        Harness.Test("inline math, display math and mermaid become embedded images", () =>
        {
            const string markdown = """
                # Formula

                Inline $a^2 + b^2 = c^2$ text.

                $$E = mc^2$$

                ```mermaid
                graph TD
                    A[Start] --> B[End]
                ```
                """;
            MarkdownDocument document = new MarkdownParser().Parse(markdown);
            string html = RenderedHtmlExporter.ToHtml(document);

            Harness.Contains(html, "data:image/png;base64,", "png data uri embedded");
            Harness.Contains(html, "class=\"math-inline-img\"", "inline math image");
            Harness.Contains(html, "class=\"md-rendered\"", "block images");
            Harness.Contains(html, "alt=\"E = mc^2\"", "alt text keeps the TeX source");
            Harness.NotContains(html, "<pre class=\"mermaid-src\">", "supported diagram is not left as source");
            Harness.NotContains(html, "<span class=\"math-inline\">", "inline math is not left as TeX text");
        });

        Harness.Test("unsupported mermaid still exports its source card", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse("```mermaid\nquantumChart\n  A -> B\n```");
            string html = RenderedHtmlExporter.ToHtml(document);
            Harness.Contains(html, "<pre class=\"mermaid-src\">", "source card kept");
            Harness.NotContains(html, "<img class=\"md-rendered\"", "no fake image");
        });

        Harness.Test("plain HtmlExporter keeps the TeX source when no images are supplied", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse("$$x^2$$");
            string html = HtmlExporter.ToHtml(document);
            Harness.Contains(html, "class=\"math\"", "math block");
            Harness.Contains(html, "x^2", "TeX source preserved");
        });

        Harness.Test("rendered fragment carries images without the page wrapper", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse("Text $x$.");
            string fragment = RenderedHtmlExporter.ToHtmlFragment(document);
            Harness.Contains(fragment, "math-inline-img", "image in fragment");
            Harness.NotContains(fragment, "<!DOCTYPE html>", "no document wrapper");
        });
    }
}
