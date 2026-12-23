using System.Globalization;
using System.Text;

namespace MdViewer.Core.Markdown;

/// <summary>Minimal HTML entity support (named + numeric), no external tables.</summary>
public static class Entities
{
    private static readonly Dictionary<string, string> Named = new(StringComparer.Ordinal)
    {
        ["amp"] = "&", ["lt"] = "<", ["gt"] = ">", ["quot"] = "\"", ["apos"] = "'",
        ["nbsp"] = "\u00A0", ["ensp"] = "\u2002", ["emsp"] = "\u2003", ["thinsp"] = "\u2009",
        ["copy"] = "©", ["reg"] = "®", ["trade"] = "™", ["deg"] = "°", ["plusmn"] = "±",
        ["times"] = "×", ["divide"] = "÷", ["minus"] = "−", ["micro"] = "µ", ["para"] = "¶",
        ["sect"] = "§", ["middot"] = "·", ["bull"] = "•", ["hellip"] = "…",
        ["ndash"] = "–", ["mdash"] = "—", ["lsquo"] = "‘", ["rsquo"] = "’",
        ["ldquo"] = "“", ["rdquo"] = "”", ["laquo"] = "«", ["raquo"] = "»",
        ["dagger"] = "†", ["Dagger"] = "‡", ["larr"] = "←", ["uarr"] = "↑",
        ["rarr"] = "→", ["darr"] = "↓", ["harr"] = "↔", ["rArr"] = "⇒",
        ["lArr"] = "⇐", ["hArr"] = "⇔", ["forall"] = "∀", ["part"] = "∂",
        ["exist"] = "∃", ["empty"] = "∅", ["nabla"] = "∇", ["isin"] = "∈",
        ["notin"] = "∉", ["ni"] = "∋", ["prod"] = "∏", ["sum"] = "∑",
        ["lowast"] = "∗", ["radic"] = "√", ["prop"] = "∝", ["infin"] = "∞",
        ["ang"] = "∠", ["and"] = "∧", ["or"] = "∨", ["cap"] = "∩", ["cup"] = "∪",
        ["int"] = "∫", ["there4"] = "∴", ["sim"] = "∼", ["cong"] = "≅",
        ["asymp"] = "≈", ["ne"] = "≠", ["equiv"] = "≡", ["le"] = "≤", ["ge"] = "≥",
        ["sub"] = "⊂", ["sup"] = "⊃", ["nsub"] = "⊄", ["sube"] = "⊆", ["supe"] = "⊇",
        ["oplus"] = "⊕", ["otimes"] = "⊗", ["perp"] = "⊥", ["sdot"] = "⋅",
        ["lceil"] = "⌈", ["rceil"] = "⌉", ["lfloor"] = "⌊", ["rfloor"] = "⌋",
        ["lang"] = "〈", ["rang"] = "〉", ["loz"] = "◊", ["spades"] = "♠",
        ["clubs"] = "♣", ["hearts"] = "♥", ["diams"] = "♦", ["check"] = "✓",
        ["cross"] = "✗", ["star"] = "☆", ["starf"] = "★", ["nbsp2"] = "\u00A0",
        ["shy"] = "\u00AD", ["zwj"] = "\u200D", ["zwnj"] = "\u200C", ["lrm"] = "\u200E",
        ["rlm"] = "\u200F", ["iexcl"] = "¡", ["iquest"] = "¿", ["cent"] = "¢",
        ["pound"] = "£", ["curren"] = "¤", ["yen"] = "¥", ["euro"] = "€",
        ["beta"] = "β", ["alpha"] = "α", ["gamma"] = "γ", ["delta"] = "δ",
        ["pi"] = "π", ["sigma"] = "σ", ["omega"] = "ω", ["mu"] = "μ",

        // HTML5 Latin-1 letters and accented characters
        ["Agrave"] = "À", ["Aacute"] = "Á", ["Acirc"] = "Â", ["Atilde"] = "Ã", ["Auml"] = "Ä", ["Aring"] = "Å",
        ["AElig"] = "Æ", ["Ccedil"] = "Ç", ["Egrave"] = "È", ["Eacute"] = "É", ["Ecirc"] = "Ê", ["Euml"] = "Ë",
        ["Igrave"] = "Ì", ["Iacute"] = "Í", ["Icirc"] = "Î", ["Iuml"] = "Ï", ["ETH"] = "Ð", ["Ntilde"] = "Ñ",
        ["Ograve"] = "Ò", ["Oacute"] = "Ó", ["Ocirc"] = "Ô", ["Otilde"] = "Õ", ["Ouml"] = "Ö", ["Oslash"] = "Ø",
        ["Ugrave"] = "Ù", ["Uacute"] = "Ú", ["Ucirc"] = "Û", ["Uuml"] = "Ü", ["Yacute"] = "Ý", ["THORN"] = "Þ",
        ["szlig"] = "ß", ["agrave"] = "à", ["aacute"] = "á", ["acirc"] = "â", ["atilde"] = "ã", ["auml"] = "ä",
        ["aring"] = "å", ["aelig"] = "æ", ["ccedil"] = "ç", ["egrave"] = "è", ["eacute"] = "é", ["ecirc"] = "ê",
        ["euml"] = "ë", ["igrave"] = "ì", ["iacute"] = "í", ["icirc"] = "î", ["iuml"] = "ï", ["eth"] = "ð",
        ["ntilde"] = "ñ", ["ograve"] = "ò", ["oacute"] = "ó", ["ocirc"] = "ô", ["otilde"] = "õ", ["ouml"] = "ö",
        ["oslash"] = "ø", ["ugrave"] = "ù", ["uacute"] = "ú", ["ucirc"] = "û", ["uuml"] = "ü", ["yacute"] = "ý",
        ["thorn"] = "þ", ["yuml"] = "ÿ", ["OElig"] = "Œ", ["oelig"] = "œ", ["Scaron"] = "Š", ["scaron"] = "š",
        ["Yuml"] = "Ÿ", ["Zcaron"] = "Ž", ["zcaron"] = "ž", ["fnof"] = "ƒ", ["circ"] = "ˆ", ["tilde"] = "˜",

        // Greek alphabet
        ["Alpha"] = "Α", ["Beta"] = "Β", ["Gamma"] = "Γ", ["Delta"] = "Δ", ["Epsilon"] = "Ε", ["Zeta"] = "Ζ",
        ["Eta"] = "Η", ["Theta"] = "Θ", ["Iota"] = "Ι", ["Kappa"] = "Κ", ["Lambda"] = "Λ", ["Mu"] = "Μ", ["Nu"] = "Ν", ["Pi"] = "Π",
        ["Xi"] = "Ξ", ["Omicron"] = "Ο", ["Rho"] = "Ρ", ["Tau"] = "Τ", ["Upsilon"] = "Υ", ["Phi"] = "Φ",
        ["Chi"] = "Χ", ["Psi"] = "Ψ", ["Omega"] = "Ω", ["epsilon"] = "ε", ["zeta"] = "ζ", ["eta"] = "η",
        ["theta"] = "θ", ["iota"] = "ι", ["kappa"] = "κ", ["lambda"] = "λ", ["nu"] = "ν", ["xi"] = "ξ",
        ["omicron"] = "ο", ["rho"] = "ρ", ["tau"] = "τ", ["upsilon"] = "υ", ["phi"] = "φ", ["chi"] = "χ",
        ["psi"] = "ψ", ["thetasym"] = "ϑ", ["upsih"] = "ϒ", ["piv"] = "ϖ", ["varsigma"] = "ς",

        // Arrows and relations
        ["uArr"] = "⇑", ["dArr"] = "⇓", ["crarr"] = "↵", ["leftarrow"] = "←", ["rightarrow"] = "→",
        ["uparrow"] = "↑", ["downarrow"] = "↓", ["leftrightarrow"] = "↔", ["Leftarrow"] = "⇐", ["Rightarrow"] = "⇒",
        ["Uparrow"] = "⇑", ["Downarrow"] = "⇓", ["Leftrightarrow"] = "⇔", ["mapsto"] = "↦", ["to"] = "→",
        ["gets"] = "←", ["rightleftharpoons"] = "⇌", ["hookrightarrow"] = "↪", ["hookleftarrow"] = "↩",
        ["rightharpoonup"] = "⇀", ["leftharpoonup"] = "↼", ["longrightarrow"] = "⟶", ["longleftarrow"] = "⟵",
        ["Longleftarrow"] = "⟸", ["Longrightarrow"] = "⟹", ["Longleftrightarrow"] = "⟺", ["nearr"] = "↗",
        ["searr"] = "↘", ["swarr"] = "↙", ["nwarr"] = "↖", ["leftrightharpoons"] = "⇋",

        // Math and logic
        ["approx"] = "≈", ["simeq"] = "≃", ["ncong"] = "≇", ["nsim"] = "≁", ["napprox"] = "≉", ["nleq"] = "≰",
        ["ngeq"] = "≱", ["nsubset"] = "⊄", ["nsupset"] = "⊅", ["subseteq"] = "⊆", ["supseteq"] = "⊇",
        ["subsetneq"] = "⊊", ["supsetneq"] = "⊋", ["ll"] = "≪", ["gg"] = "≫", ["lll"] = "⋘", ["ggg"] = "⋙",
        ["neq"] = "≠", ["leq"] = "≤", ["geq"] = "≥", ["vee"] = "∨", ["wedge"] = "∧", ["ominus"] = "⊖",
        ["osol"] = "⊘", ["uplus"] = "⊎", ["sqcap"] = "⊓", ["sqcup"] = "⊔", ["sqsubset"] = "⊏", ["sqsupset"] = "⊐",
        ["sqsubseteq"] = "⊑", ["sqsupseteq"] = "⊒", ["bigcirc"] = "◯", ["setminus"] = "∖", ["smallsetminus"] = "∖",
        ["cdot"] = "·", ["ast"] = "∗", ["Star"] = "⋆", ["bigstar"] = "★", ["diamond"] = "⋄", ["backslash"] = "∖",
        ["iint"] = "∬", ["iiint"] = "∭", ["oint"] = "∮", ["coprod"] = "∐", ["nexist"] = "∄", ["not"] = "¬",
        ["neg"] = "¬", ["Prime"] = "″", ["prime"] = "′", ["tprime"] = "‴", ["because"] = "∵", ["therefore"] = "∴",
        ["colone"] = "≔", ["eqcolon"] = "≕", ["circeq"] = "≗", ["triangleq"] = "≜", ["doteq"] = "≐",
        ["varnothing"] = "∅", ["hbar"] = "ℏ", ["ell"] = "ℓ", ["wp"] = "℘", ["Re"] = "ℜ", ["Im"] = "ℑ",
        ["aleph"] = "ℵ", ["beth"] = "ℶ", ["gimel"] = "ℷ", ["daleth"] = "ℸ", ["angle"] = "∠", ["measuredangle"] = "∡",
        ["sphericalangle"] = "∢", ["complement"] = "∁", ["top"] = "⊤", ["bot"] = "⊥", ["vdash"] = "⊢",
        ["dashv"] = "⊣", ["models"] = "⊨", ["Vdash"] = "⊩", ["nvdash"] = "⊬", ["nvDash"] = "⊭", ["triangleleft"] = "◁",
        ["triangleright"] = "▷", ["bigtriangleup"] = "△", ["bigtriangledown"] = "▽", ["lozenge"] = "◊",
        ["blacklozenge"] = "◆", ["blacksquare"] = "■", ["square"] = "□", ["box"] = "□", ["cdots"] = "⋯",
        ["ldots"] = "…", ["dots"] = "…", ["vdots"] = "⋮", ["ddots"] = "⋱", ["adots"] = "⋰", ["dotsb"] = "⋯",

        // Fractions, numbers, punctuation and spacing
        ["half"] = "½", ["frac12"] = "½", ["frac13"] = "⅓", ["frac23"] = "⅔", ["frac14"] = "¼", ["frac34"] = "¾",
        ["frac15"] = "⅕", ["frac25"] = "⅖", ["frac35"] = "⅗", ["frac45"] = "⅘", ["frac16"] = "⅙", ["frac18"] = "⅛",
        ["frac38"] = "⅜", ["frac58"] = "⅝", ["frac78"] = "⅞", ["sup1"] = "¹", ["sup2"] = "²", ["sup3"] = "³",
        ["ordm"] = "º", ["ordf"] = "ª", ["permil"] = "‰", ["pertenk"] = "‱", ["sbquo"] = "‚", ["bdquo"] = "„",
        ["lsaquo"] = "‹", ["rsaquo"] = "›", ["oline"] = "‾", ["horbar"] = "―", ["dash"] = "‐", ["hyphen"] = "‐",
        ["verbar"] = "|", ["vert"] = "|", ["brvbar"] = "¦", ["numsp"] = "\u2007", ["puncsp"] = "\u2008",
        ["hairsp"] = "\u200A", ["emsp13"] = "\u2004", ["emsp14"] = "\u2005", ["ZeroWidthSpace"] = "\u200B",
        ["NoBreak"] = "\u2060", ["NewLine"] = "\n", ["Tab"] = "\t",

        // Symbols and misc
        ["female"] = "♀", ["male"] = "♂", ["sung"] = "♪", ["flat"] = "♭", ["natural"] = "♮", ["sharp"] = "♯",
        ["phone"] = "☎", ["llcorner"] = "⌞", ["lrcorner"] = "⌟", ["ulcorner"] = "⌜", ["urcorner"] = "⌝",
        ["LeftArrow"] = "←", ["RightArrow"] = "→", ["UpArrow"] = "↑", ["DownArrow"] = "↓", ["DownArrowUpArrow"] = "⇵",
        ["checkmark"] = "✓", ["Cross"] = "⨯", ["sext"] = "✶", ["maltese"] = "✠", ["sun"] = "☀", ["moon"] = "☾",
        ["comma"] = ",", ["period"] = ".", ["colon"] = ":", ["semi"] = ";", ["excl"] = "!", ["quest"] = "?",
        ["num"] = "#", ["dollar"] = "$", ["percnt"] = "%", ["lsquor"] = "‚", ["rsquor"] = "’", ["ldquor"] = "„",
        ["rdquor"] = "”", ["nldr"] = "‥", ["tdot"] = "⃛",
    };

    /// <summary>Decodes entities in a single pass; unknown entities stay verbatim.</summary>
    public static string Decode(string text)
    {
        int ampersand = text.IndexOf('&');
        if (ampersand < 0)
        {
            return text;
        }

        var sb = new StringBuilder(text.Length);
        sb.Append(text, 0, ampersand);

        for (int i = ampersand; i < text.Length; i++)
        {
            char c = text[i];
            if (c != '&')
            {
                sb.Append(c);
                continue;
            }

            int semicolon = text.IndexOf(';', i + 1);
            if (semicolon < 0 || semicolon - i > 40)
            {
                sb.Append(c);
                continue;
            }

            string name = text[(i + 1)..semicolon];
            if (TryResolve(name, out string? resolved))
            {
                sb.Append(resolved);
                i = semicolon;
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    private static bool TryResolve(string name, out string resolved)
    {
        resolved = string.Empty;
        if (name.Length == 0)
        {
            return false;
        }

        if (name[0] == '#')
        {
            bool hex = name.Length > 1 && (name[1] == 'x' || name[1] == 'X');
            string digits = hex ? name[2..] : name[1..];
            NumberStyles style = hex ? NumberStyles.HexNumber : NumberStyles.Integer;
            if (digits.Length == 0 || !int.TryParse(digits, style, CultureInfo.InvariantCulture, out int code))
            {
                return false;
            }

            // HTML5: NUL, surrogates and out-of-range values become U+FFFD.
            resolved = code == 0 || code > 0x10FFFF || (code >= 0xD800 && code <= 0xDFFF)
                ? "\uFFFD"
                : char.ConvertFromUtf32(code);
            return true;
        }

        return Named.TryGetValue(name, out resolved!);
    }
}
