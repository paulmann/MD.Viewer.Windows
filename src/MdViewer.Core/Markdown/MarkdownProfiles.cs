namespace MdViewer.Core.Markdown;

/// <summary>W02: compatibility profiles that switch whole sets of Markdown extensions.</summary>
public static class MarkdownProfiles
{
    public const string Full = "full";
    public const string CommonMark = "commonmark";
    public const string GitHub = "github";
    public const string Obsidian = "obsidian";

    public static readonly string[] Names = [Full, CommonMark, GitHub, Obsidian];

    public static string Normalize(string? name)
    {
        string value = (name ?? string.Empty).Trim().ToLowerInvariant();
        return Names.Contains(value) ? value : Full;
    }

    public static bool IsKnown(string? name) =>
        !string.IsNullOrWhiteSpace(name) && Names.Contains(name.Trim().ToLowerInvariant());

    public static MarkdownOptions For(string? name)
    {
        string profile = Normalize(name);
        return profile switch
        {
            CommonMark => new MarkdownOptions
            {
                Profile = CommonMark,
                Tables = false,
                Strikethrough = false,
                TaskLists = false,
                Autolinks = false,
                Footnotes = false,
                DefinitionLists = false,
                SubSuperscript = false,
                Marks = false,
                Emoji = false,
                Math = false,
                Mermaid = false,
                AttributeSyntax = false,
                FrontMatter = false,
                DoubleLineBreaks = false,
                SmartPunctuation = false,
                PatternChains = false,
                GlossaryTables = false,
                HeadingNumbering = false,
            },
            GitHub => new MarkdownOptions
            {
                Profile = GitHub,
                Tables = true,
                Strikethrough = true,
                TaskLists = true,
                Autolinks = true,
                Footnotes = true,
                DefinitionLists = false,
                SubSuperscript = false,
                Marks = false,
                Emoji = true,
                Math = false,
                Mermaid = true,
                AttributeSyntax = false,
                FrontMatter = true,
                DoubleLineBreaks = false,
                SmartPunctuation = false,
                PatternChains = false,
                GlossaryTables = false,
                HeadingNumbering = false,
            },
            Obsidian => new MarkdownOptions
            {
                Profile = Obsidian,
                Tables = true,
                Strikethrough = true,
                TaskLists = true,
                Autolinks = true,
                Footnotes = true,
                DefinitionLists = true,
                SubSuperscript = true,
                Marks = true,
                Emoji = true,
                Math = true,
                Mermaid = true,
                AttributeSyntax = true,
                FrontMatter = true,
                DoubleLineBreaks = true,
                SmartPunctuation = true,
                PatternChains = false,
                GlossaryTables = true,
                HeadingNumbering = false,
            },
            _ => new MarkdownOptions { Profile = Full },
        };
    }
}
