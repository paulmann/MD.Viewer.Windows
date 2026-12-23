namespace MdViewer.Render.Layout;

/// <summary>A page of the laid-out document: layout coordinates [Start, End).</summary>
public readonly record struct PageSpan(float Start, float End);

/// <summary>
/// Splits a measured document into pages without cutting blocks in half: a block
/// that does not fit moves to the next page; only a block taller than a whole
/// page is continued across pages. A heading is never left alone at the bottom.
/// </summary>
public static class PagePaginator
{
    public static List<PageSpan> Paginate(DocumentLayout layout, float pageHeight)
    {
        ArgumentNullException.ThrowIfNull(layout);
        pageHeight = MathF.Max(48f, pageHeight);

        var spans = new List<PageSpan>();
        if (layout.Blocks.Count == 0)
        {
            spans.Add(new PageSpan(0f, MathF.Max(1f, layout.Height)));
            return spans;
        }

        var starts = new List<float> { 0f };
        float pageStart = 0f;
        int index = 0;
        int guard = 0;

        while (index < layout.Blocks.Count && guard++ < 100_000)
        {
            BlockLayout block = layout.Blocks[index];
            if (block.Bottom <= pageStart + pageHeight + 0.5f)
            {
                index++;
                continue;
            }

            if (block.Top > pageStart + 1f)
            {
                // The block starts lower on the page and does not fit: move it whole.
                float breakY = block.Top;
                if (index > 0 && layout.Blocks[index - 1] is HeadingVisual heading && heading.Top > pageStart + 1f)
                {
                    // Keep the heading together with the content it introduces.
                    breakY = heading.Top;
                }

                if (breakY > pageStart + 1f)
                {
                    starts.Add(breakY);
                    pageStart = breakY;
                    continue;
                }
            }

            // The block starts at the page top and is taller than the page: split it.
            float next = pageStart + pageHeight;
            starts.Add(next);
            pageStart = next;
        }

        for (int i = 0; i < starts.Count; i++)
        {
            float start = starts[i];
            float end = i + 1 < starts.Count
                ? starts[i + 1]
                : MathF.Min(layout.Height, start + pageHeight);
            if (end <= start)
            {
                end = start + 1f;
            }

            spans.Add(new PageSpan(start, end));
        }

        return spans;
    }

    /// <summary>Page index (0-based) for a layout Y coordinate.</summary>
    public static int PageIndexAt(IReadOnlyList<PageSpan> pages, float y)
    {
        for (int i = pages.Count - 1; i >= 0; i--)
        {
            if (y >= pages[i].Start)
            {
                return i;
            }
        }

        return 0;
    }
}
