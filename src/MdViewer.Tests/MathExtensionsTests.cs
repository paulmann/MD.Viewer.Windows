using MdViewer.Core.Formulas;

namespace MdViewer.Tests;

/// <summary>Physics, chemistry, units, equation tags, colours and macros in the TeX engine.</summary>
public static class MathExtensionsTests
{
    public static void Run()
    {
        Harness.Suite("math extensions");

        Harness.Test("physics symbols resolve to their glyphs", () =>
        {
            Harness.Equal("Ω", Plain("\\ohm"), "ohm");
            Harness.Equal("Å", Plain("\\angstrom"), "angstrom");
            Harness.Equal("µ", Plain("\\micro"), "micro");
            Harness.Equal("°C", Plain("\\celsius"), "celsius");
            Harness.Contains(Plain("R = 10\\,\\ohm"), "Ω", "ohm in a formula");
        });

        Harness.Test("siunitx-style quantities and units", () =>
        {
            string qty = Plain("\\qty{5}{\\milli\\volt}");
            Harness.Contains(qty, "5", "value");
            Harness.Contains(qty, "mV", "millivolt");
            string unit = Plain("\\si{\\kilo\\gram\\meter\\per\\second\\squared}");
            Harness.Contains(unit, "kg", "kilogram");
            Harness.Contains(unit, "m/s", "per second");
            Harness.Contains(unit, "2", "squared");
            string celsius = Plain("\\qty{25}{\\celsius}");
            Harness.Contains(celsius, "25", "number");
            Harness.Contains(celsius, "°C", "degree Celsius");
        });

        Harness.Test("mhchem chemistry formats counts, charges and arrows", () =>
        {
            string plain = Plain("\\ce{2H2O -> 2H2 + O2}");
            Harness.Contains(plain, "H", "element");
            Harness.Contains(plain, "→", "arrow");
            Harness.Contains(plain, "2", "subscript count kept");
            string ions = Plain("\\ce{Na+ + Cl- -> NaCl}");
            Harness.Contains(ions, "+", "charge/plus");
            string eq = Plain("\\ce{N2 + 3H2 <=> 2NH3}");
            Harness.Contains(eq, "⇌", "equilibrium arrow");
            MathLines lines = MathParser.Parse("\\ce{H2SO4}", false);
            Harness.False(lines.HasErrors, "chemistry parses cleanly");
        });

        Harness.Test("bra-ket and derivatives", () =>
        {
            Harness.Contains(Plain("\\ket{\\psi}"), "|", "ket bar");
            Harness.Contains(Plain("\\ket{\\psi}"), "⟩", "ket angle");
            Harness.Contains(Plain("\\bra{\\psi}"), "⟨", "bra angle");
            Harness.Contains(Plain("\\braket{\\phi|\\psi}"), "|", "braket body");
            Harness.Equal("df/dx", Plain("\\dv{f}{x}"), "dv");
            Harness.Equal("∂f/∂x", Plain("\\pdv{f}{x}"), "pdv");
        });

        Harness.Test("equation tags are captured and eqref resolves them", () =>
        {
            MathLines tagged = MathParser.Parse("E = mc^2 \\tag{7}", true);
            Harness.Equal("7", tagged.Tag ?? string.Empty, "tag");
            var labels = EquationTags.Collect(["E = mc^2 \\label{eq:e}\\tag{7}", "x = 1"]);
            Harness.Equal("7", labels["eq:e"], "label collected");
            Harness.Equal("\\text{(7)}", EquationTags.Substitute("\\eqref{eq:e}", labels), "reference substituted");
            Harness.Equal("\\text{(??)}", EquationTags.Substitute("\\eqref{missing}", labels), "unknown reference");
        });

        Harness.Test("colors wrap the body and parse", () =>
        {
            MathLines lines = MathParser.Parse("\\textcolor{red}{x+1}", false);
            Harness.False(lines.HasErrors, "no errors");
            Harness.Equal("x+1", Plain("\\textcolor{red}{x+1}"), "plain text");
            Harness.True(lines.Rows[0].Children.OfType<MathColor>().Any(), "MathColor node");
            Harness.Equal("red", lines.Rows[0].Children.OfType<MathColor>().First().Color, "colour name preserved");
            MathLines hex = MathParser.Parse("\\color{#00ff00}{y}", false);
            Harness.True(hex.Rows[0].Children.OfType<MathColor>().Any(), "color command");
        });

        Harness.Test("newcommand macros expand with arguments", () =>
        {
            Harness.Contains(MathMacros.Expand("\\newcommand{\\R}{\\mathbb{R}} \\R^2"), "\\mathbb{R}", "no-arg macro");
            string expanded = MathMacros.Expand("\\newcommand{\\sq}[1]{#1^2} \\sq{x}");
            Harness.Contains(expanded, "x^2", "argument substitution");
            Harness.Equal("a + a", MathMacros.Expand("\\def\\x{a} \\x + \\x").Trim(), "def");
        });
    }


    private static string Plain(string tex, bool display = false) => MathParser.ToPlainText(tex, display);
}
