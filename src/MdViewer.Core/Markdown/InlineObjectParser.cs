using System.Text;

namespace MdViewer.Core.Markdown;

/// <summary>Kind of an inline Markdown object that has separately editable parts.</summary>
public enum InlineObjectKind
{
    Link,
    Image,
    Badge,
}

internal enum MarkdownLineKind
{
    Blank,
    Content,
    FenceOpen,
    FenceClose,
    FenceBody,
    IndentedCode,
    MathBody,
    HtmlBody,
}

internal readonly record struct MarkdownLineState(
    MarkdownLineKind Kind,
    int ContentEnd,
    int ContentStart,
    int HeadingMarkerLength,
    int ListMarkerStart,
    int ListMarkerLength,
    int QuoteStart,
    int QuoteLength,
    bool LeafBlock = false,
    int QuoteDepth = 0);

internal readonly record struct MarkdownLineSpan(int Start, int End, MarkdownLineState State);

/// <summary>
/// Finds inline links, images and linked images (badges) in Markdown source and
/// split them into link text, image description, destination addresses and titles.
/// The parser is forgiving: anything malformed is simply not treated as an object.
/// </summary>
public static class InlineObjectParser
{
    /// <summary>Returns every top-level inline object in <paramref name="text"/>, left to right.</summary>
    public static List<InlineObject> FindAll(string text)
    {
        var objects = new List<InlineObject>();
        if (string.IsNullOrEmpty(text))
        {
            return objects;
        }

        List<MarkdownLineSpan> spans = MarkdownLineMap.Scan(text);
        int lineIndex = 0;
        while (lineIndex < spans.Count)
        {
            MarkdownLineSpan line = spans[lineIndex];
            if (line.State.Kind != MarkdownLineKind.Content)
            {
                lineIndex++;
                continue;
            }

            int lastLine = MarkdownLineMap.InlineFlowEnd(spans, lineIndex);
            var flow = new MarkdownInlineFlow(text, spans, lineIndex, lastLine);
            string flowText = flow.Text;
            HashSet<int>? linkStarts = LinkBracketStarts(flowText, 0, flowText.Length);
            int i = 0;
            while (i < flowText.Length)
            {
                char c = flowText[i];
                if (c == '\\')
                {
                    i += 2;
                    continue;
                }

                if (c == '`')
                {
                    int run = 1;
                    while (i + run < flowText.Length && flowText[i + run] == '`')
                    {
                        run++;
                    }

                    int close = FindBacktickRun(flowText, i + run, flowText.Length, run);
                    i = close < 0 ? i + run : close + run;
                    continue;
                }

                if ((c == '[' && linkStarts?.Contains(i) == true)
                    || (c == '!' && i + 1 < flowText.Length && flowText[i + 1] == '[' && linkStarts?.Contains(i + 1) == true))
                {
                    if (TryParseAt(flowText, i, flowText.Length, out InlineObject? obj) && obj is not null)
                    {
                        objects.Add(MapToRaw(obj, flow));
                        i = obj.Start + obj.Length;
                        continue;
                    }
                }

                i++;
            }

            lineIndex = lastLine + 1;
        }

        return objects;
    }

    /// <summary>Returns the outermost inline object covering <paramref name="offset"/>, if any.</summary>
    public static InlineObject? FindAt(string text, int offset)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        offset = Math.Clamp(offset, 0, text.Length);
        return FindAt(FindAll(text), offset);
    }

    private static InlineObject MapToRaw(InlineObject logical, MarkdownInlineFlow flow)
    {
        InlineObject result = logical.Clone();
        int start = flow.RawPosition(logical.Start);
        int end = flow.RawPosition(logical.Start + logical.Length);
        result.Start = start;
        result.Length = end - start;
        result.LinkTextStart = MapSpanStart(flow, logical.LinkTextStart);
        result.LinkTextLength = MapSpanLength(flow, logical.LinkTextStart, logical.LinkTextLength);
        result.LinkUrlStart = MapSpanStart(flow, logical.LinkUrlStart);
        result.LinkUrlLength = MapSpanLength(flow, logical.LinkUrlStart, logical.LinkUrlLength);
        result.LinkTitleStart = MapSpanStart(flow, logical.LinkTitleStart);
        result.LinkTitleLength = MapSpanLength(flow, logical.LinkTitleStart, logical.LinkTitleLength);
        result.ImageAltStart = MapSpanStart(flow, logical.ImageAltStart);
        result.ImageAltLength = MapSpanLength(flow, logical.ImageAltStart, logical.ImageAltLength);
        result.ImageUrlStart = MapSpanStart(flow, logical.ImageUrlStart);
        result.ImageUrlLength = MapSpanLength(flow, logical.ImageUrlStart, logical.ImageUrlLength);
        result.ImageTitleStart = MapSpanStart(flow, logical.ImageTitleStart);
        result.ImageTitleLength = MapSpanLength(flow, logical.ImageTitleStart, logical.ImageTitleLength);
        result.ContinuationPrefixes = flow.ContinuationPrefixes(logical.Start, logical.Length);
        return result;
    }

    private static int MapSpanStart(MarkdownInlineFlow flow, int logicalStart) =>
        logicalStart < 0 ? -1 : flow.RawPosition(logicalStart);

    private static int MapSpanLength(MarkdownInlineFlow flow, int logicalStart, int logicalLength) =>
        logicalStart < 0 || logicalLength <= 0
            ? 0
            : flow.RawPosition(logicalStart + logicalLength) - flow.RawPosition(logicalStart);

    /// <summary>Returns the outermost object covering <paramref name="offset"/> in an already parsed list.</summary>
    public static InlineObject? FindAt(IReadOnlyList<InlineObject> objects, int offset)
    {
        InlineObject? best = null;
        foreach (InlineObject obj in objects)
        {
            if (offset >= obj.Start && offset < obj.Start + obj.Length)
            {
                if (best is null || obj.Start < best.Start || (obj.Start == best.Start && obj.Length > best.Length))
                {
                    best = obj;
                }
            }
        }

        return best;
    }

    /// <summary>Parses a link, image or badge beginning exactly at <paramref name="start"/>.</summary>
    public static bool TryParseAt(string text, int start, int limit, out InlineObject? result)
    {
        result = null;
        if (string.IsNullOrEmpty(text) || start < 0 || start >= limit || limit > text.Length)
        {
            return false;
        }

        if (text[start] == '!' && start + 1 < limit && text[start + 1] == '[')
        {
            return TryParseImage(text, start, limit, out result);
        }

        if (text[start] == '[')
        {
            return TryParseLink(text, start, limit, out result);
        }

        return false;
    }

    internal static string UnescapeLabel(string value)
    {
        if (!value.Contains('\\') && !value.Contains('`'))
        {
            return value;
        }

        var sb = new StringBuilder(value.Length);
        for (int i = 0; i < value.Length; i++)
        {
            if (value[i] == '`')
            {
                int run = 1;
                while (i + run < value.Length && value[i + run] == '`')
                {
                    run++;
                }

                int close = FindBacktickRun(value, i + run, value.Length, run);
                if (close >= 0)
                {
                    sb.Append(value, i, close + run - i);
                    i = close + run - 1;
                    continue;
                }
            }

            if (value[i] == '\\' && i + 1 < value.Length && IsEscapable(value[i + 1]))
            {
                sb.Append(value[++i]);
                continue;
            }

            sb.Append(value[i]);
        }

        return sb.ToString();
    }

    internal static bool IsEscapable(char c) =>
        c is '\\' or '"' or '\'' or '(' or ')' or '[' or ']' or '<' or '>' or '`' or '!' or '#' or '$' or '%' or '&'
            or '*' or '+' or ',' or '-' or '.' or '/' or ':' or ';' or '=' or '?' or '@' or '^' or '_' or '{' or '|'
            or '}' or '~';

    /// <summary>Finds opening brackets whose matching close is followed by '(' in the inline flow.</summary>
    internal static HashSet<int>? LinkBracketStarts(string text, int lineStart, int lineEnd)
    {
        var stack = new Stack<int>();
        HashSet<int>? starts = null;
        for (int i = lineStart; i < lineEnd; i++)
        {
            char c = text[i];
            if (c == '\\')
            {
                i++;
                continue;
            }

            if (c == '`')
            {
                int run = 1;
                while (i + run < lineEnd && text[i + run] == '`')
                {
                    run++;
                }

                int close = FindBacktickRun(text, i + run, lineEnd, run);
                i = close >= 0 ? close + run - 1 : i + run - 1;
                continue;
            }

            if (c == '[')
            {
                stack.Push(i);
            }
            else if (c == ']' && stack.Count > 0)
            {
                int open = stack.Pop();
                if (i + 1 < lineEnd && text[i + 1] == '(')
                {
                    starts ??= [];
                    starts.Add(open);
                }
            }
        }

        return starts;
    }

    private static bool TryParseImage(string text, int start, int limit, out InlineObject? result)
    {
        result = null;
        int bracket = start + 1;
        int close = FindClosingBracket(text, bracket, limit);
        if (close < 0 || close + 1 >= limit || text[close + 1] != '(')
        {
            return false;
        }

        if (!TryParseTail(
            text,
            close + 1,
            limit,
            out string url,
            out int urlStart,
            out int urlLength,
            out string title,
            out int titleStart,
            out int titleLength,
            out bool angleBrackets,
            out int end))
        {
            return false;
        }

        int altStart = bracket + 1;
        result = new InlineObject
        {
            Kind = InlineObjectKind.Image,
            Start = start,
            Length = end - start,
            ImageAlt = UnescapeLabel(text[altStart..close]),
            ImageAltSource = text[altStart..close],
            ImageAltStart = altStart,
            ImageAltLength = close - altStart,
            ImageUrl = url,
            ImageUrlStart = urlStart,
            ImageUrlLength = urlLength,
            ImageUrlAngleBracketed = angleBrackets,
            ImageTitle = title,
            ImageTitleStart = titleStart,
            ImageTitleLength = titleLength,
        };
        return true;
    }

    private static bool TryParseLink(string text, int start, int limit, out InlineObject? result)
    {
        result = null;
        int close = FindClosingBracket(text, start, limit);
        if (close < 0 || close + 1 >= limit || text[close + 1] != '(')
        {
            return false;
        }

        if (!TryParseTail(
            text,
            close + 1,
            limit,
            out string url,
            out int urlStart,
            out int urlLength,
            out string title,
            out int titleStart,
            out int titleLength,
            out bool angleBrackets,
            out int end))
        {
            return false;
        }

        int labelStart = start + 1;
        int labelLength = close - labelStart;

        // A link whose whole label is one image is a badge: keep the image parts
        // separate from the link target so both can be edited and coloured.
        if (labelStart + 1 < close && text[labelStart] == '!' && text[labelStart + 1] == '[')
        {
            if (TryParseImage(text, labelStart, close, out InlineObject? image) && image is not null
                && image.Start + image.Length == close)
            {
                image.Kind = InlineObjectKind.Badge;
                image.LinkUrl = url;
                image.LinkUrlStart = urlStart;
                image.LinkUrlLength = urlLength;
                image.LinkTitle = title;
                image.LinkTitleStart = titleStart;
                image.LinkTitleLength = titleLength;
                image.LinkUrlAngleBracketed = angleBrackets;
                image.Start = start;
                image.Length = end - start;
                result = image;
                return true;
            }
        }

        result = new InlineObject
        {
            Kind = InlineObjectKind.Link,
            Start = start,
            Length = end - start,
            LinkText = UnescapeLabel(text[labelStart..close]),
            LinkTextSource = text[labelStart..close],
            LinkTextStart = labelStart,
            LinkTextLength = labelLength,
            LinkUrl = url,
            LinkUrlStart = urlStart,
            LinkUrlLength = urlLength,
            LinkUrlAngleBracketed = angleBrackets,
            LinkTitle = title,
            LinkTitleStart = titleStart,
            LinkTitleLength = titleLength,
        };
        return true;
    }

    /// <summary>Parses <c>(destination "title")</c> starting at the '(' character.</summary>
    private static bool TryParseTail(
        string text,
        int openParen,
        int limit,
        out string url,
        out int urlStart,
        out int urlLength,
        out string title,
        out int titleStart,
        out int titleLength,
        out bool angleBrackets,
        out int end)
    {
        url = string.Empty;
        urlStart = -1;
        urlLength = 0;
        title = string.Empty;
        titleStart = -1;
        titleLength = 0;
        angleBrackets = false;
        end = openParen;

        int p = openParen + 1;
        int beforeWhitespace = p;
        SkipWhitespace(text, ref p, limit);
        if (p >= limit)
        {
            return false;
        }

        // `[x]( "Title")`: an omitted destination followed by a title.
        if (p > beforeWhitespace && text[p] is '"' or '\'' or '(')
        {
            int quoteStart = p;
            if (FindTitleClose(text, p, limit, out int q))
            {
                int afterQuote = q + 1;
                SkipWhitespace(text, ref afterQuote, limit);
                if (afterQuote < limit && text[afterQuote] == ')')
                {
                    url = string.Empty;
                    urlStart = -1;
                    urlLength = 0;
                    angleBrackets = false;
                    titleStart = quoteStart;
                    titleLength = q - quoteStart + 1;
                    title = Unescape(text[(quoteStart + 1)..q]);
                    end = afterQuote + 1;
                    return true;
                }
            }
        }

        if (text[p] == '<')
        {
            int start = p + 1;
            p++;
            while (p < limit && text[p] != '>' && text[p] != '\n' && text[p] != '\r')
            {
                if (text[p] == '\\' && p + 1 < limit)
                {
                    p++;
                }

                p++;
            }

            if (p >= limit || text[p] != '>')
            {
                return false;
            }

            urlStart = start;
            urlLength = p - start;
            url = UnescapeDestination(text[start..p]);
            angleBrackets = true;
            p++;
        }
        else
        {
            int start = p;
            int depth = 0;
            while (p < limit)
            {
                char c = text[p];
                if (c == '\\' && p + 1 < limit)
                {
                    p += 2;
                    continue;
                }

                if (c == '(')
                {
                    depth++;
                    p++;
                    continue;
                }

                if (c == ')')
                {
                    if (depth == 0)
                    {
                        break;
                    }

                    depth--;
                    p++;
                    continue;
                }

                if (char.IsWhiteSpace(c))
                {
                    break;
                }

                p++;
            }

            if (p <= start)
            {
                // Empty destination is valid Markdown: [x]() or [x]( ).
                urlStart = -1;
                urlLength = 0;
                url = string.Empty;
            }
            else
            {
                urlStart = start;
                urlLength = p - start;
                url = UnescapeDestination(text[start..p]);
            }
        }

        SkipWhitespace(text, ref p, limit);
        if (p < limit && text[p] is '"' or '\'' or '(' && p > urlStart + urlLength)
        {
            if (!FindTitleClose(text, p, limit, out int closeIndex))
            {
                return false;
            }

            int quoteStart = p;
            titleStart = quoteStart;
            titleLength = closeIndex - quoteStart + 1;
            title = Unescape(text[(quoteStart + 1)..closeIndex]);
            p = closeIndex + 1;
            SkipWhitespace(text, ref p, limit);
        }

        if (p >= limit || text[p] != ')')
        {
            return false;
        }

        end = p + 1;
        return true;
    }

    /// <summary>
    /// Finds the closing delimiter of a link title: matching quote or, for a
    /// parenthesized title, the balancing parenthesis (nested pairs allowed).
    /// </summary>
    private static bool FindTitleClose(string text, int openerIndex, int limit, out int closeIndex)
    {
        closeIndex = -1;
        if (openerIndex >= limit)
        {
            return false;
        }

        char opener = text[openerIndex];
        if (opener == '(')
        {
            int depth = 0;
            for (int i = openerIndex; i < limit; i++)
            {
                char c = text[i];
                if (c == '\\' && i + 1 < limit)
                {
                    i++;
                    continue;
                }

                if (c == '(')
                {
                    depth++;
                    continue;
                }

                if (c == ')')
                {
                    depth--;
                    if (depth == 0)
                    {
                        closeIndex = i;
                        return true;
                    }
                }
            }

            return false;
        }

        if (opener is not ('"' or '\''))
        {
            return false;
        }

        for (int i = openerIndex + 1; i < limit; i++)
        {
            char c = text[i];
            if (c == '\\' && i + 1 < limit)
            {
                i++;
                continue;
            }

            if (c == opener)
            {
                closeIndex = i;
                return true;
            }
        }

        return false;
    }

    private static string Unescape(string value)
    {
        if (!value.Contains('\\'))
        {
            return value;
        }

        var sb = new StringBuilder(value.Length);
        for (int i = 0; i < value.Length; i++)
        {
            if (value[i] == '\\' && i + 1 < value.Length && IsEscapable(value[i + 1]))
            {
                sb.Append(value[++i]);
                continue;
            }

            sb.Append(value[i]);
        }

        return sb.ToString();
    }

    private static string UnescapeDestination(string value)
    {
        if (!value.Contains('\\'))
        {
            return value;
        }

        var sb = new StringBuilder(value.Length);
        for (int i = 0; i < value.Length; i++)
        {
            if (value[i] == '\\' && i + 1 < value.Length && IsEscapable(value[i + 1]))
            {
                sb.Append(value[++i]);
                continue;
            }

            sb.Append(value[i]);
        }

        return sb.ToString();
    }

    private static void SkipWhitespace(string text, ref int index, int limit)
    {
        while (index < limit && (text[index] == ' ' || text[index] == '\t'))
        {
            index++;
        }
    }

    private static int FindClosingBracket(string text, int openBracket, int limit)
    {
        int depth = 0;
        for (int i = openBracket; i < limit; i++)
        {
            char c = text[i];
            if (c == '\\')
            {
                i++;
                continue;
            }

            if (c == '`')
            {
                int run = 1;
                while (i + run < limit && text[i + run] == '`')
                {
                    run++;
                }

                int close = FindBacktickRun(text, i + run, limit, run);
                i = close >= 0 ? close + run - 1 : i + run - 1;
                continue;
            }

            if (c == '[')
            {
                depth++;
            }
            else if (c == ']')
            {
                depth--;
                if (depth == 0)
                {
                    return i;
                }
            }
        }

        return -1;
    }

    /// <summary>Finds a closing backtick run of exactly <paramref name="run"/> characters.</summary>
    internal static int FindBacktickRun(string text, int from, int limit, int run)
    {
        int i = from;
        while (i < limit)
        {
            if (text[i] != '`')
            {
                i++;
                continue;
            }

            int count = 1;
            while (i + count < limit && text[i + count] == '`')
            {
                count++;
            }

            if (count == run)
            {
                return i;
            }

            i += count;
        }

        return -1;
    }
}

/// <summary>
/// One inline Markdown object (link, image or a linked image / badge) with its
/// editable parts and the source spans those parts occupy.
/// </summary>
public sealed class InlineObject
{
    public InlineObjectKind Kind { get; set; }

    /// <summary>Offset of the whole construct in the source text.</summary>
    public int Start { get; set; }

    /// <summary>Length of the whole construct in the source text.</summary>
    public int Length { get; set; }

    public string LinkText { get; set; } = string.Empty;

    public string LinkUrl { get; set; } = string.Empty;

    public string LinkTitle { get; set; } = string.Empty;

    public string ImageAlt { get; set; } = string.Empty;

    public string ImageUrl { get; set; } = string.Empty;

    public string ImageTitle { get; set; } = string.Empty;

    // Source spans (relative to the document text) used by syntax colouring.
    public int LinkTextStart { get; set; } = -1;

    public int LinkTextLength { get; set; }

    public int LinkUrlStart { get; set; } = -1;

    public int LinkUrlLength { get; set; }

    public int LinkTitleStart { get; set; } = -1;

    public int LinkTitleLength { get; set; }

    public int ImageAltStart { get; set; } = -1;

    public int ImageAltLength { get; set; }

    public int ImageUrlStart { get; set; } = -1;

    public int ImageUrlLength { get; set; }

    public int ImageTitleStart { get; set; } = -1;

    public int ImageTitleLength { get; set; }

    /// <summary>True when the link destination was written as <c>&lt;…&gt;</c> in the source.</summary>
    public bool LinkUrlAngleBracketed { get; set; }

    /// <summary>True when the image destination was written as <c>&lt;…&gt;</c> in the source.</summary>
    public bool ImageUrlAngleBracketed { get; set; }

    /// <summary>Raw link label source inside the brackets as written in the document.</summary>
    public string? LinkTextSource { get; set; }

    /// <summary>Raw image description source inside the brackets as written in the document.</summary>
    public string? ImageAltSource { get; set; }

    /// <summary>Source prefixes of the continuation lines crossed by the object.</summary>
    public string[] ContinuationPrefixes { get; set; } = [];

    public InlineObject Clone()
    {
        InlineObject copy = (InlineObject)MemberwiseClone();
        copy.ContinuationPrefixes = [.. ContinuationPrefixes];
        return copy;
    }

    /// <summary>Reapplies the source line prefixes to logical Markdown before replacing a multi-line object.</summary>
    public string ApplyContinuationPrefixes(string markdown)
    {
        if (ContinuationPrefixes.Length == 0 || markdown.IndexOf('\n') < 0)
        {
            return markdown;
        }

        var sb = new StringBuilder(markdown.Length + (ContinuationPrefixes.Length * 2));
        int prefixIndex = 0;
        for (int i = 0; i < markdown.Length; i++)
        {
            char c = markdown[i];
            sb.Append(c);
            if (c == '\n')
            {
                sb.Append(prefixIndex < ContinuationPrefixes.Length ? ContinuationPrefixes[prefixIndex] : ContinuationPrefixes[^1]);
                prefixIndex++;
            }
        }

        return sb.ToString();
    }

    /// <summary>Serializes the parts back to inline Markdown.</summary>
    public string ToMarkdown() => Kind switch
    {
        InlineObjectKind.Image => $"![{FormatLabel(ImageAlt, ImageAltSource)}]({FormatDestination(ImageUrl, ImageUrlAngleBracketed, ImageTitle)}{FormatTitle(ImageTitle)})",
        InlineObjectKind.Badge => $"[![{FormatLabel(ImageAlt, ImageAltSource)}]({FormatDestination(ImageUrl, ImageUrlAngleBracketed, ImageTitle)}{FormatTitle(ImageTitle)})]({FormatDestination(LinkUrl, LinkUrlAngleBracketed, LinkTitle)}{FormatTitle(LinkTitle)})",
        _ => $"[{FormatLabel(LinkText, LinkTextSource)}]({FormatDestination(LinkUrl, LinkUrlAngleBracketed, LinkTitle)}{FormatTitle(LinkTitle)})",
    };

    private static string FormatLabel(string value, string? source) =>
        source is not null && string.Equals(InlineObjectParser.UnescapeLabel(source), value, StringComparison.Ordinal)
            ? source
            : EscapeLabel(value);

    private static string FormatDestination(string value, bool angleBracketed, string title)
    {
        string destination = value.Trim();
        if (destination.Length == 0)
        {
            return title.Trim().Length == 0 ? string.Empty : "<>";
        }

        bool angle = angleBracketed || RequiresAngleBrackets(destination);
        string escaped = EscapeDestination(destination, angle);
        return angle ? "<" + escaped + ">" : escaped;
    }

    private static string EscapeDestination(string destination, bool angleBrackets)
    {
        var sb = new StringBuilder(destination.Length);
        for (int i = 0; i < destination.Length; i++)
        {
            char c = destination[i];
            if (c == '\\')
            {
                bool atEnd = i == destination.Length - 1;
                bool beforeEscapable = !atEnd && InlineObjectParser.IsEscapable(destination[i + 1]);
                if (atEnd || beforeEscapable)
                {
                    sb.Append('\\');
                }
            }
            else if (angleBrackets && c is '>' or '<')
            {
                sb.Append('\\');
            }

            sb.Append(c);
        }

        return sb.ToString();
    }

    private static bool[]? CodeSpanMask(string value)
    {
        bool[]? inCode = null;
        for (int i = 0; i < value.Length; i++)
        {
            if (value[i] != '`')
            {
                continue;
            }

            int run = 1;
            while (i + run < value.Length && value[i + run] == '`')
            {
                run++;
            }

            int close = InlineObjectParser.FindBacktickRun(value, i + run, value.Length, run);
            if (close < 0)
            {
                i += run - 1;
                continue;
            }

            inCode ??= new bool[value.Length];
            for (int k = i; k < close + run; k++)
            {
                inCode[k] = true;
            }

            i = close + run - 1;
        }

        return inCode;
    }

    private static string EscapeLabel(string value)
    {
        if (value.Length == 0)
        {
            return value;
        }

        bool[]? inCode = CodeSpanMask(value);
        var unmatched = new bool[value.Length];
        var stack = new Stack<int>();
        for (int i = 0; i < value.Length; i++)
        {
            if (inCode?[i] == true)
            {
                continue;
            }

            char c = value[i];
            if (c == '[')
            {
                stack.Push(i);
            }
            else if (c == ']')
            {
                if (stack.Count > 0)
                {
                    stack.Pop();
                }
                else
                {
                    unmatched[i] = true;
                }
            }
        }

        while (stack.Count > 0)
        {
            unmatched[stack.Pop()] = true;
        }

        bool standaloneImage = value[0] == '!' && IsStandaloneImage(value);
        var sb = new StringBuilder(value.Length);
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            bool insideCode = inCode?[i] == true;
            if (!insideCode && (c == '\\' || unmatched[i] || (i == 0 && c == '!' && standaloneImage)))
            {
                sb.Append('\\');
            }

            sb.Append(c);
        }

        return sb.ToString();
    }

    private static bool IsStandaloneImage(string value)
    {
        if (value.Length < 4 || value[0] != '!' || value[1] != '[')
        {
            return false;
        }

        return InlineObjectParser.TryParseAt(value, 0, value.Length, out InlineObject? parsed)
            && parsed is not null
            && parsed.Kind == InlineObjectKind.Image
            && parsed.Length == value.Length;
    }

    private static bool RequiresAngleBrackets(string destination)
    {
        if (destination.Length > 0 && destination[0] == '<')
        {
            return true;
        }

        int depth = 0;
        foreach (char c in destination)
        {
            if (char.IsWhiteSpace(c) || char.IsControl(c))
            {
                return true;
            }

            if (c == '(')
            {
                depth++;
            }
            else if (c == ')')
            {
                depth--;
                if (depth < 0)
                {
                    return true;
                }
            }
        }

        return depth != 0;
    }

    private static string FormatTitle(string value)
    {
        string title = value.Trim();
        if (title.Length == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder(title.Length + 4);
        sb.Append(" \"");
        foreach (char c in title)
        {
            if (c is '"' or '\\')
            {
                sb.Append('\\');
            }

            sb.Append(c);
        }

        sb.Append('"');
        return sb.ToString();
    }
}

/// <summary>Scans every line of a document and groups lines that share one inline flow.</summary>
internal static class MarkdownLineMap
{
    public static List<MarkdownLineSpan> Scan(string text)
    {
        var spans = new List<MarkdownLineSpan>();
        var scanner = new MarkdownLineScanner();
        int start = 0;
        while (start < text.Length)
        {
            int lineEnd = text.IndexOf('\n', start);
            if (lineEnd < 0)
            {
                lineEnd = text.Length;
            }

            spans.Add(new MarkdownLineSpan(start, lineEnd, scanner.Next(text, start, lineEnd)));
            start = lineEnd + 1;
        }

        return spans;
    }

    public static bool ContinuesInlineFlow(MarkdownLineSpan current, MarkdownLineSpan next)
    {
        if (current.State.Kind != MarkdownLineKind.Content || next.State.Kind != MarkdownLineKind.Content)
        {
            return false;
        }

        if (current.State.HeadingMarkerLength > 0 || current.State.LeafBlock)
        {
            return false;
        }

        if (next.State.HeadingMarkerLength > 0 || next.State.LeafBlock || next.State.ListMarkerStart >= 0)
        {
            return false;
        }

        if (next.State.QuoteDepth > current.State.QuoteDepth)
        {
            return false;
        }

        return true;
    }

    public static int InlineFlowEnd(IReadOnlyList<MarkdownLineSpan> spans, int index)
    {
        int last = index;
        while (last + 1 < spans.Count && ContinuesInlineFlow(spans[last], spans[last + 1]))
        {
            last++;
        }

        return last;
    }
}

/// <summary>
/// The inline text of one paragraph-like flow group with container prefixes
/// (quote markers, list indentation) removed, plus a map back to source offsets.
/// </summary>
internal sealed class MarkdownInlineFlow
{
    private readonly List<int> _logicalStarts = [];
    private readonly List<int> _rawStarts = [];
    private readonly List<int> _rawEnds = [];
    private readonly List<string> _prefixes = [];

    public MarkdownInlineFlow(string text, IReadOnlyList<MarkdownLineSpan> spans, int first, int last)
    {
        var sb = new StringBuilder();
        for (int i = first; i <= last; i++)
        {
            MarkdownLineSpan span = spans[i];
            int start = Math.Clamp(span.State.ContentStart, span.Start, span.End);
            int end = Math.Clamp(span.State.ContentEnd, start, span.End);
            if (i > first)
            {
                sb.Append('\n');
            }

            _logicalStarts.Add(sb.Length);
            _rawStarts.Add(start);
            _rawEnds.Add(end);
            _prefixes.Add(text.Substring(span.Start, start - span.Start));
            sb.Append(text, start, end - start);
        }

        Text = sb.ToString();
    }

    public string Text { get; }

    /// <summary>Source offset for a logical cursor position (exclusive ends land on ContentEnd).</summary>
    public int RawPosition(int logical)
    {
        if (_logicalStarts.Count == 0)
        {
            return 0;
        }

        if (logical <= 0)
        {
            return _rawStarts[0];
        }

        int index = FindLineIndex(logical);
        int lineStart = _logicalStarts[index];
        int contentLength = _rawEnds[index] - _rawStarts[index];
        if (logical >= lineStart + contentLength)
        {
            return _rawEnds[index];
        }

        return _rawStarts[index] + (logical - lineStart);
    }

    private int FindLineIndex(int logical)
    {
        int low = 0;
        int high = _logicalStarts.Count - 1;
        int result = 0;
        while (low <= high)
        {
            int mid = low + ((high - low) / 2);
            if (_logicalStarts[mid] <= logical)
            {
                result = mid;
                low = mid + 1;
            }
            else
            {
                high = mid - 1;
            }
        }

        return result;
    }

    /// <summary>Source segments of a logical span, one per line, excluding container prefixes.</summary>
    public IEnumerable<(int Start, int Length)> RawSegments(int logicalStart, int logicalLength)
    {
        if (logicalLength <= 0 || _logicalStarts.Count == 0)
        {
            yield break;
        }

        int logicalEnd = logicalStart + logicalLength;
        for (int i = FindLineIndex(logicalStart); i < _logicalStarts.Count; i++)
        {
            int lineStart = _logicalStarts[i];
            if (lineStart >= logicalEnd)
            {
                break;
            }

            int contentLength = _rawEnds[i] - _rawStarts[i];
            int lineEnd = lineStart + contentLength;
            int segmentStart = Math.Max(logicalStart, lineStart);
            int segmentEnd = Math.Min(logicalEnd, lineEnd);
            if (segmentEnd > segmentStart)
            {
                yield return (_rawStarts[i] + (segmentStart - lineStart), segmentEnd - segmentStart);
            }
        }
    }

    /// <summary>Source prefixes of the continuation lines a logical span crosses.</summary>
    public string[] ContinuationPrefixes(int logicalStart, int logicalLength)
    {
        if (logicalLength <= 0 || _logicalStarts.Count <= 1)
        {
            return [];
        }

        var prefixes = new List<string>();
        int logicalEnd = logicalStart + logicalLength;
        for (int i = FindLineIndex(logicalStart); i < _logicalStarts.Count; i++)
        {
            int lineStart = _logicalStarts[i];
            if (lineStart >= logicalEnd)
            {
                break;
            }

            int contentLength = _rawEnds[i] - _rawStarts[i];
            int lineEnd = lineStart + contentLength;
            if (lineEnd > logicalStart && lineEnd < logicalEnd && i + 1 < _prefixes.Count)
            {
                prefixes.Add(_prefixes[i + 1]);
            }
        }

        return [.. prefixes];
    }
}

/// <summary>Classifies Markdown source lines with blockquote and list containers in mind.</summary>
internal sealed class MarkdownLineScanner
{
    private readonly List<int> _listIndents = [];
    private int _listQuoteDepth;
    private bool _inFence;
    private char _fenceChar;
    private int _fenceLength;
    private int _fenceQuoteDepth;
    private int _fenceListDepth;
    private bool _inMath;
    private bool _mathInQuote;
    private int _mathListDepth;
    private int _mathCloseExhaustedFrom = -1;
    private int _mathCloseAbortFrom = -1;
    private int _mathCloseAbortBefore = -1;
    private bool _inIndentedCode;
    private bool _atBlockStart = true;
    private bool _inQuote;
    private bool _inHtml;
    private bool _htmlComment;
    private int _htmlQuoteDepth;
    private int _htmlListDepth;

    public MarkdownLineState Next(string text, int lineStart, int lineEnd)
    {
        int contentEnd = lineEnd;
        if (contentEnd > lineStart && text[contentEnd - 1] == '\r')
        {
            contentEnd--;
        }

        int pos = lineStart;
        int quoteStart = -1;
        int quoteLength = 0;
        int quoteDepth = 0;
        bool hasQuote = false;
        if (_inFence)
        {
            if (_fenceQuoteDepth > 0)
            {
                ReadQuotePrefix(text, lineStart, contentEnd, _fenceQuoteDepth, out pos, out quoteStart, out quoteLength, out quoteDepth);
                if (quoteDepth == _fenceQuoteDepth)
                {
                    hasQuote = true;
                }
                else
                {
                    // The quote container ended, so the fenced block ends with it.
                    _inFence = false;
                    ReadQuotePrefix(text, lineStart, contentEnd, int.MaxValue, out pos, out quoteStart, out quoteLength, out quoteDepth);
                    hasQuote = quoteDepth > 0;
                }
            }
        }
        else if (_inHtml)
        {
            if (_htmlQuoteDepth > 0)
            {
                ReadQuotePrefix(text, lineStart, contentEnd, _htmlQuoteDepth, out pos, out quoteStart, out quoteLength, out quoteDepth);
                if (quoteDepth == _htmlQuoteDepth)
                {
                    hasQuote = true;
                }
                else
                {
                    // The quote container ended, so the HTML block ends with it.
                    _inHtml = false;
                    ReadQuotePrefix(text, lineStart, contentEnd, int.MaxValue, out pos, out quoteStart, out quoteLength, out quoteDepth);
                    hasQuote = quoteDepth > 0;
                }
            }
        }
        else
        {
            ReadQuotePrefix(text, lineStart, contentEnd, int.MaxValue, out pos, out quoteStart, out quoteLength, out quoteDepth);
            hasQuote = quoteDepth > 0;
        }

        int contentStart = pos;
        if (hasQuote && !_inQuote)
        {
            _atBlockStart = true;
        }

        _inQuote = hasQuote;

        int p = contentStart;
        int column = PhysicalColumn(text, lineStart, contentStart);
        int indent = 0;
        while (p < contentEnd && (text[p] == ' ' || text[p] == '\t'))
        {
            if (text[p] == '\t')
            {
                int advance = 4 - (column % 4);
                indent += advance;
                column += advance;
            }
            else
            {
                indent++;
                column++;
            }

            p++;
        }

        if (p >= contentEnd)
        {
            _inHtml = false;
            _atBlockStart = true;
            if (!_inFence && !_inHtml && _listIndents.Count > 0 && quoteDepth != _listQuoteDepth)
            {
                _listIndents.Clear();
                _listQuoteDepth = quoteDepth;
            }

            return State(MarkdownLineKind.Blank, contentEnd, contentStart, 0, -1, 0, quoteStart, quoteLength);
        }

        if (_inFence && _fenceListDepth > 0)
        {
            int requiredIndent = _listIndents.Count >= _fenceListDepth ? _listIndents[_fenceListDepth - 1] : int.MaxValue;
            if (indent < requiredIndent)
            {
                _inFence = false;
            }
        }

        if (_inHtml && _htmlListDepth > 0)
        {
            int requiredIndent = _listIndents.Count >= _htmlListDepth ? _listIndents[_htmlListDepth - 1] : int.MaxValue;
            if (indent < requiredIndent)
            {
                _inHtml = false;
            }
        }

        if (!_inFence && !_inHtml)
        {
            if (_listIndents.Count > 0 && quoteDepth != _listQuoteDepth)
            {
                // A list measured inside another quote container must not shift
                // the indentation of lines after the quote boundary.
                _listIndents.Clear();
                _listQuoteDepth = quoteDepth;
            }

            while (_listIndents.Count > 0 && indent < _listIndents[^1])
            {
                _listIndents.RemoveAt(_listIndents.Count - 1);
            }
        }

        int strip = _listIndents.Count > 0 && indent >= _listIndents[^1] ? _listIndents[^1] : 0;
        int effectiveIndent = indent - strip;

        if (_inHtml)
        {
            bool closesComment = _htmlComment && text[p..contentEnd].Contains("-->", StringComparison.Ordinal);
            if (closesComment)
            {
                _inHtml = false;
                _atBlockStart = true;
            }
            else
            {
                _atBlockStart = false;
            }

            return State(MarkdownLineKind.HtmlBody, contentEnd, p, 0, -1, 0, quoteStart, quoteLength, quoteDepth: quoteDepth);
        }

        if (_inMath && (_listIndents.Count < _mathListDepth || (_mathInQuote && !hasQuote)))
        {
            _inMath = false;
        }

        if (_inMath)
        {
            string mathBody = text[p..contentEnd].TrimEnd();
            if (mathBody.EndsWith("$$", StringComparison.Ordinal))
            {
                _inMath = false;
                _atBlockStart = true;
            }
            else
            {
                _atBlockStart = false;
            }

            return State(MarkdownLineKind.MathBody, contentEnd, p, 0, -1, 0, quoteStart, quoteLength);
        }

        if (_inFence)
        {
            if (effectiveIndent <= 3 && p < contentEnd && text[p] == _fenceChar)
            {
                int run = 0;
                while (p + run < contentEnd && text[p + run] == _fenceChar)
                {
                    run++;
                }

                int after = p + run;
                while (after < contentEnd && text[after] is ' ' or '\t')
                {
                    after++;
                }

                if (run >= _fenceLength && after == contentEnd)
                {
                    _inFence = false;
                    _atBlockStart = true;
                    return State(MarkdownLineKind.FenceClose, contentEnd, p, 0, -1, 0, quoteStart, quoteLength);
                }
            }

            _atBlockStart = false;
            return State(MarkdownLineKind.FenceBody, contentEnd, p, 0, -1, 0, quoteStart, quoteLength);
        }

        if (_inIndentedCode && effectiveIndent >= 4)
        {
            _atBlockStart = false;
            return State(MarkdownLineKind.IndentedCode, contentEnd, p, 0, -1, 0, quoteStart, quoteLength);
        }

        _inIndentedCode = false;

        int listMarkerStart = -1;
        int listMarkerLength = 0;
        bool containerBlockStart = false;
        int guard = 0;
        while (effectiveIndent <= 3 && guard++ < 32
            && !BlockParser.TryThematicBreak(text[p..contentEnd])
            && TryListMarker(text, p, contentEnd, indent, out int markerLength, out int offsetColumns, out int offsetChars))
        {
            int absoluteIndent = indent + offsetColumns;
            if (absoluteIndent > 0 && (_listIndents.Count == 0 || _listIndents[^1] != absoluteIndent) && _listIndents.Count < 64)
            {
                _listIndents.Add(absoluteIndent);
                _listQuoteDepth = quoteDepth;
            }

            if (listMarkerStart < 0)
            {
                listMarkerStart = p;
                listMarkerLength = markerLength;
            }

            p += offsetChars;
            indent = absoluteIndent;
            while (p < contentEnd && (text[p] == ' ' || text[p] == '\t'))
            {
                indent += text[p] == '\t' ? 4 - (indent % 4) : 1;
                p++;
            }

            strip = absoluteIndent;
            effectiveIndent = indent - strip;
            containerBlockStart = true;
        }

        if (containerBlockStart)
        {
            _atBlockStart = true;
        }

        if (p >= contentEnd)
        {
            _atBlockStart = true;
            return State(MarkdownLineKind.Content, contentEnd, p, 0, listMarkerStart, listMarkerLength, quoteStart, quoteLength, quoteDepth: quoteDepth);
        }

        if (effectiveIndent <= 3 && (text[p] == '`' || text[p] == '~'))
        {
            char marker = text[p];
            int run = 0;
            while (p + run < contentEnd && text[p + run] == marker)
            {
                run++;
            }

            bool infoHasBacktick = marker == '`'
                && p + run < contentEnd
                && text.IndexOf('`', p + run, contentEnd - (p + run)) >= 0;
            if (run >= 3 && !infoHasBacktick)
            {
                _inFence = true;
                _fenceChar = marker;
                _fenceLength = run;
                _fenceQuoteDepth = quoteDepth;
                _fenceListDepth = _listIndents.Count;
                _inIndentedCode = false;
                _atBlockStart = false;
                return State(MarkdownLineKind.FenceOpen, contentEnd, p, 0, listMarkerStart, listMarkerLength, quoteStart, quoteLength);
            }
        }

        string mathLine = text[p..contentEnd].TrimEnd();
        if (mathLine.StartsWith("$$", StringComparison.Ordinal))
        {
            bool singleLine = mathLine.Length > 4
                && mathLine.EndsWith("$$", StringComparison.Ordinal)
                && mathLine[2..^2].Trim().Length > 0;
            int listIndent = _listIndents.Count > 0 ? _listIndents[^1] : 0;
            int mathFrom = lineEnd + 1;
            bool hasMathClose = false;
            if (!singleLine && (_mathCloseExhaustedFrom < 0 || mathFrom < _mathCloseExhaustedFrom))
            {
                if (_mathCloseAbortBefore > mathFrom && mathFrom >= _mathCloseAbortFrom)
                {
                    hasMathClose = false;
                }
                else
                {
                    hasMathClose = HasMathClose(text, mathFrom, hasQuote, listIndent, out bool exhausted, out int boundary);
                    if (exhausted)
                    {
                        _mathCloseExhaustedFrom = mathFrom;
                    }
                    else if (!hasMathClose && boundary > mathFrom)
                    {
                        _mathCloseAbortFrom = mathFrom;
                        _mathCloseAbortBefore = boundary;
                    }
                }
            }

            if (singleLine || hasMathClose)
            {
                if (!singleLine)
                {
                    _inMath = true;
                    _mathInQuote = hasQuote;
                    _mathListDepth = _listIndents.Count;
                }

                _inIndentedCode = false;
                _atBlockStart = singleLine;
                return State(MarkdownLineKind.MathBody, contentEnd, p, 0, listMarkerStart, listMarkerLength, quoteStart, quoteLength);
            }
        }

        if (effectiveIndent >= 4 && _atBlockStart)
        {
            _inIndentedCode = true;
            _atBlockStart = false;
            return State(MarkdownLineKind.IndentedCode, contentEnd, p, 0, listMarkerStart, listMarkerLength, quoteStart, quoteLength);
        }

        int headingLength = 0;
        if (effectiveIndent <= 3 && text[p] == '#')
        {
            int markerEnd = p;
            while (markerEnd < contentEnd && text[markerEnd] == '#')
            {
                markerEnd++;
            }

            int level = markerEnd - p;
            if (level <= 6 && (markerEnd == contentEnd || text[markerEnd] == ' '))
            {
                headingLength = level;
            }
        }

        string leafCandidate = text[p..contentEnd].TrimEnd();
        if (_atBlockStart && headingLength == 0 && leafCandidate.Length > 0 && leafCandidate[0] == '<'
            && BlockParser.IsHtmlBlockStart(leafCandidate, out bool htmlComment)
            && !IsNativeHtmlContainer(leafCandidate))
        {
            _inHtml = true;
            _htmlComment = htmlComment;
            _htmlQuoteDepth = quoteDepth;
            _htmlListDepth = _listIndents.Count;
            _inIndentedCode = false;
            bool closes = htmlComment && leafCandidate.Contains("-->", StringComparison.Ordinal);
            if (closes)
            {
                _inHtml = false;
            }

            _atBlockStart = closes;
            return State(MarkdownLineKind.HtmlBody, contentEnd, p, 0, listMarkerStart, listMarkerLength, quoteStart, quoteLength, quoteDepth: quoteDepth);
        }

        bool leafBlock = EndsLeafBlock(text, p, contentEnd, _atBlockStart);
        _atBlockStart = headingLength > 0 || leafBlock;
        return State(MarkdownLineKind.Content, contentEnd, p, headingLength, listMarkerStart, listMarkerLength, quoteStart, quoteLength, leafBlock, quoteDepth);
    }

    private static bool IsNativeHtmlContainer(string trimmed) =>
        trimmed.StartsWith("<details", StringComparison.OrdinalIgnoreCase)
        || trimmed.StartsWith("</details", StringComparison.OrdinalIgnoreCase)
        || trimmed.StartsWith("<summary", StringComparison.OrdinalIgnoreCase)
        || trimmed.StartsWith("</summary", StringComparison.OrdinalIgnoreCase);

    private static bool EndsLeafBlock(string text, int p, int contentEnd, bool atBlockStart)
    {
        string trimmed = text[p..contentEnd].TrimEnd();
        if (trimmed.Length == 0)
        {
            return false;
        }

        if (trimmed[0] == '<')
        {
            return atBlockStart && BlockParser.IsHtmlBlockStart(trimmed, out _);
        }

        return BlockParser.TryThematicBreak(trimmed) || BlockParser.TrySetextUnderline(trimmed, out _);
    }

    private static bool HasMathClose(string text, int from, bool inQuote, int listIndent, out bool exhausted, out int boundary)
    {
        exhausted = false;
        boundary = -1;
        int i = from;
        while (i < text.Length)
        {
            int lineEnd = text.IndexOf('\n', i);
            if (lineEnd < 0)
            {
                lineEnd = text.Length;
            }

            int contentEnd = lineEnd;
            if (contentEnd > i && text[contentEnd - 1] == '\r')
            {
                contentEnd--;
            }

            int pos = i;
            bool hasQuote = false;
            while (true)
            {
                int q = pos;
                int spaces = 0;
                while (q < contentEnd && (text[q] == ' ' || text[q] == '\t'))
                {
                    spaces += text[q] == '\t' ? 4 - (spaces % 4) : 1;
                    if (spaces > 3)
                    {
                        break;
                    }

                    q++;
                }

                if (spaces <= 3 && q < contentEnd && text[q] == '>')
                {
                    hasQuote = true;
                    pos = q + 1;
                    if (pos < contentEnd && (text[pos] == ' ' || text[pos] == '\t'))
                    {
                        pos++;
                    }

                    continue;
                }

                break;
            }

            int p = pos;
            int indent = 0;
            while (p < contentEnd && (text[p] == ' ' || text[p] == '\t'))
            {
                indent += text[p] == '\t' ? 4 - (indent % 4) : 1;
                p++;
            }

            if (p >= contentEnd)
            {
                i = lineEnd + 1;
                continue;
            }

            if ((inQuote && !hasQuote) || (listIndent > 0 && indent < listIndent))
            {
                boundary = i;
                return false;
            }

            int tail = contentEnd;
            while (tail > p && (text[tail - 1] == ' ' || text[tail - 1] == '\t'))
            {
                tail--;
            }

            if (tail - p >= 2 && text[tail - 2] == '$' && text[tail - 1] == '$')
            {
                return true;
            }

            i = lineEnd + 1;
        }

        exhausted = true;
        return false;
    }

    /// <summary>Device-independent column width of a line slice, expanding tabs to 4-column stops.</summary>
    private static int PhysicalColumn(string text, int from, int to)
    {
        int column = 0;
        for (int i = from; i < to; i++)
        {
            column += text[i] == '\t' ? 4 - (column % 4) : 1;
        }

        return column;
    }

    private static void ReadQuotePrefix(
        string text,
        int lineStart,
        int contentEnd,
        int maxDepth,
        out int pos,
        out int quoteStart,
        out int quoteLength,
        out int depth)
    {
        pos = lineStart;
        quoteStart = -1;
        depth = 0;
        while (depth < maxDepth)
        {
            int q = pos;
            int spaces = 0;
            while (q < contentEnd && (text[q] == ' ' || text[q] == '\t'))
            {
                spaces += text[q] == '\t' ? 4 - (spaces % 4) : 1;
                if (spaces > 3)
                {
                    break;
                }

                q++;
            }

            if (spaces <= 3 && q < contentEnd && text[q] == '>')
            {
                if (quoteStart < 0)
                {
                    quoteStart = q;
                }

                depth++;
                pos = q + 1;
                if (pos < contentEnd && (text[pos] == ' ' || text[pos] == '\t'))
                {
                    pos++;
                }

                continue;
            }

            break;
        }

        quoteLength = quoteStart >= 0 ? pos - quoteStart : 0;
    }

    private static bool TryListMarker(
        string text,
        int p,
        int contentEnd,
        int column,
        out int markerLength,
        out int offsetColumns,
        out int offsetChars)
    {
        markerLength = 0;
        offsetColumns = 0;
        offsetChars = 0;
        if (p >= contentEnd)
        {
            return false;
        }

        char c = text[p];
        if (c is '-' or '*' or '+')
        {
            markerLength = 1;
        }
        else if (char.IsAsciiDigit(c))
        {
            int digits = 0;
            while (p + digits < contentEnd && char.IsAsciiDigit(text[p + digits]))
            {
                digits++;
            }

            if (digits is 0 or > 9 || p + digits >= contentEnd)
            {
                return false;
            }

            char separator = text[p + digits];
            if (separator is not ('.' or ')'))
            {
                return false;
            }

            markerLength = digits + 1;
        }
        else
        {
            return false;
        }

        int next = p + markerLength;
        if (next < contentEnd && text[next] != ' ' && text[next] != '\t')
        {
            return false;
        }

        int wsColumns = 0;
        int wsChars = 0;
        int currentColumn = column + markerLength;
        int q = next;
        while (q < contentEnd && (text[q] == ' ' || text[q] == '\t'))
        {
            int advance = text[q] == '\t' ? 4 - (currentColumn % 4) : 1;
            wsColumns += advance;
            wsChars++;
            currentColumn += advance;
            q++;
        }

        if (wsColumns > 4)
        {
            offsetColumns = markerLength + 1;
            offsetChars = markerLength + 1;
        }
        else
        {
            offsetColumns = markerLength + wsColumns;
            offsetChars = markerLength + wsChars;
        }

        return true;
    }

    private static MarkdownLineState State(
        MarkdownLineKind kind,
        int contentEnd,
        int contentStart,
        int headingMarkerLength,
        int listMarkerStart,
        int listMarkerLength,
        int quoteStart,
        int quoteLength,
        bool leafBlock = false,
        int quoteDepth = 0) =>
        new(kind, contentEnd, contentStart, headingMarkerLength, listMarkerStart, listMarkerLength, quoteStart, quoteLength, leafBlock, quoteDepth);
}
