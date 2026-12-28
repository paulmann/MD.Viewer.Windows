using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MdViewer.Core.Formats;

/// <summary>
/// Converts supported input formats (CSV/TSV, Jupyter notebooks, reStructuredText,
/// AsciiDoc, LaTeX, R Markdown/Quarto) into Markdown so the existing parser,
/// layout and export pipeline handle them without any format-specific UI.
/// </summary>
public static class InputFormats
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);

    private static readonly HashSet<string> ConvertedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".csv", ".tsv", ".ipynb", ".rst", ".adoc", ".asciidoc", ".tex", ".latex", ".rmd", ".qmd",
    };

    public static bool IsConvertedFormat(string? path) =>
        !string.IsNullOrEmpty(path) && ConvertedExtensions.Contains(Path.GetExtension(path));

    public static string Convert(string text, string? path)
    {
        if (!IsConvertedFormat(path))
        {
            return text;
        }

        try
        {
            return Path.GetExtension(path!).ToLowerInvariant() switch
            {
                ".csv" => Csv(text, DetectDelimiter(text)),
                ".tsv" => Csv(text, '\t'),
                ".ipynb" => Notebook(text),
                ".rst" => Rst(text),
                ".adoc" or ".asciidoc" => AsciiDoc(text),
                ".tex" or ".latex" => Latex(text),
                ".rmd" or ".qmd" => RMarkdown(text),
                _ => text,
            };
        }
        catch
        {
            // A malformed converted file stays readable as plain text rather than failing to open.
            return text;
        }
    }

    public static string FormatName(string? path) => Path.GetExtension(path ?? string.Empty).ToLowerInvariant() switch
    {
        ".csv" => "CSV",
        ".tsv" => "TSV",
        ".ipynb" => "Jupyter",
        ".rst" => "reStructuredText",
        ".adoc" or ".asciidoc" => "AsciiDoc",
        ".tex" or ".latex" => "LaTeX",
        ".rmd" => "R Markdown",
        ".qmd" => "Quarto",
        _ => string.Empty,
    };

    // -------------------------------------------------------------------- CSV
    private static char DetectDelimiter(string text)
    {
        string first = text.Replace("\r\n", "\n").Split('\n')[0];
        int comma = 0;
        int semicolon = 0;
        int tab = 0;
        bool inQuotes = false;
        foreach (char c in first)
        {
            if (c == '"')
            {
                inQuotes = !inQuotes;
            }

            if (inQuotes)
            {
                continue;
            }

            switch (c)
            {
                case ',':
                    comma++;
                    break;
                case ';':
                    semicolon++;
                    break;
                case '\t':
                    tab++;
                    break;
            }
        }

        if (tab > comma && tab >= semicolon)
        {
            return '\t';
        }

        return semicolon > comma ? ';' : ',';
    }

    private static string Csv(string text, char delimiter)
    {
        List<List<string>> rows = ParseCsv(text, delimiter);
        if (rows.Count == 0)
        {
            return text;
        }

        int columns = Math.Max(1, rows[0].Count);
        var sb = new StringBuilder(rows.Count * 64);
        AppendRow(rows[0]);
        sb.Append('|');
        for (int c = 0; c < columns; c++)
        {
            sb.Append(" --- |");
            if (c < columns - 1)
            {
                // keep the delimiter padding uniform
            }
        }

        sb.AppendLine();
        int limit = Math.Min(rows.Count, 5001);
        for (int r = 1; r < limit; r++)
        {
            AppendRow(rows[r]);
        }

        if (rows.Count > limit)
        {
            sb.AppendLine();
            sb.Append("… ").Append(rows.Count - limit).AppendLine(" more rows");
        }

        return sb.ToString();

        void AppendRow(List<string> cells)
        {
            sb.Append('|');
            for (int c = 0; c < columns; c++)
            {
                string cell = c < cells.Count ? cells[c] : string.Empty;
                sb.Append(' ').Append(EscapeCell(cell)).Append(" |");
            }

            sb.AppendLine();
        }
    }

    private static string EscapeCell(string value) =>
        value.Replace("|", "\\|").Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ').Trim();

    private static List<List<string>> ParseCsv(string text, char delimiter)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var cell = new StringBuilder();
        bool inQuotes = false;
        string normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');

        for (int i = 0; i < normalized.Length; i++)
        {
            char c = normalized[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < normalized.Length && normalized[i + 1] == '"')
                    {
                        cell.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    cell.Append(c);
                }

                continue;
            }

            if (c == '"')
            {
                inQuotes = true;
            }
            else if (c == delimiter)
            {
                row.Add(cell.ToString());
                cell.Clear();
            }
            else if (c == '\n')
            {
                row.Add(cell.ToString());
                cell.Clear();
                if (row.Count > 1 || row[0].Length > 0)
                {
                    rows.Add(row);
                }

                row = [];
            }
            else
            {
                cell.Append(c);
            }
        }

        if (cell.Length > 0 || row.Count > 0)
        {
            row.Add(cell.ToString());
            if (row.Count > 1 || row[0].Length > 0)
            {
                rows.Add(row);
            }
        }

        return rows;
    }

    // ---------------------------------------------------------------- notebook
    private static string Notebook(string json)
    {
        using JsonDocument doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Object
            || !doc.RootElement.TryGetProperty("cells", out JsonElement cells)
            || cells.ValueKind != JsonValueKind.Array)
        {
            return json;
        }

        var sb = new StringBuilder();
        foreach (JsonElement cell in cells.EnumerateArray())
        {
            string type = cell.TryGetProperty("cell_type", out JsonElement ct) ? ct.GetString() ?? "markdown" : "markdown";
            string source = cell.TryGetProperty("source", out JsonElement src) ? JoinText(src) : string.Empty;
            if (type == "markdown")
            {
                sb.AppendLine(source.Trim());
                sb.AppendLine();
            }
            else if (type is "code" or "raw")
            {
                string language = "python";
                if (cell.TryGetProperty("metadata", out JsonElement meta)
                    && meta.ValueKind == JsonValueKind.Object
                    && meta.TryGetProperty("language", out JsonElement lang)
                    && lang.ValueKind == JsonValueKind.String)
                {
                    language = lang.GetString() ?? language;
                }

                sb.Append("```").AppendLine(type == "raw" ? string.Empty : language);
                sb.AppendLine(source.TrimEnd());
                sb.AppendLine("```");
                sb.AppendLine();

                if (type == "code" && cell.TryGetProperty("outputs", out JsonElement outputs) && outputs.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement output in outputs.EnumerateArray())
                    {
                        string outputType = output.TryGetProperty("output_type", out JsonElement ot) ? ot.GetString() ?? string.Empty : string.Empty;
                        if (outputType == "stream" && output.TryGetProperty("text", out JsonElement stream))
                        {
                            AppendOutput(sb, JoinText(stream));
                        }
                        else if (output.TryGetProperty("data", out JsonElement data) && data.ValueKind == JsonValueKind.Object)
                        {
                            if (data.TryGetProperty("image/png", out JsonElement png))
                            {
                                string base64 = JoinText(png).Replace("\n", string.Empty).Trim();
                                sb.Append("![](data:image/png;base64,").Append(base64).AppendLine(")");
                                sb.AppendLine();
                            }
                            else if (data.TryGetProperty("text/plain", out JsonElement plain))
                            {
                                AppendOutput(sb, JoinText(plain));
                            }
                        }
                    }
                }
            }
        }

        return sb.Length == 0 ? json : sb.ToString();
    }

    private static void AppendOutput(StringBuilder sb, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        sb.AppendLine("```text");
        sb.AppendLine(text.TrimEnd());
        sb.AppendLine("```");
        sb.AppendLine();
    }

    private static string JoinText(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            var sb = new StringBuilder();
            foreach (JsonElement item in element.EnumerateArray())
            {
                sb.Append(item.GetString() ?? string.Empty);
            }

            return sb.ToString();
        }

        return element.ValueKind == JsonValueKind.String ? element.GetString() ?? string.Empty : element.ToString();
    }

    // -------------------------------------------------------------------- RST
    private static string Rst(string text)
    {
        string[] lines = text.Replace("\r\n", "\n").Split('\n');
        var sb = new StringBuilder(text.Length + 64);
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            if (i + 1 < lines.Length && line.Trim().Length > 0 && IsUnderline(lines[i + 1], out char mark))
            {
                int level = mark switch { '=' => 1, '-' => 2, '~' => 3, '^' => 4, '"' => 5, _ => 3 };
                sb.Append(new string('#', level)).Append(' ').AppendLine(line.Trim());
                i++;
                continue;
            }

            string trimmed = line.TrimStart();
            if (trimmed.StartsWith(".. code-block::", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith(".. code::", StringComparison.OrdinalIgnoreCase))
            {
                int idx = line.IndexOf("::", StringComparison.Ordinal);
                string language = idx >= 0 ? line[(idx + 2)..].Trim() : string.Empty;
                i++;
                while (i < lines.Length && (lines[i].Trim().Length == 0 || lines[i].TrimStart().StartsWith(':')))
                {
                    i++;
                }

                sb.Append("```").AppendLine(language);
                while (i < lines.Length && (lines[i].Trim().Length == 0 || lines[i].StartsWith("    ") || lines[i].StartsWith('\t')))
                {
                    sb.AppendLine(lines[i].Length >= 4 && lines[i].StartsWith("    ") ? lines[i][4..] : lines[i].TrimStart('\t'));
                    i++;
                }

                sb.AppendLine("```");
                i--;
                continue;
            }

            if (trimmed.StartsWith(".. ", StringComparison.Ordinal) || trimmed.StartsWith(':'))
            {
                continue;
            }

            sb.AppendLine(line);
        }

        return sb.ToString();
    }

    private static bool IsUnderline(string line, out char mark)
    {
        mark = '\0';
        string trimmed = line.Trim();
        if (trimmed.Length < 3 || trimmed.Any(c => c != trimmed[0]))
        {
            return false;
        }

        mark = trimmed[0];
        return mark is '=' or '-' or '~' or '^' or '"' or '*' or '+' or '#';
    }

    // --------------------------------------------------------------- AsciiDoc
    private static string AsciiDoc(string text)
    {
        string[] lines = text.Replace("\r\n", "\n").Split('\n');
        var sb = new StringBuilder(text.Length + 64);
        string? pendingLanguage = null;
        bool inBlock = false;

        foreach (string line in lines)
        {
            string trimmed = line.Trim();
            if (!inBlock && trimmed.StartsWith("[source", StringComparison.OrdinalIgnoreCase) && trimmed.EndsWith(']'))
            {
                int comma = trimmed.IndexOf(',');
                pendingLanguage = comma > 0 && trimmed.Length > comma + 1
                    ? trimmed[(comma + 1)..^1].Trim().Split(',')[0].Trim()
                    : string.Empty;
                continue;
            }

            if (!inBlock && trimmed.StartsWith("[[", StringComparison.Ordinal) && trimmed.EndsWith("]]", StringComparison.Ordinal))
            {
                continue;
            }

            if (trimmed.Length >= 4 && trimmed.All(c => c == '-') && pendingLanguage is not null)
            {
                sb.Append("```").AppendLine(pendingLanguage);
                inBlock = true;
                pendingLanguage = null;
                continue;
            }

            if (inBlock && trimmed.Length >= 4 && trimmed.All(c => c == '-'))
            {
                sb.AppendLine("```");
                inBlock = false;
                continue;
            }

            if (!inBlock && trimmed.StartsWith(':') && trimmed.EndsWith(':') && trimmed.Length > 2)
            {
                continue;
            }

            if (!inBlock && trimmed.StartsWith('='))
            {
                int level = 0;
                while (level < trimmed.Length && trimmed[level] == '=')
                {
                    level++;
                }

                if (level < trimmed.Length && trimmed[level] == ' ')
                {
                    sb.Append(new string('#', Math.Clamp(level, 1, 6))).Append(' ').AppendLine(trimmed[(level + 1)..].Trim());
                    continue;
                }
            }

            if (!inBlock && (trimmed.StartsWith(".", StringComparison.Ordinal) && trimmed.Length > 1 && char.IsLetter(trimmed[1])))
            {
                // .Block title → bold line
                sb.Append("**").Append(trimmed[1..].Trim()).AppendLine("**");
                continue;
            }

            sb.AppendLine(line);
        }

        if (inBlock)
        {
            sb.AppendLine("```");
        }

        return sb.ToString();
    }

    // ------------------------------------------------------------------- LaTeX
    private static string Latex(string text)
    {
        int begin = text.IndexOf("\\begin{document}", StringComparison.Ordinal);
        if (begin >= 0)
        {
            text = text[(begin + "\\begin{document}".Length)..];
        }

        int end = text.IndexOf("\\end{document}", StringComparison.Ordinal);
        if (end >= 0)
        {
            text = text[..end];
        }

        text = Regex.Replace(
            text,
            @"\\begin\{(equation\*?|align\*?|gather\*?|displaymath|eqnarray\*?|multline\*?)\}(.*?)\\end\{\1\}",
            match => "\n\n$$\n" + match.Groups[2].Value.Trim() + "\n$$\n\n",
            RegexOptions.Singleline,
            RegexTimeout);

        text = Regex.Replace(text, @"\\section\*?\{([^{}]*)\}", "\n\n## $1\n\n", RegexOptions.None, RegexTimeout);
        text = Regex.Replace(text, @"\\subsection\*?\{([^{}]*)\}", "\n\n### $1\n\n", RegexOptions.None, RegexTimeout);
        text = Regex.Replace(text, @"\\subsubsection\*?\{([^{}]*)\}", "\n\n#### $1\n\n", RegexOptions.None, RegexTimeout);
        text = Regex.Replace(text, @"\\(?:textbf|bf)\{([^{}]*)\}", "**$1**", RegexOptions.None, RegexTimeout);
        text = Regex.Replace(text, @"\\(?:emph|textit|it)\{([^{}]*)\}", "*$1*", RegexOptions.None, RegexTimeout);
        text = Regex.Replace(text, @"\\texttt\{([^{}]*)\}", "`$1`", RegexOptions.None, RegexTimeout);
        text = Regex.Replace(text, @"\\(?:label|ref|eqref|cite|bibliography|bibliographystyle)\{[^{}]*\}", string.Empty, RegexOptions.None, RegexTimeout);
        text = Regex.Replace(text, @"\\item\b\s*", "- ", RegexOptions.None, RegexTimeout);
        text = Regex.Replace(text, @"\\(?:begin|end)\{(itemize|enumerate|description)\}", "\n", RegexOptions.None, RegexTimeout);
        text = Regex.Replace(text, @"\\(?:noindent|newpage|clearpage|maketitle|tableofcontents|centering|small|large|Large)\b", string.Empty, RegexOptions.None, RegexTimeout);
        text = text.Replace("~", " ", StringComparison.Ordinal)
            .Replace("\\,", " ", StringComparison.Ordinal)
            .Replace("\\%", "%", StringComparison.Ordinal)
            .Replace("\\_", "_", StringComparison.Ordinal)
            .Replace("\\&", "&", StringComparison.Ordinal)
            .Replace("\\#", "#", StringComparison.Ordinal)
            .Replace("${", "$", StringComparison.Ordinal);
        text = Regex.Replace(text, @"\n{3,}", "\n\n", RegexOptions.None, RegexTimeout);
        return text.Trim() + "\n";
    }

    // ------------------------------------------------------------ R Markdown
    private static string RMarkdown(string text) =>
        Regex.Replace(text, @"^```\{([A-Za-z0-9_]+)[^\n]*\}", match => "```" + match.Groups[1].Value, RegexOptions.Multiline, RegexTimeout);
}
