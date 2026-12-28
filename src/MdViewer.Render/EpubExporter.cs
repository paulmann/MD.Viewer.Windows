using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using MdViewer.Core.Markdown;

namespace MdViewer.Render;

/// <summary>
/// EPUB 3 writer: the rendered HTML fragment (formulas and diagrams baked in as
/// images) packaged with a navigation document, OPF manifest and stylesheet.
/// Zero external dependencies: System.IO.Compression from the BCL.
/// </summary>
public static class EpubExporter
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);

    public static byte[] ToEpub(MarkdownDocument document, bool allowRemoteImages = false)
    {
        ArgumentNullException.ThrowIfNull(document);
        string title = document.Title ?? document.FileName ?? "Document";
        string language = ReadLanguage(document);
        string identifier = "urn:uuid:" + Guid.NewGuid().ToString("D");

        string fragment = RenderedHtmlExporter.ToHtmlFragment(document, 720f, 2f, allowRemoteImages);
        string xhtmlBody = ToXhtml(fragment);

        string contentXhtml = $"""
            <?xml version="1.0" encoding="utf-8"?>
            <!DOCTYPE html>
            <html xmlns="http://www.w3.org/1999/xhtml" xml:lang="{Escape(language)}" lang="{Escape(language)}">
            <head>
            <meta charset="utf-8"/>
            <title>{Escape(title)}</title>
            <link rel="stylesheet" type="text/css" href="styles.css"/>
            </head>
            <body>
            <main class="sheet">
            {xhtmlBody}
            </main>
            </body>
            </html>
            """;

        string nav = BuildNav(document, title, language);
        string opf = $"""
            <?xml version="1.0" encoding="utf-8"?>
            <package xmlns="http://www.idpf.org/2007/opf" version="3.0" unique-identifier="book-id">
              <metadata xmlns:dc="http://purl.org/dc/elements/1.1/">
                <dc:identifier id="book-id">{Escape(identifier)}</dc:identifier>
                <dc:title>{Escape(title)}</dc:title>
                <dc:language>{Escape(language)}</dc:language>
                <meta property="dcterms:modified">{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}</meta>
              </metadata>
              <manifest>
                <item id="nav" href="nav.xhtml" media-type="application/xhtml+xml" properties="nav"/>
                <item id="content" href="content.xhtml" media-type="application/xhtml+xml"/>
                <item id="css" href="styles.css" media-type="text/css"/>
              </manifest>
              <spine>
                <itemref idref="content"/>
              </spine>
            </package>
            """;

        const string container = """
            <?xml version="1.0" encoding="utf-8"?>
            <container version="1.0" xmlns="urn:oasis:names:tc:opendocument:xmlns:container">
              <rootfiles>
                <rootfile full-path="OEBPS/content.opf" media-type="application/oebps-package+xml"/>
              </rootfiles>
            </container>
            """;

        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            // EPUB requires the mimetype entry first and stored (no compression).
            ZipArchiveEntry mime = archive.CreateEntry("mimetype", CompressionLevel.NoCompression);
            using (Stream writer = mime.Open())
            {
                writer.Write(Encoding.ASCII.GetBytes("application/epub+zip"));
            }

            WriteEntry(archive, "META-INF/container.xml", container);
            WriteEntry(archive, "OEBPS/content.opf", opf);
            WriteEntry(archive, "OEBPS/nav.xhtml", nav);
            WriteEntry(archive, "OEBPS/content.xhtml", contentXhtml);
            WriteEntry(archive, "OEBPS/styles.css", HtmlExporter.Css);
        }

        return stream.ToArray();
    }

    private static string ReadLanguage(MarkdownDocument document)
    {
        foreach (string key in new[] { "language", "lang" })
        {
            if (document.FrontMatter.Values.TryGetValue(key, out FrontMatterValue value) && value is string text && !string.IsNullOrWhiteSpace(text))
            {
                return text.Trim();
            }
        }

        return "en";
    }

    private static void WriteEntry(ZipArchive archive, string path, string content)
    {
        ZipArchiveEntry entry = archive.CreateEntry(path, CompressionLevel.Optimal);
        using Stream writer = entry.Open();
        byte[] bytes = Encoding.UTF8.GetBytes(content);
        writer.Write(bytes);
    }

    private static string BuildNav(MarkdownDocument document, string title, string language)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine($"<html xmlns=\"http://www.w3.org/1999/xhtml\" xmlns:epub=\"http://www.idpf.org/2007/ops\" xml:lang=\"{Escape(language)}\" lang=\"{Escape(language)}\">");
        sb.AppendLine("<head><meta charset=\"utf-8\"/><title>" + Escape(title) + "</title></head>");
        sb.AppendLine("<body>");
        sb.AppendLine("<nav epub:type=\"toc\" id=\"toc\"><h1>" + Escape(title) + "</h1><ol>");
        if (document.Outline.Count == 0)
        {
            sb.AppendLine("<li><a href=\"content.xhtml\">" + Escape(title) + "</a></li>");
        }
        else
        {
            foreach (HeadingInfo heading in document.Outline)
            {
                if (heading.Level > 4)
                {
                    continue;
                }

                sb.Append("<li><a href=\"content.xhtml#").Append(Escape(heading.Id)).Append("\">")
                    .Append(Escape(heading.Text)).AppendLine("</a></li>");
            }
        }

        sb.AppendLine("</ol></nav>");
        sb.AppendLine("</body>");
        sb.AppendLine("</html>");
        return sb.ToString();
    }

    private static string Escape(string value) => System.Security.SecurityElement.Escape(value) ?? string.Empty;

    /// <summary>Turns HTML5 void tags and checkbox inputs into well-formed XHTML.</summary>
    private static string ToXhtml(string html)
    {
        string result = Regex.Replace(html, @"<(br|hr|img|input)(\b[^>]*?)(?<!/)>", "<$1$2 />", RegexOptions.None, RegexTimeout);
        result = Regex.Replace(result, @"<(input\b[^>]*?)(?<!/)>(?!\s*</)", "<$1 />", RegexOptions.None, RegexTimeout);
        return result;
    }
}
