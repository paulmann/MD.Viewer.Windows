using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace MdViewer.Core.Markdown;

/// <summary>
/// W05: reads a DOCX package back into Markdown. The archive is validated before a
/// single byte is decompressed: at most 512 entries, at most 32 MB unpacked, and no
/// path traversal, drive-letter or root-relative entries.
/// </summary>
public static class DocxImporter
{
    public const int MaxEntries = 512;
    public const long MaxUncompressedBytes = 32L * 1024 * 1024;

    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

    // MDV-016: document.xml is untrusted input. Prohibit DTDs explicitly instead of
    // relying on the platform default, bound entity expansion and the document size,
    // and never resolve external resources.
    private static readonly XmlReaderSettings DocumentXmlSettings = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        MaxCharactersFromEntities = 1_000_000,
        MaxCharactersInDocument = MaxUncompressedBytes,
    };

    public static string FromDocx(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        if (bytes.Length == 0)
        {
            throw new FormatException("empty DOCX package");
        }

        try
        {
            using var stream = new MemoryStream(bytes, writable: false);
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
            Validate(zip);
            ZipArchiveEntry? entry = zip.Entries.FirstOrDefault(e =>
                string.Equals(e.FullName.Replace('\\', '/'), "word/document.xml", StringComparison.OrdinalIgnoreCase));
            if (entry is null)
            {
                throw new FormatException("not a DOCX package: word/document.xml missing");
            }

            XDocument document;
            using (Stream entryStream = entry.Open())
            using (XmlReader reader = XmlReader.Create(entryStream, DocumentXmlSettings))
            {
                document = XDocument.Load(reader, LoadOptions.PreserveWhitespace);
            }

            XElement body = document.Root?.Element(W + "body")
                ?? throw new FormatException("DOCX document has no body");
            var blocks = new List<string>();
            foreach (XElement element in body.Elements())
            {
                if (element.Name == W + "p")
                {
                    string text = Paragraph(element);
                    if (text.Trim().Length > 0)
                    {
                        blocks.Add(text);
                    }
                }
                else if (element.Name == W + "tbl")
                {
                    string table = Table(element);
                    if (table.Length > 0)
                    {
                        blocks.Add(table);
                    }
                }
            }

            return blocks.Count == 0 ? string.Empty : string.Join("\n\n", blocks) + "\n";
        }
        catch (FormatException)
        {
            throw;
        }
        catch (InvalidDataException ex)
        {
            throw new FormatException("not a DOCX package: " + ex.Message, ex);
        }
        catch (XmlException ex)
        {
            throw new FormatException("DOCX document.xml is not valid XML: " + ex.Message, ex);
        }
        catch (IOException ex)
        {
            throw new FormatException("DOCX cannot be read: " + ex.Message, ex);
        }
    }

    private static void Validate(ZipArchive zip)
    {
        if (zip.Entries.Count > MaxEntries)
        {
            throw new FormatException($"DOCX package has too many entries ({zip.Entries.Count} > {MaxEntries})");
        }

        long total = 0;
        foreach (ZipArchiveEntry entry in zip.Entries)
        {
            string name = entry.FullName.Replace('\\', '/');
            if (name.Length == 0
                || name.StartsWith('/')
                || name.Contains("..", StringComparison.Ordinal)
                || name.Contains(':', StringComparison.Ordinal))
            {
                throw new FormatException($"DOCX entry has an unsafe path: '{entry.FullName}'");
            }

            total += entry.Length;
            if (total > MaxUncompressedBytes)
            {
                throw new FormatException($"DOCX package is too large when unpacked (>{MaxUncompressedBytes} bytes)");
            }
        }
    }

    private static string Paragraph(XElement paragraph)
    {
        string? style = paragraph.Element(W + "pPr")?.Element(W + "pStyle")?.Attribute(W + "val")?.Value;
        var sb = new StringBuilder();
        foreach (XElement run in paragraph.Elements(W + "r"))
        {
            AppendRun(sb, run);
        }

        string text = sb.ToString();
        if (style is not null && style.StartsWith("Heading", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(style[7..], out int level) && level is >= 1 and <= 6)
        {
            return new string('#', level) + " " + text.Trim();
        }

        if (string.Equals(style, "Code", StringComparison.OrdinalIgnoreCase))
        {
            return "```\n" + text + "\n```";
        }

        return text;
    }

    private static void AppendRun(StringBuilder sb, XElement run)
    {
        XElement? properties = run.Element(W + "rPr");
        bool bold = IsOn(properties?.Element(W + "b"));
        bool italic = IsOn(properties?.Element(W + "i"));
        var text = new StringBuilder();
        foreach (XElement child in run.Elements())
        {
            if (child.Name == W + "t")
            {
                text.Append(child.Value);
            }
            else if (child.Name == W + "tab")
            {
                text.Append('\t');
            }
            else if (child.Name == W + "br")
            {
                text.Append('\n');
            }
        }

        string value = text.ToString();
        if (value.Length == 0)
        {
            return;
        }

        if (bold)
        {
            value = "**" + value + "**";
        }

        if (italic)
        {
            value = "*" + value + "*";
        }

        sb.Append(value);
    }

    private static bool IsOn(XElement? element)
    {
        if (element is null)
        {
            return false;
        }

        string? value = element.Attribute(W + "val")?.Value;
        return value is not ("0" or "false" or "off");
    }

    private static string Table(XElement table)
    {
        var rows = new List<List<string>>();
        foreach (XElement tr in table.Elements(W + "tr"))
        {
            var cells = new List<string>();
            foreach (XElement tc in tr.Elements(W + "tc"))
            {
                var texts = new List<string>();
                foreach (XElement paragraph in tc.Elements(W + "p"))
                {
                    texts.Add(Paragraph(paragraph).Replace("|", "\\|").Replace("\n", " "));
                }

                cells.Add(string.Join(" ", texts).Trim());
            }

            if (cells.Count > 0)
            {
                rows.Add(cells);
            }
        }

        if (rows.Count == 0)
        {
            return string.Empty;
        }

        int columns = rows.Max(r => r.Count);
        var sb = new StringBuilder();
        sb.Append("| ").Append(string.Join(" | ", Pad(rows[0], columns))).Append(" |\n");
        sb.Append("| ").Append(string.Join(" | ", Enumerable.Repeat("---", columns))).Append(" |");
        for (int r = 1; r < rows.Count; r++)
        {
            sb.Append("\n| ").Append(string.Join(" | ", Pad(rows[r], columns))).Append(" |");
        }

        return sb.ToString();
    }

    private static IEnumerable<string> Pad(List<string> cells, int columns) =>
        Enumerable.Range(0, columns).Select(i => i < cells.Count ? cells[i] : string.Empty);
}
