using MdViewer.App;
using MdViewer.Core.Markdown;

namespace MdViewer.Tests;

/// <summary>W09: repro tests for confirmed defects found in the 1.7.0 code.</summary>
public static class AuditRound2Tests
{
    public static void Run()
    {
        Harness.Suite("audit round 2");

        Harness.Test("BUG-01: heading numbering skips leading zero levels", () =>
        {
            var options = new MarkdownOptions { HeadingNumbering = true };
            MarkdownDocument deep = new MarkdownParser().Parse("### Deep\n", options);
            Harness.Equal("1", deep.Outline[0].Number ?? string.Empty, "first heading is level 3");

            MarkdownDocument mixed = new MarkdownParser().Parse("# Alpha\n\n### Deep\n", options);
            Harness.Equal("1", mixed.Outline[0].Number ?? string.Empty, "top heading");
            Harness.Equal("1.0.1", mixed.Outline[1].Number ?? string.Empty, "skipped level keeps its place after the first component");

            MarkdownDocument normal = new MarkdownParser().Parse("# One\n\n## Two\n\n## Three\n\n### Deep\n", options);
            Harness.Equal("1, 1.1, 1.2, 1.2.1", string.Join(", ", normal.Outline.Select(h => h.Number)), "standard numbering unchanged");
        });

        Harness.Test("BUG-02: clipboard text writer retries under contention", () =>
        {
            const string text = "# Clipboard retry\n\nBody";
            ClipboardSupport.SetTextWithRetry(text);
            Harness.Equal(text, ReadClipboardText(text), "text written with retry");
        });
    }


    private static string ReadClipboardText(string expected)
    {
        string value = string.Empty;
        for (int attempt = 0; attempt < 40 && value.Length == 0; attempt++)
        {
            value = System.Windows.Forms.Clipboard.GetText(System.Windows.Forms.TextDataFormat.UnicodeText);
            if (value.Length == 0)
            {
                Thread.Sleep(25);
            }
        }

        return value;
    }
}
