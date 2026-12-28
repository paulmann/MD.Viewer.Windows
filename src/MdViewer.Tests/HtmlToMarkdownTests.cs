using MdViewer.App;
using MdViewer.Core.Markdown;

namespace MdViewer.Tests;

/// <summary>W04: HTML/CF_HTML to Markdown conversion on paste.</summary>
public static class HtmlToMarkdownTests
{
    public static void Run()
    {
        Harness.Suite("html to markdown");

        Harness.Test("headings, paragraphs, emphasis and links convert", () =>
        {
            string markdown = HtmlToMarkdown.Convert(
                "<h1>Title</h1><p>Hello <strong>bold</strong> and <em>italic</em>.</p>" +
                "<p>See <a href=\"https://example.com/a\">the site</a>.</p>");
            Harness.Contains(markdown, "# Title", "heading");
            Harness.Contains(markdown, "**bold**", "strong");
            Harness.Contains(markdown, "*italic*", "emphasis");
            Harness.Contains(markdown, "[the site](https://example.com/a)", "link");
        });

        Harness.Test("lists, code blocks and images convert", () =>
        {
            string markdown = HtmlToMarkdown.Convert(
                "<ul><li>one</li><li>two</li></ul><ol><li>first</li><li>second</li></ol>" +
                "<pre><code>var x = 1;</code></pre><p><img src=\"pic.png\" alt=\"Pic\"></p>");
            Harness.Contains(markdown, "- one", "bullet one");
            Harness.Contains(markdown, "- two", "bullet two");
            Harness.Contains(markdown, "1. first", "ordered one");
            Harness.Contains(markdown, "2. second", "ordered two");
            Harness.Contains(markdown, "```", "code fence");
            Harness.Contains(markdown, "var x = 1;", "code body");
            Harness.Contains(markdown, "![Pic](pic.png)", "image");
        });

        Harness.Test("script, style and head content is dropped", () =>
        {
            string markdown = HtmlToMarkdown.Convert(
                "<html><head><title>Secret</title><style>body{color:red}</style></head>" +
                "<body><p>Visible</p><script>alert('x')</script><style>.x{}</style></body></html>");
            Harness.Contains(markdown, "Visible", "visible text kept");
            Harness.NotContains(markdown, "alert", "script dropped");
            Harness.NotContains(markdown, "color:red", "style dropped");
            Harness.NotContains(markdown, "Secret", "head dropped");
            Harness.NotContains(markdown, "<script", "no script tag");
        });

        Harness.Test("unsafe URLs and event handlers never survive", () =>
        {
            string markdown = HtmlToMarkdown.Convert(
                "<p><a href=\"javascript:alert(1)\">bad</a> <a href=\"https://ok.example/x\">good</a></p>" +
                "<img src=\"javascript:alert(1)\" alt=\"x\" onerror=\"alert(2)\">");
            Harness.NotContains(markdown, "javascript:", "javascript scheme removed");
            Harness.NotContains(markdown, "onerror", "event attributes not copied");
            Harness.Contains(markdown, "https://ok.example/x", "safe link kept");
            Harness.Contains(markdown, "bad", "link text kept");
        });

        Harness.Test("limits bound input, nodes and output", () =>
        {
            string huge = new string('a', HtmlToMarkdown.MaxInputChars + 50_000);
            string result = HtmlToMarkdown.Convert(huge);
            Harness.True(result.Length <= HtmlToMarkdown.MaxOutputChars, "output bounded");

            string many = string.Concat(Enumerable.Repeat("<p>x</p>", 20_000));
            string nodes = HtmlToMarkdown.Convert(many);
            Harness.True(nodes.Length < many.Length, "node limit stops early");
            Harness.True(nodes.Length <= HtmlToMarkdown.MaxOutputChars, "nodes output bounded");
        });

        Harness.Test("CF_HTML payload is parsed into the fragment and converted", () =>
        {
            string cfHtml = CfHtml.FromFragment("<h2>Clip</h2><p>Body <b>text</b></p>");
            using var editor = new MarkdownEditor();
            Harness.True(editor.PasteHtml(cfHtml), "pasted");
            Harness.Contains(editor.Text, "## Clip", "fragment heading");
            Harness.Contains(editor.Text, "**text**", "fragment bold");
            Harness.NotContains(editor.Text, "Version:", "header not pasted");
        });

        Harness.Test("empty or read-only paste is refused", () =>
        {
            using var editor = new MarkdownEditor();
            Harness.False(editor.PasteHtml(string.Empty), "empty");
            Harness.False(editor.PasteHtml(null), "null");
            editor.IsReadOnly = true;
            Harness.False(editor.PasteHtml("<p>text</p>"), "read-only");
            Harness.Equal(string.Empty, editor.Text, "text untouched");
        });

        Harness.Test("safe URL filter rejects disguised schemes and UNC targets (MDV-015)", () =>
        {
            Harness.False(HtmlToMarkdown.IsSafeUrl("java\\script:x"), "backslash scheme");
            Harness.False(HtmlToMarkdown.IsSafeUrl("java\tscript:alert(1)"), "tab-hidden scheme");
            Harness.False(HtmlToMarkdown.IsSafeUrl("java\nscript:alert(1)"), "lf-hidden scheme");
            Harness.False(HtmlToMarkdown.IsSafeUrl("java\rscript:alert(1)"), "cr-hidden scheme");
            Harness.False(HtmlToMarkdown.IsSafeUrl("java script:alert(1)"), "space in scheme");
            Harness.False(HtmlToMarkdown.IsSafeUrl("\\\\server\\share\\file.md"), "UNC backslash target");
            Harness.False(HtmlToMarkdown.IsSafeUrl("/\\server/share"), "mixed-slash target");
            Harness.False(HtmlToMarkdown.IsSafeUrl("C:\\Windows\\win.ini"), "drive-letter path");
            Harness.False(HtmlToMarkdown.IsSafeUrl("//evil.test/x"), "protocol-relative target");
            Harness.False(HtmlToMarkdown.IsSafeUrl("javascript:alert(1)"), "javascript scheme");
            Harness.False(HtmlToMarkdown.IsSafeUrl("data:text/html,<script>"), "data scheme");
            Harness.False(HtmlToMarkdown.IsSafeUrl(string.Empty), "empty");
            Harness.True(HtmlToMarkdown.IsSafeUrl("https://example.com/a:b"), "https with colon in path");
            Harness.True(HtmlToMarkdown.IsSafeUrl("mailto:user@example.com"), "mailto");
            Harness.True(HtmlToMarkdown.IsSafeUrl("ftp://host/file"), "ftp");
            Harness.True(HtmlToMarkdown.IsSafeUrl("relative/path.md"), "relative path");
            Harness.True(HtmlToMarkdown.IsSafeUrl("search?q=a:b"), "colon in query");
            Harness.True(HtmlToMarkdown.IsSafeUrl("docs/page.md#sec:1"), "colon in fragment");
            Harness.True(HtmlToMarkdown.IsSafeUrl("#anchor"), "fragment");
            Harness.True(HtmlToMarkdown.IsSafeUrl("pic.png"), "image name");

            string markdown = HtmlToMarkdown.Convert("<p><a href=\"java\\script:x\">bad</a></p>");
            Harness.NotContains(markdown, "java\\script:x", "disguised scheme not pasted");
            Harness.Contains(markdown, "bad", "link label kept");

            // The paste pipeline must enforce the same policy, not only SanitizeUrl.
            string uncLinks = HtmlToMarkdown.Convert(
                "<p><a href=\"\\\\server\\share\\doc.md\">share</a> <a href=\"//evil.test/x\">proto</a> " +
                "<a href=\"/\\server/share\">mixed</a> <a href=\"https://ok.example/y\">good</a></p>");
            Harness.NotContains(uncLinks, "\\\\server\\share", "UNC link dropped");
            Harness.NotContains(uncLinks, "evil.test", "protocol-relative link dropped");
            Harness.NotContains(uncLinks, "/\\server", "mixed-slash link dropped");
            Harness.Contains(uncLinks, "https://ok.example/y", "safe link kept");
            Harness.Contains(uncLinks, "share", "link labels kept");

            string images = HtmlToMarkdown.Convert(
                "<p><img src=\"\\\\server\\share\\pic.png\" alt=\"unc\"> " +
                "<img src=\"//evil.test/i.png\" alt=\"proto\"> " +
                "<img src=\"docs/pic.png\" alt=\"rel\"> " +
                "<img src=\"data:image/png;base64,AAAA\" alt=\"dot\"></p>");
            Harness.NotContains(images, "server", "UNC image dropped");
            Harness.NotContains(images, "evil.test", "protocol-relative image dropped");
            Harness.Contains(images, "![rel](docs/pic.png)", "relative image kept");
            Harness.Contains(images, "![dot](data:image/png;base64,AAAA)", "data-URI image kept");
        });
    }
}
