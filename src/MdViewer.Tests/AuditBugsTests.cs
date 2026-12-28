using MdViewer.Core.Diagrams;
using MdViewer.Core.Markdown;
using MdViewer.Render;
using MdViewer.Render.Layout;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>Regression tests for defects found in the 1.7.0 code during the W09 audit.</summary>
internal static class AuditBugsTests
{
    public static void Run()
    {
        Harness.Suite("audit: old-code defects");

        Harness.Test("B01 gantt duration overflow is refused, large input never throws", () =>
        {
            const string huge = "gantt\n dateFormat YYYY-MM-DD\n section S\n task t :a1, 2020-01-01, 99999999999999999999d";
            Harness.False(MermaidDiagrams.TryParse(huge, out _, out string? error), "overflow duration rejected");
            Harness.Contains(error ?? string.Empty, "bad duration", "reason");
            const string years = "gantt\n dateFormat YYYY-MM-DD\n section S\n task t :a1, 2020-01-01, 99999y";
            Harness.False(MermaidDiagrams.TryParse(years, out _, out _), "out-of-range years rejected");

            const string normal = "gantt\n dateFormat YYYY-MM-DD\n section S\n task t :a1, 2020-01-01, 3d";
            Harness.True(MermaidDiagrams.TryParse(normal, out MermaidDiagram? model, out string? ok), $"normal parsed ({ok})");
            Harness.True(((GanttDiagram)model!).Sections[0].Tasks[0].End > ((GanttDiagram)model!).Sections[0].Tasks[0].Start, "duration applied");
        });

        Harness.Test("B02 pie refuses NaN and infinity", () =>
        {
            Harness.False(MermaidPie.TryParse("pie\n \"A\" : NaN", out _, out string? error), "NaN rejected");
            Harness.Contains(error ?? string.Empty, "bad value", "NaN reason");
            Harness.False(MermaidPie.TryParse("pie\n \"A\" : Infinity", out _, out _), "Infinity rejected");
            Harness.False(MermaidPie.TryParse("pie\n \"A\" : -5", out _, out _), "negative rejected");
            Harness.True(MermaidPie.TryParse("pie\n \"A\" : 5\n \"B\" : 2", out PieDiagram? pie, out _), "valid parsed");
            Harness.Equal(2, pie!.Slices.Count, "slices");
        });

        Harness.Test("W10 path guard stays correct after dead-code removal", () =>
        {
            Harness.True(MdViewer.Core.Text.PathGuard.IsNetworkPath(@"\\server\share\a.md"), "UNC network");
            Harness.False(MdViewer.Core.Text.PathGuard.IsNetworkPath(@"C:\docs\a.md"), "local path");
            Harness.True(MdViewer.Core.Text.PathGuard.IsDevicePath(@"\\.\pipe\x"), "device path");
            Harness.False(MdViewer.Core.Text.PathGuard.IsNetworkPath(@"\\.\pipe\x"), "device is not network");
        });

        Harness.Test("B04 block columns are bounded", () =>
        {
            const string source = "block-beta\ncolumns 1000000000\n a[One]";
            Harness.True(MermaidBlockBeta.TryParse(source, out BlockDiagram? diagram, out string? error), $"parsed ({error})");
            Harness.True(diagram!.Columns <= 12, $"columns bounded: {diagram.Columns}");
            DocumentLayout layout;
            MarkdownDocument document = new MarkdownParser().Parse("```mermaid\n" + source + "\n```");
            using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetDocument(document);
            layout = renderer.EnsureLayout(700f)!;
            Harness.True(layout.Blocks[0].Width > 0f && !float.IsNaN(layout.Blocks[0].Width), "sane layout width");
        });
    }
}
