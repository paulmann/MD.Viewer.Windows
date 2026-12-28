using System.Net;
using System.Text;

namespace MdViewer.Core.Markdown;

/// <summary>
/// W04: converts CF_HTML clipboard fragments (and ordinary HTML) to Markdown.
/// Script/style/head content is dropped; URLs pass through InlineParser.SanitizeUrl;
/// input, node count and output are bounded so a hostile clipboard cannot stall the editor.
/// </summary>
public static class HtmlToMarkdown
{
    public const int MaxInputChars = 200_000;
    public const int MaxNodes = 5_000;
    public const int MaxOutputChars = 400_000;

    private static readonly string[] DroppedElements = ["script", "style", "head", "iframe", "object", "embed", "noscript", "template", "svg", "math"];

    public static string Convert(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return string.Empty;
        }

        string input = html!.Length > MaxInputChars ? html[..MaxInputChars] : html;
        input = StripDroppedElements(input);
        var output = new StringBuilder();
        var links = new Stack<(int Start, string Href)>();
        var lists = new Stack<(bool Ordered, int Counter)>();
        var pre = new StringBuilder();
        bool inPre = false;
        int nodes = 0;
        int i = 0;

        while (i < input.Length)
        {
            if (nodes >= MaxNodes || output.Length >= MaxOutputChars)
            {
                break;
            }

            char c = input[i];
            if (c != '<')
            {
                int next = input.IndexOf('<', i);
                if (next < 0)
                {
                    next = input.Length;
                }

                string chunk = input[i..next];
                i = next;
                if (inPre)
                {
                    pre.Append(WebUtility.HtmlDecode(chunk));
                }
                else
                {
                    AppendText(output, WebUtility.HtmlDecode(chunk));
                }

                nodes++;
                continue;
            }

            int end = input.IndexOf('>', i + 1);
            if (end < 0)
            {
                break;
            }

            string tag = input[(i + 1)..end].Trim();
            i = end + 1;
            nodes++;
            if (tag.Length == 0 || tag[0] == '!')
            {
                continue;
            }

            bool closing = tag[0] == '/';
            string body = closing ? tag[1..].Trim() : tag;
            int nameEnd = 0;
            while (nameEnd < body.Length && char.IsLetterOrDigit(body[nameEnd]))
            {
                nameEnd++;
            }

            string name = body[..nameEnd].ToLowerInvariant();
            string attributes = body[nameEnd..];
            bool selfClosing = attributes.TrimEnd().EndsWith('/') || name is "br" or "img" or "hr" or "meta" or "link" or "input";

            if (inPre)
            {
                if (name == "pre" && closing)
                {
                    inPre = false;
                    EnsureBlankLine(output);
                    output.Append("```\n").Append(pre.ToString().Trim('\n', '\r')).Append("\n```");
                    EnsureBlankLine(output);
                    pre.Clear();
                }

                continue;
            }

            if (closing)
            {
                switch (name)
                {
                    case "a":
                        if (links.Count > 0)
                        {
                            (int start, string href) = links.Pop();
                            CloseLink(output, start, href);
                        }

                        break;
                    case "strong" or "b":
                        output.Append("**");
                        break;
                    case "em" or "i":
                        output.Append('*');
                        break;
                    case "code":
                        output.Append('`');
                        break;
                    case "del" or "s" or "strike":
                        output.Append("~~");
                        break;
                    case "h1" or "h2" or "h3" or "h4" or "h5" or "h6" or "p" or "div" or "section" or "article" or "tr" or "table":
                        EnsureBlankLine(output);
                        break;
                    case "li":
                        output.Append('\n');
                        break;
                    case "ul" or "ol":
                        if (lists.Count > 0)
                        {
                            lists.Pop();
                        }

                        EnsureNewLine(output);
                        break;
                }

                continue;
            }

            switch (name)
            {
                case "pre":
                    inPre = true;
                    pre.Clear();
                    break;
                case "h1" or "h2" or "h3" or "h4" or "h5" or "h6":
                    EnsureBlankLine(output);
                    output.Append('#', name[1] - '0').Append(' ');
                    break;
                case "p" or "div" or "section" or "article" or "table" or "tr":
                    EnsureBlankLine(output);
                    break;
                case "br":
                    output.Append('\n');
                    break;
                case "hr":
                    EnsureBlankLine(output);
                    output.Append("---");
                    EnsureBlankLine(output);
                    break;
                case "strong" or "b":
                    output.Append("**");
                    break;
                case "em" or "i":
                    output.Append('*');
                    break;
                case "code":
                    output.Append('`');
                    break;
                case "del" or "s" or "strike":
                    output.Append("~~");
                    break;
                case "blockquote":
                    EnsureBlankLine(output);
                    break;
                case "ul" or "ol":
                    EnsureNewLine(output);
                    lists.Push((name == "ol", 0));
                    break;
                case "li":
                    {
                        EnsureNewLine(output);
                        if (lists.Count > 0)
                        {
                            (bool ordered, int counter) = lists.Pop();
                            if (ordered)
                            {
                                counter++;
                                output.Append(counter).Append(". ");
                            }
                            else
                            {
                                output.Append("- ");
                            }

                            lists.Push((ordered, counter));
                        }
                        else
                        {
                            output.Append("- ");
                        }

                        break;
                    }

                case "a":
                    {
                        string href = ExtractAttribute(attributes, "href");
                        links.Push((output.Length, href));
                        break;
                    }

                case "img":
                    {
                        string src = ExtractAttribute(attributes, "src");
                        string alt = ExtractAttribute(attributes, "alt");
                        string url = SafeTarget(src, allowDataImage: true);
                        if (url.Length > 0)
                        {
                            output.Append("![").Append(alt).Append("](").Append(url).Append(')');
                        }

                        break;
                    }

                case "td" or "th":
                    output.Append(' ');
                    break;
            }

            _ = selfClosing;
        }

        if (inPre)
        {
            EnsureBlankLine(output);
            output.Append("```\n").Append(pre.ToString().Trim('\n', '\r')).Append("\n```");
            EnsureBlankLine(output);
        }

        while (links.Count > 0)
        {
            (int start, string href) = links.Pop();
            CloseLink(output, start, href);
        }

        string result = output.ToString().Replace("\r\n", "\n").Replace('\r', '\n');
        var normalized = new StringBuilder(result.Length);
        int blank = 0;
        foreach (char ch in result)
        {
            if (ch == '\n')
            {
                blank++;
                if (blank > 2)
                {
                    continue;
                }
            }
            else if (!char.IsWhiteSpace(ch))
            {
                blank = 0;
            }

            normalized.Append(ch);
        }

        string text = normalized.ToString().Trim();
        return text.Length > MaxOutputChars ? text[..MaxOutputChars] : text;
    }

    /// <summary>W04: true when a URL may be kept as a Markdown link or image target.</summary>
    public static bool IsSafeUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        // MDV-015: browsers strip control characters before parsing a scheme, so
        // "java\tscript:x" and "java\nscript:x" must be judged as "javascript:x".
        var cleaned = new StringBuilder(url.Length);
        foreach (char c in url)
        {
            if (c > '\u001F' && c != '\u007F')
            {
                cleaned.Append(c);
            }
        }

        string value = cleaned.ToString().Trim();
        if (value.Length == 0)
        {
            return false;
        }

        // Backslash targets are UNC shares or mixed-slash protocol-relative forms.
        if (value.StartsWith('\\')
            || value.StartsWith("//", StringComparison.Ordinal)
            || value.StartsWith("/\\", StringComparison.Ordinal))
        {
            return false;
        }

        if (value.StartsWith('#'))
        {
            return true;
        }

        int colon = value.IndexOf(':');
        if (colon <= 0)
        {
            return true;
        }

        // A colon that follows the first path, query or fragment delimiter belongs
        // to the relative target ("search?q=a:b", "docs/page.md#sec:1").
        string prefix = value[..colon];
        if (prefix.IndexOfAny(['/', '?', '#']) >= 0)
        {
            return true;
        }

        // MDV-015: a backslash or whitespace in the prefix means a disguised scheme
        // ("java\script:x", "java script:x"); only the four known schemes may pass.
        foreach (char c in prefix)
        {
            if (c == '\\' || char.IsWhiteSpace(c))
            {
                return false;
            }
        }

        return prefix.ToLowerInvariant() is "http" or "https" or "mailto" or "ftp";
    }

    private static void CloseLink(StringBuilder output, int start, string href)
    {
        if (start < 0 || start > output.Length)
        {
            return;
        }

        string label = output.ToString(start, output.Length - start).Trim();
        output.Length = start;
        string url = SafeTarget(href, allowDataImage: false);
        if (label.Length == 0)
        {
            return;
        }

        if (url.Length == 0)
        {
            output.Append(label);
            return;
        }

        output.Append('[').Append(label).Append("](").Append(url).Append(')');
    }

    // MDV-015: pasted HTML goes through the same URL policy as IsSafeUrl, so UNC
    // shares, mixed-slash forms ("/\server") and protocol-relative targets never
    // reach the Markdown buffer. Images may still carry the raster data URIs that
    // InlineParser.SanitizeUrl already allows for them.
    private static string SafeTarget(string href, bool allowDataImage)
    {
        string url = InlineParser.SanitizeUrl(href);
        if (url.Length == 0)
        {
            return string.Empty;
        }

        if (IsSafeUrl(url))
        {
            return url;
        }

        return allowDataImage && url.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase)
            ? url
            : string.Empty;
    }

    private static void AppendText(StringBuilder output, string text)
    {
        if (text.Length == 0)
        {
            return;
        }

        bool lastSpace = output.Length > 0 && (output[^1] == ' ' || output[^1] == '\n');
        var sb = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            if (char.IsWhiteSpace(c))
            {
                if (!lastSpace)
                {
                    sb.Append(' ');
                    lastSpace = true;
                }
            }
            else
            {
                sb.Append(c);
                lastSpace = false;
            }
        }

        output.Append(sb);
    }

    private static void EnsureNewLine(StringBuilder output)
    {
        if (output.Length == 0)
        {
            return;
        }

        if (output[^1] != '\n')
        {
            output.Append('\n');
        }
    }

    private static void EnsureBlankLine(StringBuilder output)
    {
        if (output.Length == 0)
        {
            return;
        }

        int length = output.Length;
        while (length > 0 && output[length - 1] == ' ')
        {
            length--;
        }

        if (length == 0)
        {
            return;
        }

        if (output[length - 1] != '\n')
        {
            output.Append("\n\n");
        }
        else if (length < 2 || output[length - 2] != '\n')
        {
            output.Append('\n');
        }
    }

    private static string StripDroppedElements(string html)
    {
        var sb = new StringBuilder(html.Length);
        int i = 0;
        while (i < html.Length)
        {
            int open = html.IndexOf('<', i);
            if (open < 0)
            {
                sb.Append(html, i, html.Length - i);
                break;
            }

            sb.Append(html, i, open - i);
            if (html.AsSpan(open).StartsWith("<!--"))
            {
                int commentEnd = html.IndexOf("-->", open + 4, StringComparison.Ordinal);
                i = commentEnd < 0 ? html.Length : commentEnd + 3;
                continue;
            }

            bool dropped = false;
            foreach (string element in DroppedElements)
            {
                int nameStart = open + 1;
                if (nameStart + element.Length > html.Length)
                {
                    continue;
                }

                if (!html.AsSpan(nameStart, element.Length).Equals(element, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                int after = nameStart + element.Length;
                if (after < html.Length && (char.IsLetterOrDigit(html[after]) || html[after] == '-'))
                {
                    continue;
                }

                int tagEnd = html.IndexOf('>', after);
                if (tagEnd < 0)
                {
                    continue;
                }

                string close = "</" + element;
                int closeStart = html.IndexOf(close, tagEnd + 1, StringComparison.OrdinalIgnoreCase);
                if (closeStart < 0)
                {
                    i = html.Length;
                }
                else
                {
                    int closeEnd = html.IndexOf('>', closeStart + 2);
                    i = closeEnd < 0 ? html.Length : closeEnd + 1;
                }

                dropped = true;
                break;
            }

            if (!dropped)
            {
                sb.Append('<');
                i = open + 1;
            }
        }

        return sb.ToString();
    }

    private static string ExtractAttribute(string attributes, string name)
    {
        int i = 0;
        while (i < attributes.Length)
        {
            while (i < attributes.Length && !char.IsLetter(attributes[i]))
            {
                i++;
            }

            int start = i;
            while (i < attributes.Length && (char.IsLetterOrDigit(attributes[i]) || attributes[i] is '-' or '_' or ':'))
            {
                i++;
            }

            if (i == start)
            {
                break;
            }

            string key = attributes[start..i];
            while (i < attributes.Length && char.IsWhiteSpace(attributes[i]))
            {
                i++;
            }

            if (i >= attributes.Length || attributes[i] != '=')
            {
                continue;
            }

            i++;
            while (i < attributes.Length && char.IsWhiteSpace(attributes[i]))
            {
                i++;
            }

            if (i >= attributes.Length)
            {
                break;
            }

            char quote = attributes[i];
            string value;
            if (quote == '"' || quote == '\'')
            {
                i++;
                int close = attributes.IndexOf(quote, i);
                if (close < 0)
                {
                    value = attributes[i..];
                    i = attributes.Length;
                }
                else
                {
                    value = attributes[i..close];
                    i = close + 1;
                }
            }
            else
            {
                int valueStart = i;
                while (i < attributes.Length && !char.IsWhiteSpace(attributes[i]))
                {
                    i++;
                }

                value = attributes[valueStart..i];
            }

            if (string.Equals(key, name, StringComparison.OrdinalIgnoreCase))
            {
                return WebUtility.HtmlDecode(value).Trim();
            }
        }

        return string.Empty;
    }
}
