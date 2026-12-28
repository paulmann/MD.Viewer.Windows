using System.IO.Compression;
using System.Text;

namespace MdViewer.Core.Markdown;

/// <summary>
/// W05: zero-dependency DOCX writer. Produces a minimal OOXML package
/// ([Content_Types].xml, _rels/.rels, word/document.xml, word/styles.xml)
/// with headings, paragraphs, inline styles, lists, code and tables.
/// </summary>
public static class DocxExporter
{
    private const string W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

    public static byte[] ToDocx(MarkdownDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var body = new StringBuilder();
        AppendBlocks(body, document.Blocks);

        string documentXml =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            $"<w:document xmlns:w=\"{W}\"><w:body>{body}<w:sectPr><w:pgSz w:w=\"11906\" w:h=\"16838\"/><w:pgMar w:top=\"1134\" w:right=\"1134\" w:bottom=\"1134\" w:left=\"1134\"/></w:sectPr></w:body></w:document>";

        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteEntry(
                zip,
                "[Content_Types].xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                "<Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/>" +
                "<Override PartName=\"/word/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml\"/>" +
                "</Types>");
            WriteEntry(
                zip,
                "_rels/.rels",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/>" +
                "</Relationships>");
            WriteEntry(
                zip,
                "word/_rels/document.xml.rels",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
                "</Relationships>");
            WriteEntry(zip, "word/styles.xml", StylesXml());
            WriteEntry(zip, "word/document.xml", documentXml);
        }

        return stream.ToArray();
    }

    public static string Escape(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(text!.Length + 16);
        foreach (char c in text)
        {
            switch (c)
            {
                case '&': sb.Append("&amp;"); break;
                case '<': sb.Append("&lt;"); break;
                case '>': sb.Append("&gt;"); break;
                case '"': sb.Append("&quot;"); break;
                case '\'': sb.Append("&apos;"); break;
                default:
                    if (c < 0x20 && c is not ('\t' or '\n' or '\r'))
                    {
                        continue;
                    }

                    sb.Append(c);
                    break;
            }
        }

        return sb.ToString();
    }

    private static void WriteEntry(ZipArchive zip, string name, string content)
    {
        ZipArchiveEntry entry = zip.CreateEntry(name, CompressionLevel.Optimal);
        using Stream stream = entry.Open();
        byte[] bytes = Encoding.UTF8.GetBytes(content);
        stream.Write(bytes, 0, bytes.Length);
    }

    private static string StylesXml()
    {
        var sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        sb.Append($"<w:styles xmlns:w=\"{W}\">");
        sb.Append("<w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii=\"Calibri\" w:hAnsi=\"Calibri\"/><w:sz w:val=\"22\"/></w:rPr></w:rPrDefault></w:docDefaults>");
        sb.Append("<w:style w:type=\"paragraph\" w:default=\"1\" w:styleId=\"Normal\"><w:name w:val=\"Normal\"/></w:style>");
        for (int level = 1; level <= 6; level++)
        {
            int size = Math.Max(24, 40 - (level * 2));
            sb.Append($"<w:style w:type=\"paragraph\" w:styleId=\"Heading{level}\"><w:name w:val=\"heading {level}\"/><w:basedOn w:val=\"Normal\"/><w:rPr><w:b/><w:sz w:val=\"{size}\"/></w:rPr></w:style>");
        }

        sb.Append("<w:style w:type=\"paragraph\" w:styleId=\"Code\"><w:name w:val=\"Code\"/><w:basedOn w:val=\"Normal\"/><w:rPr><w:rFonts w:ascii=\"Consolas\" w:hAnsi=\"Consolas\"/><w:sz w:val=\"20\"/></w:rPr></w:style>");
        sb.Append("<w:style w:type=\"paragraph\" w:styleId=\"ListParagraph\"><w:name w:val=\"List Paragraph\"/><w:basedOn w:val=\"Normal\"/><w:ind w:left=\"720\"/></w:style>");
        sb.Append("<w:style w:type=\"character\" w:styleId=\"CodeChar\"><w:name w:val=\"Code Char\"/><w:rPr><w:rFonts w:ascii=\"Consolas\" w:hAnsi=\"Consolas\"/></w:rPr></w:style>");
        sb.Append("</w:styles>");
        return sb.ToString();
    }

    private static void AppendBlocks(StringBuilder sb, Block[] blocks)
    {
        foreach (Block block in blocks)
        {
            switch (block)
            {
                case HeadingBlock heading:
                    AppendParagraph(sb, $"Heading{Math.Clamp(heading.Level, 1, 6)}", Runs(heading.Inlines));
                    break;
                case ParagraphBlock paragraph:
                    AppendParagraph(sb, "Normal", Runs(paragraph.Inlines));
                    break;
                case CodeBlock code:
                    AppendParagraph(sb, "Code", TextRun(code.Text, mono: true));
                    break;
                case MathBlock math:
                    AppendParagraph(sb, "Code", TextRun("$$" + math.Tex + "$$", mono: true));
                    break;
                case MermaidBlock mermaid:
                    AppendParagraph(sb, "Code", TextRun("```mermaid\n" + mermaid.Source + "\n```", mono: true));
                    break;
                case HtmlBlock html:
                    AppendParagraph(sb, "Code", TextRun(html.Html, mono: true));
                    break;
                case QuoteBlock quote:
                    AppendBlocks(sb, quote.Children);
                    break;
                case AlertBlock alert:
                    AppendBlocks(sb, alert.Children);
                    break;
                case DetailsBlock details:
                    AppendParagraph(sb, "Normal", Runs(details.Summary));
                    AppendBlocks(sb, details.Children);
                    break;
                case ListBlock list:
                    for (int index = 0; index < list.Items.Length; index++)
                    {
                        ListItem item = list.Items[index];
                        string prefix = list.Ordered ? $"{list.Start + index}. " : "- ";
                        if (item.Task == TaskState.Done)
                        {
                            prefix += "[x] ";
                        }
                        else if (item.Task == TaskState.Todo)
                        {
                            prefix += "[ ] ";
                        }

                        bool first = true;
                        foreach (Block child in item.Children)
                        {
                            if (first && child is ParagraphBlock paragraph)
                            {
                                AppendParagraph(sb, "ListParagraph", TextRun(prefix, false) + Runs(paragraph.Inlines));
                                first = false;
                            }
                            else
                            {
                                AppendBlockNested(sb, child);
                            }
                        }

                        if (first)
                        {
                            AppendParagraph(sb, "ListParagraph", TextRun(prefix.TrimEnd(), false));
                        }
                    }

                    break;
                case TableBlock table:
                    AppendTable(sb, table);
                    break;
                case ThematicBreakBlock:
                    AppendParagraph(sb, "Normal", TextRun("---", false));
                    break;
                case ImageBlock image:
                    AppendParagraph(sb, "Normal", TextRun($"![{image.Alt}]({image.Url})", false));
                    break;
                case DefinitionListBlock definitions:
                    foreach (DefinitionItem item in definitions.Items)
                    {
                        AppendParagraph(sb, "Normal", StyledRun(item.Term, bold: true, italic: false, mono: false));
                        foreach (string[] definition in item.Definitions)
                        {
                            AppendParagraph(sb, "Normal", TextRun(string.Join(' ', definition), false));
                        }
                    }

                    break;
                default:
                    AppendBlocks(sb, []);
                    break;
            }
        }
    }

    private static void AppendBlockNested(StringBuilder sb, Block block)
    {
        if (block is ListBlock nested)
        {
            AppendBlocks(sb, [nested]);
            return;
        }

        AppendBlocks(sb, [block]);
    }

    private static void AppendParagraph(StringBuilder sb, string style, string runs)
    {
        sb.Append("<w:p><w:pPr><w:pStyle w:val=\"").Append(style).Append("\"/></w:pPr>").Append(runs).Append("</w:p>");
    }

    private static void AppendTable(StringBuilder sb, TableBlock table)
    {
        int columns = Math.Max(table.Headers.Length, table.Rows.Length == 0 ? 0 : table.Rows.Max(r => r.Length));
        if (columns == 0)
        {
            return;
        }

        sb.Append("<w:tbl><w:tblPr><w:tblStyle w:val=\"TableGrid\"/><w:tblW w:w=\"0\" w:type=\"auto\"/></w:tblPr><w:tblGrid>");
        for (int c = 0; c < columns; c++)
        {
            sb.Append("<w:gridCol w:w=\"2000\"/>");
        }

        sb.Append("</w:tblGrid>");

        AppendTableRow(sb, table.Headers, columns);
        foreach (string[] row in table.Rows)
        {
            AppendTableRow(sb, row, columns);
        }

        sb.Append("</w:tbl>");
    }

    private static void AppendTableRow(StringBuilder sb, string[] cells, int columns)
    {
        sb.Append("<w:tr>");
        for (int c = 0; c < columns; c++)
        {
            string text = c < cells.Length ? cells[c] : string.Empty;
            sb.Append("<w:tc><w:tcPr><w:tcW w:w=\"2000\" w:type=\"dxa\"/></w:tcPr><w:p>");
            sb.Append("<w:r><w:t xml:space=\"preserve\">").Append(Escape(text)).Append("</w:t></w:r>");
            sb.Append("</w:p></w:tc>");
        }

        sb.Append("</w:tr>");
    }

    private static string Runs(Inline[] inlines)
    {
        var sb = new StringBuilder();
        AppendInlines(sb, inlines, bold: false, italic: false);
        return sb.ToString();
    }

    private static void AppendInlines(StringBuilder sb, Inline[] inlines, bool bold, bool italic)
    {
        foreach (Inline inline in inlines)
        {
            switch (inline)
            {
                case TextInline text:
                    sb.Append(StyledRun(text.Text, bold, italic, mono: false));
                    break;
                case CodeInline code:
                    sb.Append(StyledRun(code.Text, bold, italic, mono: true));
                    break;
                case StyledInline styled:
                    switch (styled.Style)
                    {
                        case InlineStyle.Strong:
                            AppendInlines(sb, styled.Children, true, italic);
                            break;
                        case InlineStyle.Emphasis:
                            AppendInlines(sb, styled.Children, bold, true);
                            break;
                        case InlineStyle.Strike:
                            AppendInlines(sb, styled.Children, bold, italic);
                            break;
                        default:
                            AppendInlines(sb, styled.Children, bold, italic);
                            break;
                    }

                    break;
                case LinkInline link:
                    AppendInlines(sb, link.Children, bold, italic);
                    if (link.Url.Length > 0)
                    {
                        sb.Append(StyledRun($" ({link.Url})", bold, italic, mono: false));
                    }

                    break;
                case ImageInline image:
                    sb.Append(StyledRun($"![{image.Alt}]({image.Url})", bold, italic, mono: false));
                    break;
                case MathInline math:
                    sb.Append(StyledRun(math.Display ? "$$" + math.Tex + "$$" : "$" + math.Tex + "$", bold, italic, mono: true));
                    break;
                case LineBreakInline:
                    sb.Append("<w:r><w:br/></w:r>");
                    break;
                case FootnoteRefInline foot:
                    sb.Append(StyledRun($"[{foot.Index}]", bold, italic, mono: false));
                    break;
                case KbdInline kbd:
                    sb.Append(StyledRun(kbd.Text, bold, italic, mono: true));
                    break;
            }
        }
    }

    private static string TextRun(string text, bool mono) => StyledRun(text, false, false, mono);

    private static string StyledRun(string text, bool bold, bool italic, bool mono)
    {
        if (text.Length == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        sb.Append("<w:r><w:rPr>");
        if (bold)
        {
            sb.Append("<w:b/>");
        }

        if (italic)
        {
            sb.Append("<w:i/>");
        }

        if (mono)
        {
            sb.Append("<w:rFonts w:ascii=\"Consolas\" w:hAnsi=\"Consolas\"/>");
        }

        sb.Append("</w:rPr><w:t xml:space=\"preserve\">").Append(Escape(text)).Append("</w:t></w:r>");
        return sb.ToString();
    }
}
