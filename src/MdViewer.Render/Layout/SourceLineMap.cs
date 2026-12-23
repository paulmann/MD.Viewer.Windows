using MdViewer.Core.Markdown;

namespace MdViewer.Render.Layout;

/// <summary>Maps between Markdown source line numbers and layout Y coordinates.</summary>
public static class SourceLineMap
{
    public static float TopForLine(DocumentLayout layout, int line, int totalLines = 0)
    {
        if (layout.Blocks.Count == 0)
        {
            return 0f;
        }

        BlockLayout? best = null;
        foreach (BlockLayout block in layout.Blocks)
        {
            int blockLine = LineOf(block.Source);
            if (blockLine > 0 && blockLine <= line)
            {
                best = block;
            }
        }

        if (best is not null)
        {
            return best.Top;
        }

        if (totalLines > 0)
        {
            return Math.Clamp((float)Math.Max(0, line - 1) / totalLines, 0f, 1f) * layout.Height;
        }

        return 0f;
    }

    public static int LineForY(DocumentLayout layout, float y, int totalLines = 0)
    {
        if (layout.Blocks.Count == 0)
        {
            return 1;
        }

        BlockLayout? block = layout.FindBlock(Math.Clamp(y, 0f, MathF.Max(0f, layout.Height - 0.1f)));
        if (block is not null)
        {
            int index = layout.Blocks.IndexOf(block);
            for (int i = index; i >= 0; i--)
            {
                int line = LineOf(layout.Blocks[i].Source);
                if (line > 0)
                {
                    return line;
                }
            }
        }

        if (totalLines > 0 && layout.Height > 0f)
        {
            return Math.Clamp((int)(y / layout.Height * totalLines) + 1, 1, Math.Max(1, totalLines));
        }

        return 1;
    }

    private static int LineOf(Block block) => block switch
    {
        HeadingBlock heading => heading.LineNumber,
        ParagraphBlock paragraph => paragraph.LineNumber,
        CodeBlock code => code.LineNumber,
        ListBlock list => list.LineNumber,
        TableBlock table => table.LineNumber,
        MermaidBlock mermaid => mermaid.LineNumber,
        _ => 0,
    };
}
