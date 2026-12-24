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
        return value switch
        {
            "commonmark" or "common-mark" or "cm" or "strict" => CommonMark,
            "github" or "gfm" or "github-flavored" or "githubflavored" => GitHub,
            "obsidian" => Obsidian,
            _ => Full,
        };
    }

    public static bool IsKnown(string? name)
    {
        string value = (name ?? string.Empty).Trim().ToLowerInvariant();
        if (value.Length == 0)
        {
            return false;
        }

        return value is "full" or "commonmark" or "common-mark" or "cm" or "strict"
            or "github" or "gfm" or "github-flavored" or "githubflavored"
            or "obsidian";
    }

    /// <summary>Resolves a profile name; an empty name means full, an unknown one is refused with a reason.</summary>
    public static bool TryGet(string? name, out MarkdownOptions options, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(name))
        {
            options = For(Full);
            return true;
        }

        if (IsKnown(name))
        {
            options = For(name);
            return true;
        }

        options = For(Full);
        error = $"unknown profile '{name}' (full | commonmark | github | obsidian)";
        return false;
    }

    /// <summary>Combines a profile with the reader switches that live in AppSettings.</summary>
    public static MarkdownOptions Resolve(string? profile, bool lineBreaks, bool smartPunctuation, bool headingNumbering)
    {
        MarkdownOptions options = For(profile);
        bool full = Normalize(profile) == Full;
        return options.With(
            doubleLineBreaks: full ? lineBreaks : null,
            smartPunctuation: full ? smartPunctuation : null,
            headingNumbering: full ? headingNumbering : (headingNumbering || options.HeadingNumbering));
    }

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
