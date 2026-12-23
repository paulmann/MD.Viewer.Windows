namespace MdViewer.Core.Markdown;

/// <summary>Numbers for the Statistics dialog and the compact status-bar summary.</summary>
public sealed record DocumentStatistics(
    int Words,
    int Characters,
    int CharactersNoSpaces,
    int Lines,
    int Headings,
    int CodeBlocks,
    int Images,
    int ReadingMinutes)
{
    public static DocumentStatistics FromDocument(MarkdownDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        int headings = 0;
        int code = 0;
        int images = 0;
        Walk(document.Blocks);

        int words = document.WordCount;
        return new DocumentStatistics(
            words,
            document.Source.Text.Length,
            CountNonWhitespace(document.Source.Text),
            document.Source.LineCount,
            headings,
            code,
            images,
            MinutesFor(words));

        void Walk(Block[] blocks)
        {
            foreach (Block block in blocks)
            {
                switch (block)
                {
                    case HeadingBlock heading:
                        headings++;
                        CountInlineImages(heading.Inlines);
                        break;
                    case ParagraphBlock paragraph:
                        CountInlineImages(paragraph.Inlines);
                        break;
                    case CodeBlock:
                    case MermaidBlock:
                        code++;
                        break;
                    case ImageBlock:
                        images++;
                        break;
                    case QuoteBlock quote:
                        Walk(quote.Children);
                        break;
                    case AlertBlock alert:
                        Walk(alert.Children);
                        break;
                    case DetailsBlock details:
                        CountInlineImages(details.Summary);
                        Walk(details.Children);
                        break;
                    case ListBlock list:
                        foreach (ListItem item in list.Items)
                        {
                            Walk(item.Children);
                        }

                        break;
                    case FootnoteSectionBlock footnotes:
                        foreach (FootnoteNote note in footnotes.Notes)
                        {
                            Walk(note.Children);
                        }

                        break;
                }
            }
        }

        void CountInlineImages(Inline[] inlines)
        {
            foreach (Inline inline in inlines)
            {
                switch (inline)
                {
                    case ImageInline:
                        images++;
                        break;
                    case StyledInline styled:
                        CountInlineImages(styled.Children);
                        break;
                    case LinkInline link:
                        CountInlineImages(link.Children);
                        break;
                }
            }
        }
    }

    /// <summary>
    /// Text-only statistics for live edits: words, characters and lines are
    /// always fresh; structure counts come from the last parsed document.
    /// </summary>
    public static DocumentStatistics FromText(string text, MarkdownDocument? structure = null)
    {
        string value = text ?? string.Empty;
        int words = CountWords(value);
        int lines = 1;
        foreach (char c in value)
        {
            if (c == '\n')
            {
                lines++;
            }
        }

        if (value.EndsWith('\n'))
        {
            lines = Math.Max(1, lines - 1);
        }

        DocumentStatistics? known = structure is null ? null : FromDocument(structure);
        return new DocumentStatistics(
            words,
            value.Length,
            CountNonWhitespace(value),
            structure?.Source.LineCount ?? lines,
            known?.Headings ?? 0,
            known?.CodeBlocks ?? 0,
            known?.Images ?? 0,
            MinutesFor(words));
    }

    public static int MinutesFor(int words) => Math.Max(1, (int)Math.Round(words / 200.0, MidpointRounding.AwayFromZero));

    private static int CountNonWhitespace(string text)
    {
        int count = 0;
        foreach (char c in text)
        {
            if (!char.IsWhiteSpace(c))
            {
                count++;
            }
        }

        return count;
    }

    private static int CountWords(string text)
    {
        int count = 0;
        bool inWord = false;
        foreach (char c in text)
        {
            if (char.IsWhiteSpace(c))
            {
                if (inWord)
                {
                    count++;
                    inWord = false;
                }

                continue;
            }

            inWord = true;
        }

        return inWord ? count + 1 : count;
    }
}
