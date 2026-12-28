using System.Text;
using System.Text.RegularExpressions;

namespace MdViewer.Core.Formulas;

/// <summary>Resolves \eqref references against \label/\tag pairs collected from a document.</summary>
public static class EquationTags
{
    private static readonly Regex LabelRegex = new(@"\\label\s*\{([^{}]*)\}", RegexOptions.Compiled, TimeSpan.FromSeconds(1));
    private static readonly Regex TagRegex = new(@"\\tag\*?\s*\{([^{}]*)\}", RegexOptions.Compiled, TimeSpan.FromSeconds(1));
    private static readonly Regex EqRefRegex = new(@"\\eqref\s*\{([^{}]*)\}", RegexOptions.Compiled, TimeSpan.FromSeconds(1));

    public static Dictionary<string, string> Collect(IEnumerable<string> formulas)
    {
        var labels = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string tex in formulas)
        {
            string? tag = null;
            foreach (Match match in TagRegex.Matches(tex))
            {
                tag = match.Groups[1].Value.Trim();
            }

            if (tag is null)
            {
                continue;
            }

            foreach (Match match in LabelRegex.Matches(tex))
            {
                string name = match.Groups[1].Value.Trim();
                if (name.Length > 0)
                {
                    labels[name] = tag;
                }
            }
        }

        return labels;
    }

    public static string Substitute(string tex, IReadOnlyDictionary<string, string>? labels)
    {
        if (labels is null || labels.Count == 0 || !tex.Contains("\\eqref", StringComparison.Ordinal))
        {
            return tex;
        }

        return EqRefRegex.Replace(tex, match =>
        {
            string name = match.Groups[1].Value.Trim();
            return labels.TryGetValue(name, out string? tag) ? "\\text{(" + tag + ")}" : "\\text{(??)}";
        });
    }
}

/// <summary>Expands \newcommand / \renewcommand / \def macros before parsing.</summary>
public static class MathMacros
{
    private const int MaxPasses = 10;
    private const int MaxLength = 200_000;

    public static string Expand(string tex)
    {
        if (string.IsNullOrEmpty(tex)
            || (!tex.Contains("\\newcommand", StringComparison.Ordinal)
                && !tex.Contains("\\renewcommand", StringComparison.Ordinal)
                && !tex.Contains("\\providecommand", StringComparison.Ordinal)
                && !tex.Contains("\\def", StringComparison.Ordinal)))
        {
            return tex;
        }

        var macros = new Dictionary<string, (int Args, string Body)>(StringComparer.Ordinal);
        string remaining = ExtractDefinitions(tex, macros);
        if (macros.Count == 0)
        {
            return tex;
        }

        string result = remaining;
        for (int pass = 0; pass < MaxPasses; pass++)
        {
            if (!SubstituteOnce(result, macros, out string next))
            {
                break;
            }

            result = next;
            if (result.Length > MaxLength)
            {
                break;
            }
        }

        return result;
    }

    internal static string ReadGroup(string text, ref int index)
    {
        // index points at '{'
        int depth = 1;
        index++;
        int start = index;
        while (index < text.Length && depth > 0)
        {
            char c = text[index];
            if (c == '{')
            {
                depth++;
            }
            else if (c == '}')
            {
                depth--;
                if (depth == 0)
                {
                    string content = text[start..index];
                    index++;
                    return content;
                }
            }

            index++;
        }

        return text[start..];
    }

    private static string ExtractDefinitions(string tex, Dictionary<string, (int Args, string Body)> macros)
    {
        var sb = new StringBuilder(tex.Length);
        int i = 0;
        while (i < tex.Length)
        {
            if (tex[i] == '\\')
            {
                int start = i + 1;
                int end = start;
                while (end < tex.Length && char.IsAsciiLetter(tex[end]))
                {
                    end++;
                }

                string word = tex[start..end];
                if (word is "newcommand" or "renewcommand" or "providecommand" or "def")
                {
                    int cursor = end;
                    SkipSpaces(tex, ref cursor);
                    if (word == "def")
                    {
                        if (cursor < tex.Length && tex[cursor] == '\\')
                        {
                            cursor++;
                            int nameStart = cursor;
                            while (cursor < tex.Length && char.IsAsciiLetter(tex[cursor]))
                            {
                                cursor++;
                            }

                            string name = tex[nameStart..cursor];
                            int head = cursor;
                            while (cursor < tex.Length && tex[cursor] != '{' && tex[cursor] != '\\')
                            {
                                cursor++;
                            }

                            string paramsText = tex[head..cursor];
                            SkipSpaces(tex, ref cursor);
                            if (name.Length > 0 && cursor < tex.Length && tex[cursor] == '{')
                            {
                                string body = ReadGroup(tex, ref cursor);
                                macros[name] = (paramsText.Count(ch => ch == '#'), body);
                                i = cursor;
                                continue;
                            }
                        }
                    }
                    else
                    {
                        bool braced = cursor < tex.Length && tex[cursor] == '{';
                        if (braced)
                        {
                            cursor++;
                            SkipSpaces(tex, ref cursor);
                        }

                        if (cursor < tex.Length && tex[cursor] == '\\')
                        {
                            cursor++;
                            int nameStart = cursor;
                            while (cursor < tex.Length && char.IsAsciiLetter(tex[cursor]))
                            {
                                cursor++;
                            }

                            string name = tex[nameStart..cursor];
                            SkipSpaces(tex, ref cursor);
                            if (braced)
                            {
                                if (cursor < tex.Length && tex[cursor] == '}')
                                {
                                    cursor++;
                                }
                            }

                            int args = 0;
                            SkipSpaces(tex, ref cursor);
                            if (cursor < tex.Length && tex[cursor] == '[')
                            {
                                int close = tex.IndexOf(']', cursor + 1);
                                if (close > cursor)
                                {
                                    _ = int.TryParse(tex[(cursor + 1)..close].Trim(), out args);
                                    cursor = close + 1;
                                }
                            }

                            SkipSpaces(tex, ref cursor);
                            if (name.Length > 0 && cursor < tex.Length && tex[cursor] == '{')
                            {
                                string body = ReadGroup(tex, ref cursor);
                                macros[name] = (Math.Clamp(args, 0, 9), body);
                                i = cursor;
                                continue;
                            }
                        }
                    }
                }
            }

            sb.Append(tex[i]);
            i++;
        }

        return sb.ToString();
    }

    private static bool SubstituteOnce(string input, Dictionary<string, (int Args, string Body)> macros, out string result)
    {
        var sb = new StringBuilder(input.Length);
        bool changed = false;
        int i = 0;

        while (i < input.Length)
        {
            if (input[i] == '\\' && i + 1 < input.Length && char.IsAsciiLetter(input[i + 1]))
            {
                int start = i + 1;
                int end = start;
                while (end < input.Length && char.IsAsciiLetter(input[end]))
                {
                    end++;
                }

                string name = input[start..end];
                if (macros.TryGetValue(name, out (int Args, string Body) macro))
                {
                    int cursor = end;
                    var arguments = new string[macro.Args];
                    bool ok = true;
                    for (int a = 0; a < macro.Args; a++)
                    {
                        SkipSpaces(input, ref cursor);
                        if (cursor >= input.Length)
                        {
                            ok = false;
                            break;
                        }

                        if (input[cursor] == '{')
                        {
                            arguments[a] = ReadGroup(input, ref cursor);
                        }
                        else if (input[cursor] == '\\')
                        {
                            int argStart = cursor;
                            cursor++;
                            if (cursor < input.Length && char.IsAsciiLetter(input[cursor]))
                            {
                                while (cursor < input.Length && char.IsAsciiLetter(input[cursor]))
                                {
                                    cursor++;
                                }
                            }
                            else if (cursor < input.Length)
                            {
                                cursor++;
                            }

                            arguments[a] = input[argStart..cursor];
                        }
                        else
                        {
                            arguments[a] = input[cursor].ToString();
                            cursor++;
                        }
                    }

                    if (ok)
                    {
                        string replacement = macro.Body;
                        for (int a = 0; a < arguments.Length; a++)
                        {
                            replacement = replacement.Replace("#" + (a + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), arguments[a], StringComparison.Ordinal);
                        }

                        sb.Append(replacement);
                        changed = true;
                        i = cursor;
                        continue;
                    }
                }
            }

            sb.Append(input[i]);
            i++;
        }

        result = sb.ToString();
        return changed;
    }

    private static void SkipSpaces(string text, ref int index)
    {
        while (index < text.Length && char.IsWhiteSpace(text[index]))
        {
            index++;
        }
    }
}

/// <summary>Formatters for mhchem (\ce, \pu) and siunitx (\si, \qty, \unit) commands.</summary>
public static class MathExtensions
{
    private static readonly Dictionary<string, string> UnitNames = new(StringComparer.Ordinal)
    {
        ["volt"] = "V",
        ["ampere"] = "A",
        ["ohm"] = "Ω",
        ["siemens"] = "S",
        ["farad"] = "F",
        ["henry"] = "H",
        ["tesla"] = "T",
        ["weber"] = "Wb",
        ["coulomb"] = "C",
        ["kelvin"] = "K",
        ["celsius"] = "°C",
        ["watt"] = "W",
        ["joule"] = "J",
        ["newton"] = "N",
        ["pascal"] = "Pa",
        ["hertz"] = "Hz",
        ["meter"] = "m",
        ["metre"] = "m",
        ["second"] = "s",
        ["gram"] = "g",
        ["kilogram"] = "kg",
        ["mole"] = "mol",
        ["candela"] = "cd",
        ["liter"] = "L",
        ["litre"] = "L",
        ["minute"] = "min",
        ["hour"] = "h",
        ["day"] = "d",
        ["degree"] = "°",
        ["arcminute"] = "′",
        ["arcsecond"] = "″",
        ["radian"] = "rad",
        ["steradian"] = "sr",
        ["becquerel"] = "Bq",
        ["gray"] = "Gy",
        ["sievert"] = "Sv",
        ["katal"] = "kat",
        ["bar"] = "bar",
        ["electronvolt"] = "eV",
        ["dalton"] = "Da",
        ["astronomicalunit"] = "au",
        ["angstrom"] = "Å",
        ["percent"] = "%",
        ["revolution"] = "rev",
        ["lumen"] = "lm",
        ["lux"] = "lx",
        ["molar"] = "M",
        ["molperliter"] = "mol/L",
    };

    private static readonly Dictionary<string, string> UnitPrefixes = new(StringComparer.Ordinal)
    {
        ["yocto"] = "y",
        ["zepto"] = "z",
        ["atto"] = "a",
        ["femto"] = "f",
        ["pico"] = "p",
        ["nano"] = "n",
        ["micro"] = "µ",
        ["milli"] = "m",
        ["centi"] = "c",
        ["deci"] = "d",
        ["deca"] = "da",
        ["hecto"] = "h",
        ["kilo"] = "k",
        ["mega"] = "M",
        ["giga"] = "G",
        ["tera"] = "T",
        ["peta"] = "P",
        ["exa"] = "E",
        ["zetta"] = "Z",
        ["yotta"] = "Y",
    };

    private static readonly (string Pattern, string Glyph)[] Arrows =
    [
        ("<=>", "⇌"), ("<->", "↔"), ("-->", "→"), ("->", "→"), ("=>", "⇒"), ("<-", "←"),
    ];

    /// <summary>mhchem \ce{H2SO4}: element letters upright, counts as subscripts, charges as superscripts.</summary>
    public static MathNode Chemistry(string raw)
    {
        var nodes = new List<MathNode>();
        var text = new StringBuilder();
        bool afterAtom = false;

        void Flush()
        {
            if (text.Length > 0)
            {
                nodes.Add(new MathText(text.ToString(), MathTextStyle.Upright));
                text.Clear();
            }
        }

        int i = 0;
        while (i < raw.Length)
        {
            char c = raw[i];
            if (char.IsWhiteSpace(c))
            {
                Flush();
                nodes.Add(new MathSpace(0.22f));
                afterAtom = false;
                i++;
                continue;
            }

            if (c is '^' or '_')
            {
                bool superscript = c == '^';
                i++;
                string argument;
                if (i < raw.Length && raw[i] == '{')
                {
                    argument = MathMacros.ReadGroup(raw, ref i);
                }
                else
                {
                    int start = i;
                    if (i < raw.Length && raw[i] is '+' or '-')
                    {
                        i++;
                    }

                    while (i < raw.Length && (char.IsAsciiDigit(raw[i]) || raw[i] is '+' or '-'))
                    {
                        i++;
                    }

                    if (i == start && i < raw.Length)
                    {
                        i++;
                    }

                    argument = raw[start..i];
                }

                Flush();
                var scriptText = new MathText(argument, MathTextStyle.Upright);
                nodes.Add(ScriptMark(scriptText, superscript));
                afterAtom = true;
                continue;
            }

            if (char.IsAsciiDigit(c) && afterAtom)
            {
                int start = i;
                while (i < raw.Length && (char.IsAsciiDigit(raw[i]) || raw[i] == '.'))
                {
                    i++;
                }

                Flush();
                nodes.Add(new MathScripts(null, new MathText(raw[start..i], MathTextStyle.Upright), null));
                continue;
            }

            bool arrow = false;
            foreach ((string pattern, string glyph) in Arrows)
            {
                if (string.CompareOrdinal(raw, i, pattern, 0, pattern.Length) == 0)
                {
                    Flush();
                    nodes.Add(new MathText(glyph, MathTextStyle.Upright));
                    i += pattern.Length;
                    afterAtom = false;
                    arrow = true;
                    break;
                }
            }

            if (arrow)
            {
                continue;
            }

            if (c == '+')
            {
                Flush();
                nodes.Add(new MathText("+", MathTextStyle.Upright));
                afterAtom = false;
                i++;
                continue;
            }

            if (c == '*')
            {
                Flush();
                nodes.Add(new MathText("·", MathTextStyle.Upright));
                afterAtom = false;
                i++;
                continue;
            }

            text.Append(c);
            afterAtom = char.IsAsciiLetter(c) || c is ')' or ']';
            i++;
        }

        Flush();
        return nodes.Count == 0 ? MathRow.Empty : nodes.Count == 1 ? nodes[0] : new MathRow(nodes);
    }

    /// <summary>siunitx-style unit expression: \milli\volt\per\second\squared → mV/s².</summary>
    public static MathNode Units(string raw)
    {
        var nodes = new List<MathNode>();
        var text = new StringBuilder();
        bool lastUnit = false;

        void Flush()
        {
            if (text.Length > 0)
            {
                nodes.Add(new MathText(text.ToString(), MathTextStyle.Upright));
                text.Clear();
            }
        }

        int i = 0;
        while (i < raw.Length)
        {
            char c = raw[i];
            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }

            if (c == '\\')
            {
                int start = ++i;
                while (i < raw.Length && char.IsAsciiLetter(raw[i]))
                {
                    i++;
                }

                string name = raw[start..i];
                if (name == "per")
                {
                    Flush();
                    nodes.Add(new MathText("/", MathTextStyle.Upright));
                    lastUnit = false;
                    continue;
                }

                if (name == "squared" || name == "cubed")
                {
                    Flush();
                    string digit = name == "squared" ? "2" : "3";
                    nodes.Add(new MathScripts(null, null, new MathText(digit, MathTextStyle.Upright)));
                    continue;
                }

                if (name is "tothe" or "raiseto")
                {
                    if (i < raw.Length && raw[i] == '{')
                    {
                        string arg = MathMacros.ReadGroup(raw, ref i);
                        Flush();
                        nodes.Add(new MathScripts(null, null, new MathText(arg, MathTextStyle.Upright)));
                    }

                    continue;
                }

                if (name is "of" or "cancel" or "unit")
                {
                    continue;
                }

                if (UnitPrefixes.TryGetValue(name, out string? prefix))
                {
                    text.Append(prefix);
                    continue;
                }

                if (UnitNames.TryGetValue(name, out string? unit))
                {
                    if (lastUnit)
                    {
                        Flush();
                        nodes.Add(new MathSpace(0.14f));
                    }

                    text.Append(unit);
                    lastUnit = true;
                    continue;
                }

                text.Append(name);
                lastUnit = true;
                continue;
            }

            if (c == '{')
            {
                string group = MathMacros.ReadGroup(raw, ref i);
                Flush();
                nodes.Add(Units(group));
                continue;
            }

            text.Append(c);
            lastUnit = char.IsAsciiLetter(c) || c == '°';
            i++;
        }

        Flush();
        return nodes.Count == 0 ? MathRow.Empty : nodes.Count == 1 ? nodes[0] : new MathRow(nodes);
    }

    /// <summary>\qty{5}{\milli\volt}: a value, a thin space and its unit.</summary>
    public static MathNode Quantity(string valueTex, string unitRaw, int maxDepth)
    {
        MathLines parsed = MathParser.Parse(valueTex, false, maxDepth);
        MathNode value = parsed.Rows.Count > 0 ? parsed.Rows[0] : MathRow.Empty;
        MathNode unit = Units(unitRaw);
        return new MathRow([value, new MathSpace(0.2f), unit]);
    }

    /// <summary>\pu{1.5e3 kJ}: a number followed by a unit expression.</summary>
    public static MathNode PhysicalUnit(string raw)
    {
        string trimmed = raw.Trim();
        int split = 0;
        while (split < trimmed.Length && (char.IsAsciiDigit(trimmed[split]) || trimmed[split] is '.' or ',' or '+' or '-' or 'e' or 'E'))
        {
            split++;
        }

        if (split > 0 && split < trimmed.Length && char.IsWhiteSpace(trimmed[split]))
        {
            string number = trimmed[..split].Replace(',', '.');
            string rest = trimmed[split..].Trim();
            return new MathRow(
            [
                new MathText(number, MathTextStyle.Upright),
                new MathSpace(0.2f),
                Units(rest),
            ]);
        }

        return Units(trimmed);
    }

    private static MathNode ScriptMark(MathNode script, bool superscript) =>
        superscript
            ? new MathScripts(null, null, script)
            : new MathScripts(null, script, null);
}
