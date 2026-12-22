using System.Text;

namespace MdViewer.Core.Markdown;

/// <summary>
/// Windows "HTML Format" (CF_HTML) clipboard payloads. The header is ASCII,
/// the HTML body is UTF-8, and every offset is a byte offset from the first
/// byte of the payload. Offsets are written after the header shape is fixed:
/// the four numbers always occupy ten digits, so the header length does not
/// depend on their values.
/// </summary>
public static class CfHtml
{
    public const string StartMarker = "<!--StartFragment-->";
    public const string EndMarker = "<!--EndFragment-->";

    private const string HeaderFormat =
        "Version:0.9\r\n" +
        "StartHTML:{0:D10}\r\n" +
        "EndHTML:{1:D10}\r\n" +
        "StartFragment:{2:D10}\r\n" +
        "EndFragment:{3:D10}\r\n";

    /// <summary>Wraps a complete HTML document so that <c>&lt;body&gt;</c> is the fragment.</summary>
    public static string FromDocument(string fullHtml)
    {
        string html = string.IsNullOrEmpty(fullHtml) ? "<html><body></body></html>" : fullHtml;
        int bodyOpen = html.IndexOf("<body", StringComparison.OrdinalIgnoreCase);
        int bodyClose = html.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
        string payload;
        int startFragment;
        int endFragment;
        if (bodyOpen >= 0 && bodyClose > bodyOpen)
        {
            int openEnd = html.IndexOf('>', bodyOpen);
            int insertStart = openEnd >= 0 ? openEnd + 1 : bodyOpen + 5;
            payload = html[..insertStart] + StartMarker + html[insertStart..bodyClose] + EndMarker + html[bodyClose..];
            startFragment = insertStart + StartMarker.Length;
            endFragment = insertStart + StartMarker.Length + (bodyClose - insertStart);
        }
        else
        {
            payload = StartMarker + html + EndMarker;
            startFragment = StartMarker.Length;
            endFragment = StartMarker.Length + html.Length;
        }

        int htmlStart = payload.IndexOf("<html", StringComparison.OrdinalIgnoreCase);
        int htmlEnd = payload.LastIndexOf("</html>", StringComparison.OrdinalIgnoreCase);
        int startHtml = htmlStart >= 0 ? htmlStart : 0;
        int endHtml = htmlEnd >= 0 ? htmlEnd + "</html>".Length : payload.Length;
        return Build(payload, startHtml, endHtml, startFragment, endFragment);
    }

    /// <summary>Wraps a bare HTML fragment (no html/head/styles) for pasting into a page.</summary>
    public static string FromFragment(string fragment)
    {
        string content = fragment ?? string.Empty;
        string payload = StartMarker + content + EndMarker;
        return Build(payload, 0, payload.Length, StartMarker.Length, StartMarker.Length + content.Length);
    }

    private static string Build(string payload, int startHtml, int endHtml, int startFragment, int endFragment)
    {
        string zeroHeader = string.Format(System.Globalization.CultureInfo.InvariantCulture, HeaderFormat, 0, 0, 0, 0);
        int headerLength = Encoding.UTF8.GetByteCount(zeroHeader);
        int byteStartHtml = headerLength + ByteOffset(payload, startHtml);
        int byteEndHtml = headerLength + ByteOffset(payload, endHtml);
        int byteStartFragment = headerLength + ByteOffset(payload, startFragment);
        int byteEndFragment = headerLength + ByteOffset(payload, endFragment);
        string header = string.Format(
            System.Globalization.CultureInfo.InvariantCulture,
            HeaderFormat,
            byteStartHtml,
            byteEndHtml,
            byteStartFragment,
            byteEndFragment);
        return header + payload;
    }

    private static int ByteOffset(string text, int charIndex)
    {
        int index = Math.Clamp(charIndex, 0, text.Length);
        return Encoding.UTF8.GetByteCount(text.AsSpan(0, index));
    }

    /// <summary>
    /// Parses a CF_HTML payload back: validates the header and extracts the HTML
    /// context and the fragment. Used by the offset tests.
    /// </summary>
    public static bool TryParse(string? payload, out string html, out string fragment, out string? error)
    {
        html = string.Empty;
        fragment = string.Empty;
        error = null;
        if (payload is null)
        {
            error = "empty payload";
            return false;
        }

        var header = new Dictionary<string, int>(StringComparer.Ordinal);
        bool sawVersion = false;
        int position = 0;
        while (position < payload.Length)
        {
            int lineStart = position;
            int lineEnd = payload.IndexOf("\r\n", position, StringComparison.Ordinal);
            string line = lineEnd < 0 ? payload[position..] : payload[position..lineEnd];
            int colon = line.IndexOf(':');
            if (colon <= 0)
            {
                // no blank separator is required between the header and the HTML
                position = lineStart;
                break;
            }

            string key = line[..colon];
            if (key is not ("Version" or "StartHTML" or "EndHTML" or "StartFragment" or "EndFragment" or "StartSelection" or "EndSelection"))
            {
                position = lineStart;
                break;
            }

            position = lineEnd < 0 ? payload.Length : lineEnd + 2;
            string value = line[(colon + 1)..];
            if (key == "Version")
            {
                if (value is not ("0.9" or "1.0"))
                {
                    error = "unsupported version";
                    return false;
                }

                sawVersion = true;
                continue;
            }

            if (!int.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int offset))
            {
                error = "bad offset " + key;
                return false;
            }

            header[key] = offset;
        }

        if (!sawVersion)
        {
            error = "missing version";
            return false;
        }

        byte[] bytes = Encoding.UTF8.GetBytes(payload);
        if (!header.TryGetValue("StartHTML", out int startHtml)
            || !header.TryGetValue("EndHTML", out int endHtml)
            || !header.TryGetValue("StartFragment", out int startFragment)
            || !header.TryGetValue("EndFragment", out int endFragment))
        {
            error = "missing offsets";
            return false;
        }

        if (!ValidRange(bytes, startHtml, endHtml) || !ValidRange(bytes, startFragment, endFragment)
            || startFragment < startHtml || endFragment > endHtml || startFragment > endFragment)
        {
            error = "offsets out of range";
            return false;
        }

        html = Encoding.UTF8.GetString(bytes, startHtml, endHtml - startHtml);
        fragment = Encoding.UTF8.GetString(bytes, startFragment, endFragment - startFragment);
        if (!html.Contains(StartMarker, StringComparison.Ordinal) || !html.Contains(EndMarker, StringComparison.Ordinal))
        {
            error = "fragment markers missing";
            return false;
        }

        return true;
    }

    private static bool ValidRange(byte[] bytes, int start, int end) =>
        start >= 0 && end >= start && end <= bytes.Length;
}
