using System.Drawing;
using System.Text;
using System.Windows.Forms;
using MdViewer.App;
using MdViewer.Core.Markdown;
using MdViewer.Core.Text;
using MdViewer.Render;
using MdViewer.Render.Media;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>Regression tests for the 1.4.1 security-audit fixes (FIX-01 … FIX-08, HARD-02).</summary>
public static class AuditFixesTests
{
    private static string WriteTemp(string text, string extension = ".md")
    {
        string path = Path.Combine(Path.GetTempPath(), "mdview-audit-" + Guid.NewGuid().ToString("N") + extension);
        File.WriteAllText(path, text);
        return path;
    }

    public static void Run()
    {
        LinkPolicyFixTests();
    }

    private static void LinkPolicyFixTests()
    {
        Harness.Suite("link policy fixes");

        Harness.Test("executable link is not launched", () =>
        {
            Harness.True(LinkPolicy.IsExecutableExtension("setup.exe"), "exe");
            Harness.True(LinkPolicy.IsExecutableExtension("evil.hta"), "hta");
            Harness.True(LinkPolicy.IsExecutableExtension("run.bat"), "bat");
            Harness.False(LinkPolicy.IsExecutableExtension("notes.txt"), "txt is safe");
            Harness.False(LinkPolicy.IsExecutableExtension("photo.png"), "png is safe");
            Harness.False(LinkPolicy.IsOpenableDocument("setup.exe"), "exe is not openable");
            Harness.True(LinkPolicy.IsOpenableDocument("notes.txt"), "txt is openable");
            Harness.True(LinkPolicy.IsOpenableDocument("img.png"), "png is openable");
            Harness.True(LinkPolicy.IsOpenableDocument("doc.pdf"), "pdf is openable");
        });

        Harness.Test("file scheme resolves via Uri", () =>
        {
            Harness.True(LinkPolicy.TryResolveLocal("file:C:/x.md", @"C:\docs", out string first, out string? reason1), "file:C:/x.md: " + reason1);
            Harness.Equal(@"C:\x.md", first, "drive path");
            Harness.True(LinkPolicy.TryResolveLocal("file:///C:/x.md", @"C:\docs", out string second, out string? reason2), "file:///C:/x.md: " + reason2);
            Harness.Equal(@"C:\x.md", second, "uri path");
            Harness.False(LinkPolicy.TryResolveLocal("file://server/share/x.md", @"C:\docs", out _, out string? reason3), "UNC rejected");
            Harness.Equal("network path", reason3, "UNC reason");
        });

        Harness.Test("path traversal requires confirmation", () =>
        {
            Harness.True(LinkPolicy.TryResolveLocal(@"..\..\evil.exe", @"C:\docs\sub", out string escaped, out string? reason), "resolved: " + reason);
            Harness.True(LinkPolicy.RequiresConfirmation(escaped, @"C:\docs\sub"), "outside folder");
            Harness.True(LinkPolicy.IsExecutableExtension(escaped), "executable extension");
            Harness.False(LinkPolicy.RequiresConfirmation(Path.Combine(@"C:\docs\sub", "notes.txt"), @"C:\docs\sub"), "inside folder txt");
            Harness.False(LinkPolicy.RequiresConfirmation(Path.Combine(@"C:\docs\sub", "img.png"), @"C:\docs\sub"), "inside folder png");
            Harness.True(LinkPolicy.RequiresConfirmation(Path.Combine(@"C:\docs", "other.txt"), @"C:\docs\sub"), "outside folder txt");
        });
    }
}
