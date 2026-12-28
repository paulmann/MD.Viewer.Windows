using System.IO.Compression;
using System.Text;
using MdViewer.App;
using MdViewer.Core.Markdown;

namespace MdViewer.Tests;

/// <summary>W05: DOCX export/import (OOXML ZIP), escaping and package limits.</summary>
public static class DocxTests
{
    private const string Sample = "# Title\n\nHello **bold** and *italic* world.\n\n- one\n- two\n\n| A | B |\n|---|---|\n| 1 | 2 |\n\n```\nvar x = 1;\n```\n";

    public static void Run()
    {
        Harness.Suite("docx");

        Harness.Test("docx export is a valid zip with the required OOXML parts", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse(Sample);
            byte[] bytes = DocxExporter.ToDocx(document);
            Harness.True(bytes.Length > 200 && bytes[0] == (byte)'P' && bytes[1] == (byte)'K', "zip signature");
            using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
            Harness.True(zip.Entries.Any(e => e.FullName == "[Content_Types].xml"), "content types");
            Harness.True(zip.Entries.Any(e => e.FullName == "_rels/.rels"), "package rels");
            Harness.True(zip.Entries.Any(e => e.FullName == "word/document.xml"), "document.xml");
            Harness.True(zip.Entries.Any(e => e.FullName == "word/styles.xml"), "styles.xml");
        });

        Harness.Test("docx XML escapes text and keeps headings, lists and tables", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse("# A & B <tag>\n\nText with <script>alert(1)</script> and \"quotes\".\n\n- item\n\n| H1 | H2 |\n|---|---|\n| a | b |\n");
            byte[] bytes = DocxExporter.ToDocx(document);
            using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
            using var reader = new StreamReader(zip.GetEntry("word/document.xml")!.Open(), Encoding.UTF8);
            string xml = reader.ReadToEnd();
            Harness.Contains(xml, "A &amp; B &lt;tag&gt;", "heading escaped");
            Harness.NotContains(xml, "<tag>", "raw tag not in xml");
            Harness.NotContains(xml, "<script>", "raw script not in xml");
            Harness.Contains(xml, "Heading1", "heading style");
            Harness.Contains(xml, "<w:tbl>", "table");
            Harness.Contains(xml, "ListParagraph", "list paragraph");
        });

        Harness.Test("docx round-trip preserves heading, paragraph, list and table content", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse(Sample);
            string markdown = DocxImporter.FromDocx(DocxExporter.ToDocx(document));
            Harness.Contains(markdown, "# Title", "heading");
            Harness.Contains(markdown, "Hello", "paragraph text");
            Harness.Contains(markdown, "**bold**", "bold run");
            Harness.Contains(markdown, "*italic*", "italic run");
            Harness.Contains(markdown, "- one", "list one");
            Harness.Contains(markdown, "| A | B |", "table header");
            Harness.Contains(markdown, "| 1 | 2 |", "table row");
            Harness.Contains(markdown, "var x = 1;", "code");
        });

        Harness.Test("zip limits reject too many entries and oversized payloads", () =>
        {
            byte[] many = BuildZip(Enumerable.Range(0, DocxImporter.MaxEntries + 5).Select(i => ($"f{i}.txt", "x")));
            bool threw = false;
            try
            {
                DocxImporter.FromDocx(many);
            }
            catch (FormatException)
            {
                threw = true;
            }

            Harness.True(threw, "entry limit");

            byte[] huge = BuildZip([("word/document.xml", new string('a', (int)DocxImporter.MaxUncompressedBytes + 1024))]);
            threw = false;
            try
            {
                DocxImporter.FromDocx(huge);
            }
            catch (FormatException)
            {
                threw = true;
            }

            Harness.True(threw, "uncompressed size limit");
        });

        Harness.Test("path traversal, missing document and junk are rejected", () =>
        {
            byte[] traversal = BuildZip([("../evil.txt", "x"), ("word/document.xml", "<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body/></w:document>")]);
            Harness.True(ThrowsFormat(() => DocxImporter.FromDocx(traversal)), "traversal rejected");

            byte[] missing = BuildZip([("word/other.xml", "<x/>")]);
            Harness.True(ThrowsFormat(() => DocxImporter.FromDocx(missing)), "missing document rejected");

            Harness.True(ThrowsFormat(() => DocxImporter.FromDocx(Encoding.UTF8.GetBytes("not a zip at all"))), "junk rejected");
            Harness.True(ThrowsFormat(() => DocxImporter.FromDocx([])), "empty rejected");
        });

        Harness.Test("CLI accepts --export docx", () =>
        {
            LaunchOptions options = LaunchOptions.Parse(["doc.md", "--export", "docx"]);
            Harness.Equal("docx", options.ExportFormat ?? string.Empty, "format");
            Harness.Contains(LaunchOptions.HelpText(), "docx", "help mentions docx");
        });

        Harness.Test("docx importer rejects DTDs and external entities (MDV-016)", () =>
        {
            const string root = "<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body><w:p><w:r><w:t>";
            const string tail = "</w:t></w:r></w:p></w:body></w:document>";

            byte[] external = BuildZip([
                ("word/document.xml",
                "<?xml version=\"1.0\"?><!DOCTYPE w:document [<!ENTITY xxe SYSTEM \"file:///c:/windows/win.ini\">]>" + root + "&xxe;" + tail),
            ]);
            Harness.True(ThrowsFormat(() => DocxImporter.FromDocx(external)), "external DTD rejected");

            byte[] internalEntity = BuildZip([
                ("word/document.xml",
                "<!DOCTYPE w:document [<!ENTITY laugh \"lol\">]>" + root + "&laugh;" + tail),
            ]);
            Harness.True(ThrowsFormat(() => DocxImporter.FromDocx(internalEntity)), "internal entity rejected");

            byte[] plain = BuildZip([("word/document.xml", root + "Hello" + tail)]);
            string markdown = DocxImporter.FromDocx(plain);
            Harness.Contains(markdown, "Hello", "plain XML without DTD still imports");
        });
    }

    private static bool ThrowsFormat(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (FormatException)
        {
            return true;
        }
    }

    private static byte[] BuildZip(IEnumerable<(string Name, string Content)> entries)
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach ((string name, string content) in entries)
            {
                ZipArchiveEntry entry = zip.CreateEntry(name, CompressionLevel.NoCompression);
                using Stream s = entry.Open();
                byte[] data = Encoding.UTF8.GetBytes(content);
                s.Write(data, 0, data.Length);
            }
        }

        return stream.ToArray();
    }
}
