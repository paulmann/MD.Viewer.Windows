namespace MdViewer.Core.Markdown;

/// <summary>Switches for optional Markdown extensions (MD.Scribe feature parity).</summary>
public sealed class MarkdownOptions
{
    public static MarkdownOptions Default { get; } = new();

    /// <summary>Compatibility profile name: full, commonmark, github or obsidian.</summary>
    public string Profile { get; init; } = MarkdownProfiles.Full;

    public bool Tables { get; init; } = true;

    public bool Strikethrough { get; init; } = true;

    public bool TaskLists { get; init; } = true;

    public bool Autolinks { get; init; } = true;

    public bool Footnotes { get; init; } = true;

    public bool DefinitionLists { get; init; } = true;

    public bool SubSuperscript { get; init; } = true;

    public bool Marks { get; init; } = true;

    public bool Emoji { get; init; } = true;

    public bool Math { get; init; } = true;

    /// <summary>Maximum nested container blocks before deeper content stays text.</summary>
    public int MaxBlockDepth { get; init; } = 64;

    /// <summary>Maximum nested TeX groups/commands while parsing a formula.</summary>
    public int MaxMathDepth { get; init; } = 100;

    public bool Mermaid { get; init; } = true;

    public bool AttributeSyntax { get; init; } = true;

    public bool FrontMatter { get; init; } = true;

    /// <summary>MD.Viewer legacy: a single newline inside a paragraph breaks the line.</summary>
    public bool DoubleLineBreaks { get; init; } = true;

    public bool SmartPunctuation { get; init; }

    /// <summary>Turn <c>(Client) --&gt; [HTTPS]</c> code spans into a chain graphic.</summary>
    public bool PatternChains { get; init; } = true;

    /// <summary>Two-column tables get hover glossary definitions.</summary>
    public bool GlossaryTables { get; init; } = true;

    public bool HeadingNumbering { get; init; }

    /// <summary>Skip raw HTML blocks (they are shown as escaped source, never executed).</summary>
    public bool EscapeRawHtml { get; init; } = true;

    /// <summary>Copies the options, overriding the reader-facing switches that live in AppSettings.</summary>
    public MarkdownOptions With(bool? doubleLineBreaks = null, bool? smartPunctuation = null, bool? headingNumbering = null) => new()
    {
        Profile = Profile,
        Tables = Tables,
        Strikethrough = Strikethrough,
        TaskLists = TaskLists,
        Autolinks = Autolinks,
        Footnotes = Footnotes,
        DefinitionLists = DefinitionLists,
        SubSuperscript = SubSuperscript,
        Marks = Marks,
        Emoji = Emoji,
        Math = Math,
        MaxBlockDepth = MaxBlockDepth,
        MaxMathDepth = MaxMathDepth,
        Mermaid = Mermaid,
        AttributeSyntax = AttributeSyntax,
        FrontMatter = FrontMatter,
        DoubleLineBreaks = doubleLineBreaks ?? DoubleLineBreaks,
        SmartPunctuation = smartPunctuation ?? SmartPunctuation,
        PatternChains = PatternChains,
        GlossaryTables = GlossaryTables,
        HeadingNumbering = headingNumbering ?? HeadingNumbering,
        EscapeRawHtml = EscapeRawHtml,
    };
}
