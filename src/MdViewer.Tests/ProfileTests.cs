using MdViewer.App;
using MdViewer.Core.Markdown;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>W02: Markdown compatibility profiles (full/commonmark/github/obsidian).</summary>
public static class ProfileTests
{
    public static void Run()
    {
        Harness.Suite("markdown profiles");

        Harness.Test("profile names are known and normalized", () =>
        {
            Harness.Equal(4, MarkdownProfiles.Names.Length, "count");
            Harness.True(MarkdownProfiles.IsKnown("full"), "full");
            Harness.True(MarkdownProfiles.IsKnown("CommonMark"), "case-insensitive");
            Harness.True(MarkdownProfiles.IsKnown("github"), "github");
            Harness.True(MarkdownProfiles.IsKnown("obsidian"), "obsidian");
            Harness.False(MarkdownProfiles.IsKnown("unknown"), "unknown");
            Harness.Equal("full", MarkdownProfiles.Normalize(null), "fallback");
            Harness.Equal("github", MarkdownProfiles.Normalize(" GitHub "), "trim");
        });

        Harness.Test("full profile keeps every default extension on", () =>
        {
            MarkdownOptions options = MarkdownProfiles.For("full");
            Harness.Equal("full", options.Profile, "profile");
            Harness.True(options.Tables && options.Strikethrough && options.TaskLists && options.Footnotes, "gfm group");
            Harness.True(options.Math && options.Mermaid && options.FrontMatter && options.DoubleLineBreaks, "legacy group");
            Harness.True(options.PatternChains && options.GlossaryTables && options.EscapeRawHtml, "custom group");
        });

        Harness.Test("commonmark profile disables non-CommonMark extensions", () =>
        {
            MarkdownOptions options = MarkdownProfiles.For("commonmark");
            Harness.Equal("commonmark", options.Profile, "profile");
            Harness.False(options.Tables, "tables off");
            Harness.False(options.Strikethrough, "strike off");
            Harness.False(options.Footnotes, "footnotes off");
            Harness.False(options.Math, "math off");
            Harness.False(options.Mermaid, "mermaid off");
            Harness.False(options.DoubleLineBreaks, "single newline off");
            Harness.False(options.SmartPunctuation, "smart punctuation off");
            Harness.True(options.EscapeRawHtml, "raw html stays escaped");
        });

        Harness.Test("github profile matches GFM", () =>
        {
            MarkdownOptions options = MarkdownProfiles.For("github");
            Harness.True(options.Tables && options.Strikethrough && options.TaskLists && options.Autolinks && options.Footnotes, "gfm on");
            Harness.False(options.Math, "math off");
            Harness.False(options.DefinitionLists, "definition lists off");
            Harness.False(options.SubSuperscript, "sub/sup off");
            Harness.False(options.AttributeSyntax, "attributes off");
        });

        Harness.Test("obsidian profile enables math, mermaid, front matter and wiki-style extras", () =>
        {
            MarkdownOptions options = MarkdownProfiles.For("obsidian");
            Harness.True(options.Math && options.Mermaid && options.FrontMatter && options.AttributeSyntax, "obsidian on");
            Harness.True(options.DoubleLineBreaks && options.SmartPunctuation, "legacy text on");
            Harness.False(options.PatternChains, "chains off");
        });

        Harness.Test("profiles change what the parser recognises", () =>
        {
            const string source = "~~old~~\n\n| A | B |\n|---|---|\n| 1 | 2 |\n\n$$x^2$$\n";
            MarkdownDocument commonmark = new MarkdownParser().Parse(source, MarkdownProfiles.For("commonmark"));
            Harness.False(commonmark.Blocks.Any(b => b is TableBlock), "no table in commonmark");
            Harness.False(commonmark.Blocks.Any(b => b is MathBlock), "no math in commonmark");

            MarkdownDocument github = new MarkdownParser().Parse(source, MarkdownProfiles.For("github"));
            Harness.True(github.Blocks.Any(b => b is TableBlock), "table in github");
            Harness.False(github.Blocks.Any(b => b is MathBlock), "no math in github");

            MarkdownDocument obsidian = new MarkdownParser().Parse(source, MarkdownProfiles.For("obsidian"));
            Harness.True(obsidian.Blocks.Any(b => b is TableBlock), "table in obsidian");
            Harness.True(obsidian.Blocks.Any(b => b is MathBlock), "math in obsidian");
        });

        Harness.Test("--profile is accepted by the CLI and rejects unknown profiles", () =>
        {
            LaunchOptions good = LaunchOptions.Parse(["doc.md", "--profile", "github"]);
            Harness.Equal("github", good.Profile ?? string.Empty, "profile parsed");
            Harness.Equal(0, good.Errors.Count, "no errors");

            LaunchOptions bad = LaunchOptions.Parse(["doc.md", "--profile", "madeup"]);
            Harness.True(bad.Errors.Count > 0, "unknown profile is an argument error");
            Harness.Contains(string.Join(" ", bad.Errors), "profile", "error names profile");
            Harness.Contains(LaunchOptions.HelpText(), "--profile", "help mentions --profile");
        });

        Harness.Test("settings dialog exposes the profile chooser", () =>
        {
            var settings = new AppSettings { MarkdownProfile = "github" };
            using var dialog = new SettingsDialog(settings, "full", ThemeCatalog.Light);
            Harness.Equal("github", dialog.MarkdownProfile, "loaded from settings");
            Harness.Equal(4, dialog.ProfileOptions.Count, "four profiles");
            dialog.ChooseProfile("obsidian");
            Harness.Equal("obsidian", dialog.MarkdownProfile, "chosen");
            dialog.ChooseProfile("nonsense");
            Harness.Equal("full", dialog.MarkdownProfile, "unknown falls back to full");
            Harness.Equal("full", new AppSettings().MarkdownProfile, "default setting");
        });

        Harness.Test("settings profile dropdown opens, selects and closes", () =>
        {
            using var dialog = new SettingsDialog(new AppSettings { MarkdownProfile = "github" }, "full", ThemeCatalog.Light);
            Harness.False(dialog.ProfileListOpen, "closed initially");
            dialog.OpenProfileList();
            Harness.True(dialog.ProfileListOpen, "list open");
            dialog.ChooseProfile("obsidian");
            Harness.Equal("obsidian", dialog.MarkdownProfile, "picked from list");
            Harness.False(dialog.ProfileListOpen, "closed after pick");
            dialog.OpenProfileList();
            dialog.OpenLanguageList();
            Harness.False(dialog.ProfileListOpen, "language closes profile list");
            Harness.True(dialog.LanguageListOpen, "language list open");
            dialog.ChooseLanguage("ru");
            dialog.OpenProfileList();
            Harness.False(dialog.LanguageListOpen, "profile closes language list");
            Harness.True(dialog.ProfileListOpen, "profile list open again");
        });

        Harness.Test("settings theme dropdown opens, selects and closes", () =>
        {
            using var dialog = new SettingsDialog(new AppSettings { Theme = "dark" }, "full", ThemeCatalog.Dark);
            Harness.Equal("dark", dialog.ThemeMode, "loaded from settings");
            Harness.Equal(3, dialog.ThemeOptions.Count, "auto, light, dark");
            Harness.False(dialog.ThemeListOpen, "closed initially");
            dialog.OpenThemeList();
            Harness.True(dialog.ThemeListOpen, "list open");
            dialog.ChooseTheme("light");
            Harness.Equal("light", dialog.ThemeMode, "picked");
            Harness.False(dialog.ThemeListOpen, "closed after pick");
            dialog.ChooseTheme("nonsense");
            Harness.Equal("auto", dialog.ThemeMode, "unknown falls back to auto");
        });

        Harness.Test("profile labels exist in all six languages", () =>
        {
            try
            {
                foreach (string language in L.SupportedLanguages)
                {
                    L.Use(language);
                    foreach (string key in new[] { "prefs.profile", "profile.full", "profile.commonmark", "profile.github", "profile.obsidian" })
                    {
                        string value = L.T(key);
                        Harness.True(value != key && value.Length > 0, $"{language}:{key}");
                    }
                }
            }
            finally
            {
                L.Use("en");
            }
        });
    }
}
