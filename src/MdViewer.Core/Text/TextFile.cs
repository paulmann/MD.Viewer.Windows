using System.Text;

namespace MdViewer.Core.Text;

/// <summary>The encodings the viewer can detect, read and write.</summary>
public enum TextEncodingKind
{
    Utf8,
    Utf8Bom,
    Utf16LE,
    Utf16BE,
    Windows1251,

    /// <summary>An encoding named by an HTTP Content-Type charset (stored in EncodingName).</summary>
    Other,
}

/// <summary>Decoded file content together with the encoding it came from.</summary>
public sealed record TextFileContent(string Text, TextEncodingKind Encoding, string? EncodingName = null);

/// <summary>
/// Byte-level text I/O: BOM detection, strict UTF-8 validation, a Windows-1251
/// fallback and an atomic save (temp file in the same folder + replace).
/// Kept in Core so the headless exporter and the window share one policy.
/// </summary>
public static class TextFile
{
    public const long MaxReadBytes = WebFetch.MaxDocumentBytes;

    private static readonly UTF8Encoding StrictUtf8 = new(false, throwOnInvalidBytes: true);
    private static readonly UTF8Encoding Utf8NoBom = new(false);
    private static readonly UTF8Encoding Utf8WithBom = new(true);

    static TextFile()
    {
        // Windows-1251 lives in the code-pages provider; registering it has no package cost.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    /// <summary>
    /// Reads a file with the document size cap enforced on the stream itself (a file that grows
    /// after a length check cannot slip past the limit). Throws <see cref="InvalidDataException"/>
    /// when the content exceeds <see cref="MaxReadBytes"/>.
    /// </summary>
    public static byte[] ReadBytes(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (stream.Length > MaxReadBytes)
        {
            throw new InvalidDataException("file is too large");
        }

        using var memory = new MemoryStream((int)Math.Min(stream.Length, int.MaxValue));
        byte[] buffer = new byte[81920];
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            if (memory.Length + read > MaxReadBytes)
            {
                throw new InvalidDataException("file is too large");
            }

            memory.Write(buffer, 0, read);
        }

        return memory.ToArray();
    }

    /// <summary>Reads and decodes a file under the document size cap.</summary>
    public static TextFileContent Read(string path) => Decode(ReadBytes(path));

    /// <summary>
    /// Decodes bytes using BOM, an optional HTTP charset hint, strict UTF-8 and finally a
    /// Windows-1251 fallback. A charset naming another code page is honoured and reported as
    /// <see cref="TextEncodingKind.Other"/> with its name.
    /// </summary>
    public static TextFileContent Decode(byte[] bytes, string? charset = null)
    {
        byte[] data = bytes ?? [];
        if (data.Length == 0)
        {
            return new TextFileContent(string.Empty, TextEncodingKind.Utf8);
        }

        if (data.Length >= 3 && data[0] == 0xEF && data[1] == 0xBB && data[2] == 0xBF)
        {
            return new TextFileContent(Encoding.UTF8.GetString(data, 3, data.Length - 3), TextEncodingKind.Utf8Bom);
        }

        if (data.Length >= 2 && data[0] == 0xFF && data[1] == 0xFE)
        {
            return new TextFileContent(Encoding.Unicode.GetString(data, 2, data.Length - 2), TextEncodingKind.Utf16LE);
        }

        if (data.Length >= 2 && data[0] == 0xFE && data[1] == 0xFF)
        {
            return new TextFileContent(Encoding.BigEndianUnicode.GetString(data, 2, data.Length - 2), TextEncodingKind.Utf16BE);
        }

        if (TryDecodeCharset(data, charset, out TextFileContent? decoded))
        {
            return decoded!;
        }

        try
        {
            return new TextFileContent(StrictUtf8.GetString(data), TextEncodingKind.Utf8);
        }
        catch (DecoderFallbackException)
        {
            // Not UTF-8: a document written by a Russian Windows tool is almost always 1251.
            return new TextFileContent(DecodeWindows1251(data), TextEncodingKind.Windows1251);
        }
    }

    /// <summary>Re-decodes the same bytes with a user-chosen encoding (File → Encoding → reload as…).</summary>
    public static TextFileContent DecodeAs(byte[] bytes, TextEncodingKind kind)
    {
        byte[] data = bytes ?? [];
        return kind switch
        {
            TextEncodingKind.Utf8 => new TextFileContent(StripUtf8Bom(data, out bool bom), bom ? TextEncodingKind.Utf8Bom : TextEncodingKind.Utf8),
            TextEncodingKind.Utf8Bom => new TextFileContent(StripUtf8Bom(data, out _), TextEncodingKind.Utf8Bom),
            TextEncodingKind.Utf16LE => new TextFileContent(Encoding.Unicode.GetString(data, Utf16Offset(data, littleEndian: true), data.Length - Utf16Offset(data, littleEndian: true)), TextEncodingKind.Utf16LE),
            TextEncodingKind.Utf16BE => new TextFileContent(Encoding.BigEndianUnicode.GetString(data, Utf16Offset(data, littleEndian: false), data.Length - Utf16Offset(data, littleEndian: false)), TextEncodingKind.Utf16BE),
            _ => new TextFileContent(DecodeWindows1251(data), TextEncodingKind.Windows1251),
        };
    }

    /// <summary>Decoded content for a charset hint; exposed for tests and the reload path.</summary>
    public static TextFileContent DecodeWithCharset(byte[] bytes, string? charset) => Decode(bytes, charset);

    /// <summary>Share of bytes that look like Windows-1251 Cyrillic letters (0..1).</summary>
    public static double CyrillicByteShare(byte[] bytes)
    {
        int high = 0;
        int cyrillic = 0;
        foreach (byte b in bytes)
        {
            if (b >= 0x80)
            {
                high++;
            }

            if (b >= 0xC0)
            {
                cyrillic++;
            }
        }

        return high == 0 ? 0d : (double)cyrillic / high;
    }

    public static byte[] Encode(string text, TextEncodingKind kind, string? encodingName = null)
    {
        string value = text ?? string.Empty;
        switch (kind)
        {
            case TextEncodingKind.Utf8Bom:
                {
                    byte[] body = Utf8WithBom.GetBytes(value);
                    byte[] preamble = [0xEF, 0xBB, 0xBF];
                    return Concat(preamble, body);
                }

            case TextEncodingKind.Utf16LE:
                {
                    byte[] body = Encoding.Unicode.GetBytes(value);
                    byte[] preamble = [0xFF, 0xFE];
                    return Concat(preamble, body);
                }

            case TextEncodingKind.Utf16BE:
                {
                    byte[] body = Encoding.BigEndianUnicode.GetBytes(value);
                    byte[] preamble = [0xFE, 0xFF];
                    return Concat(preamble, body);
                }

            case TextEncodingKind.Windows1251:
                return Windows1251().GetBytes(value);

            case TextEncodingKind.Other:
                try
                {
                    return string.IsNullOrWhiteSpace(encodingName)
                        ? Utf8NoBom.GetBytes(value)
                        : Encoding.GetEncoding(encodingName).GetBytes(value);
                }
                catch (Exception)
                {
                    return Utf8NoBom.GetBytes(value);
                }

            default:
                return Utf8NoBom.GetBytes(value);
        }
    }

    public static string DisplayName(TextEncodingKind kind, string? encodingName = null) => kind switch
    {
        TextEncodingKind.Utf8Bom => "UTF-8 BOM",
        TextEncodingKind.Utf16LE => "UTF-16 LE",
        TextEncodingKind.Utf16BE => "UTF-16 BE",
        TextEncodingKind.Windows1251 => "Windows-1251",
        TextEncodingKind.Other when !string.IsNullOrWhiteSpace(encodingName) => encodingName,
        _ => "UTF-8",
    };

    public static void Save(string path, string text, TextEncodingKind kind, string? encodingName = null) =>
        WriteAtomic(path, Encode(text, kind, encodingName));

    /// <summary>Writes a sibling temp file, flushes it, then replaces the target in one move.</summary>
    public static void WriteAtomic(string path, byte[] bytes)
    {
        string full = Path.GetFullPath(path);
        string directory = Path.GetDirectoryName(full) ?? ".";
        string temp = Path.Combine(directory, "." + Path.GetFileName(full) + "." + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temp, full, overwrite: true);
        }
        catch
        {
            try
            {
                if (File.Exists(temp))
                {
                    File.Delete(temp);
                }
            }
            catch
            {
                // the temp file is best-effort cleanup
            }

            throw;
        }
    }

    private static bool TryDecodeCharset(byte[] data, string? charset, out TextFileContent? content)
    {
        content = null;
        if (string.IsNullOrWhiteSpace(charset))
        {
            return false;
        }

        string name = charset.Trim().Trim('"').ToLowerInvariant();
        if (name.Length > 64 || name.Any(c => c < 0x20 || c > 0x7E))
        {
            return false;
        }

        switch (name)
        {
            case "utf-8" or "utf8" or "us-ascii" or "ascii":
                // Strict UTF-8 with the Windows-1251 fallback below handles these best.
                return false;

            case "utf-16" or "utf16" or "utf-16le" or "unicode":
                {
                    int offset = Utf16Offset(data, littleEndian: true);
                    content = new TextFileContent(Encoding.Unicode.GetString(data, offset, data.Length - offset), TextEncodingKind.Utf16LE);
                    return true;
                }

            case "utf-16be":
                {
                    int offset = Utf16Offset(data, littleEndian: false);
                    content = new TextFileContent(Encoding.BigEndianUnicode.GetString(data, offset, data.Length - offset), TextEncodingKind.Utf16BE);
                    return true;
                }

            case "windows-1251" or "cp1251" or "1251":
                content = new TextFileContent(DecodeWindows1251(data), TextEncodingKind.Windows1251);
                return true;
        }

        try
        {
            Encoding encoding = Encoding.GetEncoding(name);
            content = new TextFileContent(encoding.GetString(data), TextEncodingKind.Other, encoding.WebName);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (NotSupportedException)
        {
            return false;
        }
    }

    private static Encoding Windows1251() => Encoding.GetEncoding(1251);

    private static string DecodeWindows1251(byte[] data) => Windows1251().GetString(data);

    private static string StripUtf8Bom(byte[] data, out bool hadBom)
    {
        hadBom = data.Length >= 3 && data[0] == 0xEF && data[1] == 0xBB && data[2] == 0xBF;
        int offset = hadBom ? 3 : 0;
        return Encoding.UTF8.GetString(data, offset, data.Length - offset);
    }

    private static int Utf16Offset(byte[] data, bool littleEndian)
    {
        if (data.Length >= 2)
        {
            if (littleEndian && data[0] == 0xFF && data[1] == 0xFE)
            {
                return 2;
            }

            if (!littleEndian && data[0] == 0xFE && data[1] == 0xFF)
            {
                return 2;
            }
        }

        return 0;
    }

    private static byte[] Concat(byte[] first, byte[] second)
    {
        var result = new byte[first.Length + second.Length];
        Buffer.BlockCopy(first, 0, result, 0, first.Length);
        Buffer.BlockCopy(second, 0, result, first.Length, second.Length);
        return result;
    }
}
