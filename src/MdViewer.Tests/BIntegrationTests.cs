using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using MdViewer.App;
using MdViewer.Core.Formulas;
using MdViewer.Core.Markdown;
using MdViewer.Core.Text;
using MdViewer.Render;
using MdViewer.Render.Layout;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>Round 2: unique checks from branch B adapted to the A implementation.</summary>
internal static class BIntegrationTests
{
    public static void Run()
    {
        Harness.Suite("round 2: B checks adapted to A");

        Harness.Test("slash triggers after newline and never inside URLs or words", () =>
        {
            Harness.True(SlashCommands.TryMatch("a\n/", 3, out SlashMatch newline) && newline.Start == 2, "after newline");
            Harness.False(SlashCommands.TryMatch("http://x", 5, out _), "slash in URL");
            Harness.False(SlashCommands.TryMatch("a/b", 3, out _), "slash inside word");
            Harness.False(SlashCommands.TryMatch("abc", 3, out _), "no slash");
            Harness.False(SlashCommands.TryMatch(string.Empty, 0, out _), "empty text");
        });

        Harness.Test("every slash command exposes a replacement and a caret inside it", () =>
        {
            Harness.Equal(7, SlashCommands.All.Length, "seven commands");
            foreach (SlashCommand command in SlashCommands.All)
            {
                (string replacement, int caret) = SlashCommands.Build(command);
                Harness.True(replacement.Length > 0, command.Id + " replacement");
                Harness.True(caret >= 0 && caret <= replacement.Length, command.Id + " caret");
            }
        });

        Harness.Test("table slash command clamps oversized dimensions", () =>
        {
            (string huge, _) = SlashCommands.Build(SlashCommands.All.First(c => c.Id == "table"), rows: 9999, cols: 9999);
            string[] lines = huge.Split('\n');
            Harness.Equal(51, lines.Length, "rows clamped to 50");
            Harness.Equal(20, lines[0].Split('|').Length - 2, "columns clamped to 20");
            Harness.Contains(lines[0], "Col 20", "last column present");
        });

        Harness.Test("HTML entities, blank input and URL policy", () =>
        {
            Harness.Equal(string.Empty, HtmlToMarkdown.Convert(null), "null");
            Harness.Equal(string.Empty, HtmlToMarkdown.Convert("   "), "blank");
            Harness.Contains(HtmlToMarkdown.Convert("<p>a &amp; b &lt; c</p>"), "a & b < c", "entities decoded");
            Harness.False(HtmlToMarkdown.IsSafeUrl("javascript:alert(1)"), "javascript unsafe");
            Harness.False(HtmlToMarkdown.IsSafeUrl("//evil.test/x"), "protocol-relative unsafe");
            Harness.True(HtmlToMarkdown.IsSafeUrl("relative/path.md"), "relative allowed");
            Harness.True(HtmlToMarkdown.IsSafeUrl("https://example.com/a"), "https allowed");
            string big = "<p>" + new string('x', HtmlToMarkdown.MaxInputChars + 1000) + "</p>";
            Harness.True(HtmlToMarkdown.Convert(big).Length <= HtmlToMarkdown.MaxInputChars, "bounded output");
        });

        Harness.Test("link policy refuses unsafe URLs and directory escapes", () =>
        {
            Harness.False(LinkPolicy.IsAllowedWebUrl("javascript:alert(1)"), "javascript");
            Harness.False(LinkPolicy.IsAllowedWebUrl("file:///C:/Windows/win.ini"), "file url");
            Harness.False(LinkPolicy.IsAllowedWebUrl("\\\\server\\share\\x"), "unc");
            Harness.True(LinkPolicy.IsAllowedWebUrl("https://example.com/a"), "https");
            Harness.True(PathGuard.IsDevicePath(@"\\.\PhysicalDrive0"), "device path");
            Harness.False(LinkPolicy.IsInsideDirectory(@"C:\docs2\x.md", @"C:\docs"), "prefix escape");
            Harness.True(LinkPolicy.IsInsideDirectory(@"C:\docs\x.md", @"C:\docs"), "inside");
        });

        Harness.Test("completion vocabularies expose emoji and math commands", () =>
        {
            Harness.True(Emoji.Names.Count > 100, $"emoji names {Emoji.Names.Count}");
            Harness.True(MathSymbols.CommandNames.Count > 50, $"math commands {MathSymbols.CommandNames.Count}");
        });

        Harness.Test("default key bindings are non-empty and unique", () =>
        {
            var map = new KeyMap();
            Harness.True(KeyMap.Commands.Length >= 8, $"commands {KeyMap.Commands.Length}");
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (KeyCommand command in KeyMap.Commands)
            {
                string chord = map.ChordFor(command.Id);
                Harness.True(chord.Length > 0, command.Id + " bound");
                Harness.True(seen.Add(chord), "unique " + chord);
            }
        });

        Harness.Test("fuzz: new subsystems survive 2000 mixed inputs", () =>
        {
            var random = new Random(20261224);
            string[] pieces =
            [
                "# h", "## h2", "- item", "> q", "```", "```mermaid\npie\n \"a\" : 1\n```",
                "| a | b |\n|---|---|\n| 1 | 2 |", "$x^2$", "[l](target.md)", "#anchor",
                "<script>alert(1)</script>", "![i](a.png)", ":smile:", "\\alpha", "text /", "/",
                "sankey-beta\nA,B,1", "]((", "](#", ":smi", "C4Context\nPerson(a,\"A\")", "\u0000x",
            ];
            for (int i = 0; i < 2000; i++)
            {
                var sb = new StringBuilder();
                int count = random.Next(1, 8);
                for (int c = 0; c < count; c++)
                {
                    sb.Append(pieces[random.Next(pieces.Length)]).Append(random.Next(3) == 0 ? "\n" : " ");
                }

                string input = sb.ToString();
                MarkdownDocument document = new MarkdownParser().Parse(input);
                _ = document.Blocks.Length;
                _ = HtmlToMarkdown.Convert(input).Length;
                _ = SlashCommands.TryMatch(input, input.Length, out _);
                _ = SlashCommands.Build(SlashCommands.All[i % SlashCommands.All.Length], random.Next(-5, 50), random.Next(-5, 50)).Replacement;
                _ = EditorCompletion.GetState(input, input.Length, null);
                _ = LinkChecker.Check(document, null);
            }

            Harness.True(true, "no exceptions in 2000 fuzz inputs");
        });

        Harness.Test("soak: 100 renderer cycles keep GDI handles bounded", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse("# Head\n\nParagraph with **bold** and `code`.\n\n```mermaid\npie\n \"a\" : 1\n```\n");
            DocumentLayout? layout = null;
            long handlesStart = 0;
            long handlesEnd = 0;
            for (int i = 0; i < 100; i++)
            {
                using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
                renderer.SetDocument(document);
                layout = renderer.EnsureLayout(700f);
                if (i == 10)
                {
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    handlesStart = GetGuiResources(Process.GetCurrentProcess().Handle, 0);
                }
            }

            GC.Collect();
            GC.WaitForPendingFinalizers();
            handlesEnd = GetGuiResources(Process.GetCurrentProcess().Handle, 0);
            Harness.True(layout is not null, "layout produced");
            Harness.True(handlesEnd - handlesStart < 80, $"GDI handles grew by {handlesEnd - handlesStart}");
        });

        Harness.Test("profile aliases and unknown profile diagnostics", () =>
        {
            Harness.Equal("github", MarkdownProfiles.Normalize("gfm"), "gfm alias");
            Harness.Equal("commonmark", MarkdownProfiles.Normalize(" CommonMark "), "trimmed alias");
            Harness.True(MarkdownProfiles.IsKnown("gfm"), "alias known");
            Harness.False(MarkdownProfiles.IsKnown("unknown"), "unknown not known");
            Harness.False(MarkdownProfiles.TryGet("nonexistent", out _, out string? error), "unknown rejected");
            Harness.Contains(error ?? string.Empty, "unknown profile", "reason");
            Harness.True(MarkdownProfiles.TryGet(string.Empty, out MarkdownOptions fallback, out _), "empty accepted");
            Harness.True(fallback.Tables, "empty is full");
            Harness.True(MarkdownProfiles.TryGet("obsidian", out MarkdownOptions obsidian, out _) && obsidian.Math, "known resolved");
        });

        Harness.Test("resolver combines profile with user switches", () =>
        {
            MarkdownOptions common = MarkdownProfiles.Resolve("commonmark", lineBreaks: true, smartPunctuation: true, headingNumbering: true);
            Harness.False(common.DoubleLineBreaks, "profile keeps newline rule");
            Harness.False(common.SmartPunctuation, "profile keeps typography rule");
            Harness.True(common.HeadingNumbering, "explicit numbering still applies");
            MarkdownOptions full = MarkdownProfiles.Resolve("full", lineBreaks: false, smartPunctuation: true, headingNumbering: false);
            Harness.False(full.DoubleLineBreaks, "user switch in full");
            Harness.True(full.SmartPunctuation, "user smart punctuation in full");
        });

        Harness.Test("saved profile survives settings round-trip and reset", () =>
        {
            string dir = Path.Combine(Path.GetTempPath(), "mdview-profile-" + Guid.NewGuid().ToString("N"));
            string? previous = AppSettings.DirectoryOverride;
            AppSettings.DirectoryOverride = dir;
            try
            {
                AppSettings settings = AppSettings.Load();
                Harness.Equal("full", settings.MarkdownProfile, "default profile");
                settings.MarkdownProfile = "obsidian";
                settings.Save();
                Harness.Equal("obsidian", AppSettings.Load().MarkdownProfile, "reloaded");
                settings.Reset();
                Harness.Equal("full", settings.MarkdownProfile, "reset");
            }
            finally
            {
                AppSettings.DirectoryOverride = previous;
                try
                {
                    Directory.Delete(dir, recursive: true);
                }
                catch (Exception)
                {
                    // Best-effort test cleanup: a locked temp directory must not fail the test.
                }
            }
        });
    }

    [DllImport("user32.dll")]
    private static extern uint GetGuiResources(nint process, uint flags);
}
