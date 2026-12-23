using MdViewer.App;

namespace MdViewer.Tests;

/// <summary>Regression tests for the merged HARD-01/HARD-02/VULN-08 hardening from ab/ragraf.</summary>
public static class SecurityHardeningTests
{
    public static void Run()
    {
        Harness.Suite("fix-08 cli export");
        Fix08Tests();
        Harness.Suite("hard-02 file guard");
        Hard02Tests();
    }

    private static void Hard02Tests()
    {
        Harness.Test("FileGuard size limit is enforced", () =>
        {
            Harness.True(FileGuard.CanOpen(FileGuard.MaxOpenFileBytes), "limit inclusive");
            Harness.False(FileGuard.CanOpen(FileGuard.MaxOpenFileBytes + 1), "over limit");
            Harness.False(FileGuard.CanOpen(-1), "negative");
            Harness.True(FileGuard.CanOpen(@"\\host\share\big.md", 10), "SMB path allowed");
            Harness.False(FileGuard.CanOpen(@"\\.\pipe\evil.md", 10), "device path refused");
            Harness.True(FileGuard.CanOpen(@"C:\doc.md", 10), "local path");
        });

        Harness.Test("FileGuard detects binary head", () =>
        {
            Harness.True(FileGuard.LooksBinary([0x4D, 0x5A, 0x00, 0x01]), "NUL byte");
            Harness.False(FileGuard.LooksBinary(System.Text.Encoding.UTF8.GetBytes("# Привет\n")), "text");
        });
    }

    private static void Fix08Tests()
    {
        Harness.Test("export refuses out equal to source", () =>
        {
            string dir = TempDir();
            string src = Path.Combine(dir, "doc.md");
            File.WriteAllText(src, "x");
            try
            {
                Harness.Equal(2, OutputGuard.ValidateExport(src, src, force: true), "equal source always refused");
            }
            finally
            {
                DeleteDir(dir);
            }
        });

        Harness.Test("export refuses overwrite without force", () =>
        {
            string dir = TempDir();
            string src = Path.Combine(dir, "doc.md");
            string existing = Path.Combine(dir, "out.html");
            string fresh = Path.Combine(dir, "new.html");
            File.WriteAllText(src, "x");
            File.WriteAllText(existing, "old");
            try
            {
                Harness.Equal(3, OutputGuard.ValidateExport(src, existing, force: false), "existing refused");
                Harness.Equal(0, OutputGuard.ValidateExport(src, existing, force: true), "force allows");
                Harness.Equal(0, OutputGuard.ValidateExport(src, fresh, force: false), "new file allowed");
                Harness.False(OutputGuard.CanWrite(existing, false), "CanWrite false");
                Harness.True(OutputGuard.CanWrite(existing, true), "CanWrite true with force");
            }
            finally
            {
                DeleteDir(dir);
            }
        });

        Harness.Test("HelpText documents --force", () =>
        {
            Harness.Contains(LaunchOptions.HelpText(), "--force", "help mentions force");
            LaunchOptions options = LaunchOptions.Parse(["--force"]);
            Harness.True(options.Force, "parsed");
        });
    }

    private static string TempDir()
    {
        string dir = Path.Combine(Path.GetTempPath(), "mdview-hard-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void DeleteDir(string dir)
    {
        try
        {
            Directory.Delete(dir, recursive: true);
        }
        catch
        {
            // best effort
        }
    }
}
