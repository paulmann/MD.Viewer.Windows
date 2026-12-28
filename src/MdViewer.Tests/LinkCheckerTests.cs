using MdViewer.App;
using MdViewer.Core.Markdown;

namespace MdViewer.Tests;

/// <summary>W12: offline link checker and --check-links exit codes.</summary>
public static class LinkCheckerTests
{
    public static void Run()
    {
        Harness.Suite("link checker");

        string root = Path.Combine(Path.GetTempPath(), "mdview-links-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(root);
            File.WriteAllText(Path.Combine(root, "exists.md"), "# Exists\n");
            string docPath = Path.Combine(root, "doc.md");
            const string source =
                "# Intro\n\n## Details\n\n" +
                "[good anchor](#details) [bad anchor](#missing)\n\n" +
                "[local ok](exists.md) [local missing](absent.md)\n\n" +
                "[web](https://example.invalid/never-opened) ![img](https://example.invalid/pic.png)\n\n" +
                "[unc](\\\\server\\share\\file.md) [dev](CON) [mail](mailto:user@example.invalid)\n";
            File.WriteAllText(docPath, source);
            MarkdownDocument document = new MarkdownParser().Parse(source, MarkdownOptions.Default, docPath);
            LinkCheckReport report = LinkChecker.Check(document, root);

            Harness.Test("anchors are checked against the outline", () =>
            {
                LinkCheckItem good = report.Items.First(i => i.Target == "#details");
                LinkCheckItem bad = report.Items.First(i => i.Target == "#missing");
                Harness.Equal("anchor", good.Kind, "kind");
                Harness.False(good.Broken, "existing anchor ok");
                Harness.True(bad.Broken, "missing anchor broken");
            });

            Harness.Test("local files are checked with File.Exists without opening", () =>
            {
                Harness.False(report.Items.First(i => i.Target == "exists.md").Broken, "existing file");
                Harness.True(report.Items.First(i => i.Target == "absent.md").Broken, "missing file");
                Harness.False(report.Items.Any(i => i.Target.StartsWith('#') && !i.Target.StartsWith("#details") && !i.Target.StartsWith("#missing")), "anchors only");
            });

            Harness.Test("external URLs, UNC and device paths are classified, never opened", () =>
            {
                Harness.Equal("external", report.Items.First(i => i.Target.StartsWith("https://")).Kind, "external kind");
                Harness.Equal("unc", report.Items.First(i => i.Target.Contains("server")).Kind, "unc kind");
                Harness.Equal("device", report.Items.First(i => i.Target == "CON").Kind, "device kind");
                Harness.False(report.Items.First(i => i.Target.Contains("server")).Broken, "unc not broken");
                Harness.False(report.Items.First(i => i.Target == "CON").Broken, "device not broken");
                Harness.True(report.ExternalCount >= 3, "external counted");
            });

            Harness.Test("--check-links returns 0, 1 and 2 with expected codes", () =>
            {
                string clean = Path.Combine(root, "clean.md");
                File.WriteAllText(clean, "# Top\n\n[ok](#top) [web](https://example.invalid)\n");
                Harness.Equal(0, LinkCheckCommand.Run(clean, out string okReport), "clean code");
                Harness.Contains(okReport, "all links ok", "clean report");
                Harness.Equal(1, LinkCheckCommand.Run(docPath, out string brokenReport), "broken code");
                Harness.Contains(brokenReport, "BROKEN", "broken report");
                Harness.Equal(2, LinkCheckCommand.Run(Path.Combine(root, "nope.md"), out _), "missing file code");
                Harness.Equal(2, LinkCheckCommand.Run(null, out _), "no file code");
                Harness.Equal(2, LinkCheckCommand.Run("https://example.invalid/x.md", out _), "url refused offline");
                LaunchOptions options = LaunchOptions.Parse(["doc.md", "--check-links"]);
                Harness.True(options.CheckLinks, "cli flag parsed");
                Harness.Contains(LaunchOptions.HelpText(), "--check-links", "help mentions flag");
            });
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }
        }
    }
}
