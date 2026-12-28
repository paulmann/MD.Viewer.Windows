using System.Text;
using MdViewer.Core.Markdown;

namespace MdViewer.Render.Layout;

/// <summary>
/// Content fingerprints for incremental layout: two blocks with the same
/// fingerprint produce the same visuals at the same width. Only blocks whose
/// geometry depends on Top alone are reusable.
/// </summary>
public static class BlockSignatures
{
    public static string Of(Block block) => block switch
    {
        HeadingBlock heading => "h" + heading.Level + "|" + heading.Id + "|" + Inlines(heading.Inlines),
        ParagraphBlock paragraph => "p|" + Inlines(paragraph.Inlines),
        CodeBlock code => "c|" + (code.Language ?? string.Empty) + "|" + (code.Title ?? string.Empty) + "|" + code.Text,
        TableBlock table => "t|" + string.Join('\u001f', table.Headers) + "|"
            + string.Join(',', table.Aligns) + "|"
            + string.Join('\u001e', table.Rows.Select(r => string.Join('\u001f', r))) + "|"
            + (table.IsGlossary ? "g" : string.Empty),
        MathBlock math => "m|" + math.Tex,
        HtmlBlock html => "x|" + html.Html,
        ThematicBreakBlock => "hr",
        _ => string.Empty,
    };

    public static bool IsReusable(BlockLayout block) =>
        block.Fingerprint is { Length: > 0 }
        && block is TextVisual or CodeVisual or TableVisual or DividerVisual or MathBlockVisual or HtmlVisual;

    private static string Inlines(Inline[] inlines)
    {
        var sb = new StringBuilder();
        AppendInlines(inlines, sb);
        return sb.ToString();
    }

    private static void AppendInlines(Inline[] inlines, StringBuilder sb)
    {
        foreach (Inline inline in inlines)
        {
            switch (inline)
            {
                case TextInline text:
                    sb.Append('t').Append(text.Text.Length).Append(':').Append(text.Text);
                    break;
                case CodeInline code:
                    sb.Append('c').Append(code.Text.Length).Append(':').Append(code.Text);
                    break;
                case StyledInline styled:
                    sb.Append('s').Append((int)styled.Style).Append('[');
                    AppendInlines(styled.Children, sb);
                    sb.Append(']');
                    break;
                case LinkInline link:
                    sb.Append('l').Append(link.Url).Append('|').Append(link.Title ?? string.Empty).Append(link.Missing ? "!" : string.Empty).Append('[');
                    AppendInlines(link.Children, sb);
                    sb.Append(']');
                    break;
                case ImageInline image:
                    sb.Append('i').Append(image.Url).Append('|').Append(image.Alt).Append('|').Append(image.Title ?? string.Empty).Append('|').Append(image.Width);
                    break;
                case MathInline math:
                    sb.Append('m').Append(math.Display ? 'D' : 'I').Append(math.Tex);
                    break;
                case LineBreakInline lineBreak:
                    sb.Append(lineBreak.Hard ? "BR" : "br");
                    break;
                case FootnoteRefInline foot:
                    sb.Append('f').Append(foot.Index).Append(':').Append(foot.Label);
                    break;
                case KbdInline kbd:
                    sb.Append('k').Append(kbd.Text);
                    break;
            }
        }
    }
}
