using System.Text;
using MdViewer.Tests;

namespace MdViewer.Tests;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        if (args.Length > 0 && args.Contains("--ui-smoke"))
        {
            return UiSmoke.Run(args);
        }

        if (args.Length > 0 && args.Contains("--report"))
        {
            return Report.Run(args);
        }

        if (args.Length > 0 && args.Contains("--snapshot"))
        {
            return Snapshot.Run(args);
        }

        bool verbose = args.Contains("--verbose") || args.Contains("-v");
        Harness.Verbose = verbose;

        Console.WriteLine("MD.Viewer.Windows — test runner");

        ParserTests.Run();
        RenderTests.Run();
        MathTests.Run();
        MathCoverageTests.Run();
        MathExtensionsTests.Run();
        ThemeTests.Run();
        BehaviourTests.Run();
        DiagramTests.Run();
        MarkdownExtraTests.Run();
        GlossaryTests.Run();
        PrintTests.Run();
        FeatureTests.Run();
        SecurityTests.Run();
        AuditFixesTests.Run();
        StretchTests.Run();
        LocalizationTests.Run();
        SecurityHardeningTests.Run();
        SecurityReviewTests.Run();
        NetworkTests.Run();
        SelectionTests.Run();
        EditorFormatTests.Run();
        SearchReplaceTests.Run();
        HtmlRenderExportTests.Run();
        PaginationTests.Run();
        SyncTests.Run();
        InputFormatTests.Run();
        SafeHtmlTests.Run();
        LayoutPerformanceTests.Run();
        ExportFormatTests.Run();
        TableEditorTests.Run();
        AccessibilityTests.Run();
        DiagramAdapterTests.Run();
        ParserRobustnessTests.Run();
        CodeBlockTests.Run();
        ReadingSettingsTests.Run();
        UiLayoutTests.Run();
        MoreDiagramTests.Run();
        ProfileTests.Run();
        SlashCommandTests.Run();
        HtmlToMarkdownTests.Run();
        DocxTests.Run();
        AutosaveTests.Run();
        RenderCacheTests.Run();
        GoalsTests.Run();
        AuditRound2Tests.Run();
        FindInFilesTests.Run();
        LinkCheckerTests.Run();
        AutocompleteTests.Run();
        FuzzTests.Run();
        KeyMapTests.Run();
        AuditBugsTests.Run();
        BIntegrationTests.Run();
        DiagramMoreValidationTests.Run();
        ComplexObjectTests.Run();

        return Harness.Summarize();
    }
}






