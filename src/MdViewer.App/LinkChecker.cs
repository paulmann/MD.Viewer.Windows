using System.Text;
using MdViewer.Core.Markdown;

namespace MdViewer.App;

/// <summary>
/// W12: offline link checker. It never opens a URL, an SMB share or a document: external
/// URLs, UNC and device paths are only classified; anchors are matched against the
/// document outline; local targets are checked with File.Exists.
/// </summary>
public static class LinkChecker
{
    public static LinkCheckReport Check(MarkdownDocument document, string? baseDirectory = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        var report = new LinkCheckReport();
        var anchors = new HashSet<string>(document.Outline.Select(h => h.Id), StringComparer.Ordinal);
        string? directory = baseDirectory;
        if (directory is null && document.FilePath is { Length: > 0 } path && !MdViewer.Core.Text.DocumentSource.IsWebUrl(path))
        {
            directory = Path.GetDirectoryName(path);
        }

        foreach ((string target, int line) in Collect(document.Blocks))
        {
            CheckTarget(target, line, anchors, directory, report);
        }

        return report;
    }

    private static IEnumerable<(string Target, int Line)> Collect(Block[] blocks)
    {
        foreach (Block block in blocks)
        {
            switch (block)
            {
                case HeadingBlock heading:
                    foreach (string target in InlineTargets(heading.Inlines))
                    {
                        yield return (target, heading.LineNumber);
                    }

                    break;
                case ParagraphBlock paragraph:
                    foreach (string target in InlineTargets(paragraph.Inlines))
                    {
                        yield return (target, paragraph.LineNumber);
                    }

                    break;
                case QuoteBlock quote:
                    foreach ((string Target, int Line) item in Collect(quote.Children))
                    {
                        yield return item;
                    }

                    break;
                case AlertBlock alert:
                    foreach ((string Target, int Line) item in Collect(alert.Children))
                    {
                        yield return item;
                    }

                    break;
                case DetailsBlock details:
                    foreach ((string Target, int Line) item in Collect(details.Children))
                    {
                        yield return item;
                    }

                    break;
                case ListBlock list:
                    foreach (ListItem listItem in list.Items)
                    {
                        foreach ((string Target, int Line) item in Collect(listItem.Children))
                        {
                            yield return item;
                        }
                    }

                    break;
                case TableBlock table:
                    foreach (string[] row in table.Rows)
                    {
                        foreach (string cell in row)
                        {
                            MarkdownDocument cellDoc = new MarkdownParser().Parse(cell, MarkdownOptions.Default);
                            foreach (Block cellBlock in cellDoc.Blocks)
                            {
                                if (cellBlock is ParagraphBlock p)
                                {
                                    foreach (string target in InlineTargets(p.Inlines))
                                    {
                                        yield return (target, table.LineNumber);
                                    }
                                }
                            }
                        }
                    }

                    break;
                case ImageBlock image:
                    yield return (image.Url, 0);
                    break;
            }
        }
    }

    private static IEnumerable<string> InlineTargets(Inline[] inlines)
    {
        foreach (Inline inline in inlines)
        {
            switch (inline)
            {
                case LinkInline link:
                    yield return link.Url;
                    foreach (string child in InlineTargets(link.Children))
                    {
                        yield return child;
                    }

                    break;
                case StyledInline styled:
                    foreach (string child in InlineTargets(styled.Children))
                    {
                        yield return child;
                    }

                    break;
                case ImageInline image:
                    yield return image.Url;
                    break;
            }
        }
    }

    private static void CheckTarget(string target, int line, HashSet<string> anchors, string? directory, LinkCheckReport report)
    {
        string value = (target ?? string.Empty).Trim();
        if (value.Length == 0)
        {
            return;
        }

        if (value.StartsWith('#'))
        {
            string id = value[1..];
            bool ok;
            try
            {
                ok = id.Length == 0 || anchors.Contains(id) || anchors.Contains(Uri.UnescapeDataString(id));
            }
            catch
            {
                ok = anchors.Contains(id);
            }

            report.Items.Add(new LinkCheckItem(value, "anchor", !ok, line));
            return;
        }

        if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("ftp://", StringComparison.OrdinalIgnoreCase))
        {
            report.Items.Add(new LinkCheckItem(value, "external", false, line));
            return;
        }

        if (value.StartsWith('\\')
            || value.Replace('\\', '/').StartsWith("//", StringComparison.Ordinal))
        {
            report.Items.Add(new LinkCheckItem(value, "unc", false, line));
            return;
        }

        if (value.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        {
            report.Items.Add(new LinkCheckItem(value, "external", false, line));
            return;
        }

        string pathPart = value;
        int hash = pathPart.IndexOf('#');
        if (hash >= 0)
        {
            pathPart = pathPart[..hash];
        }

        int query = pathPart.IndexOf('?');
        if (query >= 0)
        {
            pathPart = pathPart[..query];
        }

        if (pathPart.Length == 0)
        {
            report.Items.Add(new LinkCheckItem(value, "anchor", false, line));
            return;
        }

        if (MdViewer.Core.Text.PathGuard.IsDevicePath(pathPart) || IsDeviceName(pathPart))
        {
            report.Items.Add(new LinkCheckItem(value, "device", false, line));
            return;
        }

        string? resolved = null;
        try
        {
            if (Path.IsPathRooted(pathPart))
            {
                resolved = Path.GetFullPath(pathPart);
            }
            else if (directory is not null)
            {
                resolved = Path.GetFullPath(Path.Combine(directory, pathPart));
            }
        }
        catch
        {
            resolved = null;
        }

        bool exists = resolved is not null && File.Exists(resolved);
        report.Items.Add(new LinkCheckItem(value, "file", !exists, line));
    }

    private static bool IsDeviceName(string path)
    {
        string name = Path.GetFileName(path.Replace('/', '\\')).Trim();
        if (name.Length == 0)
        {
            return false;
        }

        string stem = Path.GetFileNameWithoutExtension(name).ToUpperInvariant();
        if (stem is "CON" or "PRN" or "AUX" or "NUL")
        {
            return true;
        }

        if (stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal))
            && char.IsDigit(stem[3]) && stem[3] != '0')
        {
            return true;
        }

        return false;
    }
}

/// <summary>W12: the CLI entry point behind --check-links (0 ok, 1 broken links, 2 usage/read error).</summary>
public static class LinkCheckCommand
{
    public static int Run(string? path, out string report)
    {
        report = string.Empty;
        if (string.IsNullOrWhiteSpace(path))
        {
            report = "error: --check-links needs a local Markdown file";
            return 2;
        }

        if (MdViewer.Core.Text.DocumentSource.IsWebUrl(path))
        {
            report = "error: --check-links works offline on local files only";
            return 2;
        }

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(path);
        }
        catch (Exception ex)
        {
            report = "error: " + ex.Message;
            return 2;
        }

        if (!File.Exists(fullPath))
        {
            report = $"error: file not found: {path}";
            return 2;
        }

        string text;
        try
        {
            text = File.ReadAllText(fullPath, Encoding.UTF8);
        }
        catch (Exception ex)
        {
            report = "error: cannot read " + path + ": " + ex.Message;
            return 2;
        }

        MarkdownDocument document = new MarkdownParser().Parse(text, MarkdownOptions.Default, fullPath);
        LinkCheckReport result = LinkChecker.Check(document, Path.GetDirectoryName(fullPath));
        var sb = new StringBuilder();
        foreach (LinkCheckItem item in result.Items)
        {
            string state = item.Broken ? "BROKEN" : "ok";
            sb.AppendLine($"{(item.Broken ? "BROKEN" : "ok"),-6} {item.Kind,-8} {item.Target} (line {item.Line})");
        }

        sb.Append(result.HasBroken ? $"broken links: {result.BrokenCount}" : "all links ok");
        report = sb.ToString();
        return result.HasBroken ? 1 : 0;
    }
}

public sealed record LinkCheckItem(string Target, string Kind, bool Broken, int Line);

public sealed class LinkCheckReport
{
    public List<LinkCheckItem> Items { get; } = [];

    public int BrokenCount => Items.Count(i => i.Broken);

    public bool HasBroken => BrokenCount > 0;

    public int ExternalCount => Items.Count(i => i.Kind is "external" or "unc" or "device");
}
