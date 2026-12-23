using MdViewer.Core.Text;

namespace MdViewer.Core.Markdown;

/// <summary>
/// Finds whether a document references external (http/https) images so the window can offer
/// an explicit "Allow external images" action before any network request is made.
/// </summary>
public static class DocumentImages
{
    public static bool HasExternalImages(MarkdownDocument document, string? documentAddress)
    {
        if (document is null)
        {
            return false;
        }

        return BlocksUseExternal(document.Blocks, documentAddress);
    }

    private static bool BlocksUseExternal(IEnumerable<Block> blocks, string? documentAddress)
    {
        foreach (Block block in blocks)
        {
            switch (block)
            {
                case HeadingBlock heading:
                    if (InlinesUseExternal(heading.Inlines, documentAddress))
                    {
                        return true;
                    }

                    break;

                case ParagraphBlock paragraph:
                    if (InlinesUseExternal(paragraph.Inlines, documentAddress))
                    {
                        return true;
                    }

                    break;

                case QuoteBlock quote:
                    if (BlocksUseExternal(quote.Children, documentAddress))
                    {
                        return true;
                    }

                    break;

                case AlertBlock alert:
                    if (BlocksUseExternal(alert.Children, documentAddress))
                    {
                        return true;
                    }

                    break;

                case DetailsBlock details:
                    if (InlinesUseExternal(details.Summary, documentAddress) || BlocksUseExternal(details.Children, documentAddress))
                    {
                        return true;
                    }

                    break;

                case ListBlock list:
                    foreach (ListItem item in list.Items)
                    {
                        if (BlocksUseExternal(item.Children, documentAddress))
                        {
                            return true;
                        }
                    }

                    break;

                case ImageBlock image:
                    if (IsExternalImageUrl(image.Url, documentAddress))
                    {
                        return true;
                    }

                    break;

                case FootnoteSectionBlock footnotes:
                    foreach (FootnoteNote note in footnotes.Notes)
                    {
                        if (BlocksUseExternal(note.Children, documentAddress))
                        {
                            return true;
                        }
                    }

                    break;

                case CodeBlock:
                case TableBlock:
                case ThematicBreakBlock:
                case MathBlock:
                case MermaidBlock:
                case HtmlBlock:
                case DefinitionListBlock:
                case ChainBlock:
                case TocBlock:
                    break;
            }
        }

        return false;
    }

    private static bool InlinesUseExternal(Inline[] inlines, string? documentAddress)
    {
        foreach (Inline inline in inlines)
        {
            switch (inline)
            {
                case ImageInline image:
                    if (IsExternalImageUrl(image.Url, documentAddress))
                    {
                        return true;
                    }

                    break;

                case StyledInline styled:
                    if (InlinesUseExternal(styled.Children, documentAddress))
                    {
                        return true;
                    }

                    break;

                case LinkInline link:
                    if (InlinesUseExternal(link.Children, documentAddress))
                    {
                        return true;
                    }

                    break;

                case TextInline:
                case CodeInline:
                case MathInline:
                case LineBreakInline:
                case FootnoteRefInline:
                case KbdInline:
                    break;
            }
        }

        return false;
    }

    /// <summary>
    /// True when the image source would be fetched over http/https for this document:
    /// an absolute http(s) URL, or a relative reference of a document opened from a URL.
    /// </summary>
    public static bool IsExternalImageUrl(string? url, string? documentAddress)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        string value = url.Trim();
        if (value.StartsWith("data:", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("file:", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith('#'))
        {
            return false;
        }

        if (DocumentSource.IsWebUrl(value))
        {
            return true;
        }

        if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            // Invalid/unsafe URL (credentials, empty host): never loadable, no button needed.
            return false;
        }

        if (DocumentSource.IsWebUrl(documentAddress))
        {
            return DocumentSource.TryResolveWebReference(documentAddress!.Trim(), value, out _);
        }

        return false;
    }
}
