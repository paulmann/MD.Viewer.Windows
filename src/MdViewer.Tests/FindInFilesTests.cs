using System.Text;
using MdViewer.App;

namespace MdViewer.Tests;

/// <summary>W11: folder search engine (options, filters, limits, cancellation).</summary>
public static class FindInFilesTests
{
    public static void Run()
    {
        Harness.Suite("find in files");

        string root = Path.Combine(Path.GetTempPath(), "mdview-fif-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(root);
            Directory.CreateDirectory(Path.Combine(root, "sub"));
            File.WriteAllText(Path.Combine(root, "a.md"), "# Alpha\nNeedle here\nneedle again\n", new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(root, "b.txt"), "No match\nneedle two\n", new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(root, "sub", "c.md"), "needle in sub\nNeedles plural\n", new UTF8Encoding(false));
            File.WriteAllBytes(Path.Combine(root, "bin.dat"), [0x6E, 0x65, 0x65, 0x64, 0x00, 0x6C, 0x65]);
            File.WriteAllText(Path.Combine(root, "big.md"), "needle " + new string('x', 5000), new UTF8Encoding(false));

            Harness.Test("search is case-insensitive by default and spans subfolders", () =>
            {
                FindInFilesResult result = FindInFiles.Search(new FindInFilesOptions(root, "needle"));
                Harness.Equal(6, result.Hits.Count, "hits");
                Harness.True(result.Hits.Any(h => h.Path.EndsWith("c.md")), "subfolder");
            });

            Harness.Test("case-sensitive, whole-word and regex modes narrow matches", () =>
            {
                FindInFilesResult sensitive = FindInFiles.Search(new FindInFilesOptions(root, "Needle", CaseSensitive: true));
                Harness.Equal(2, sensitive.Hits.Count, "Needle and Needles");
                FindInFilesResult word = FindInFiles.Search(new FindInFilesOptions(root, "needle", WholeWord: true));
                Harness.Equal(5, word.Hits.Count, "whole word excludes Needles");
                FindInFilesResult regex = FindInFiles.Search(new FindInFilesOptions(root, "needl(e|es)", Regex: true));
                Harness.True(regex.Hits.Count >= 3, "regex hits");
            });

            Harness.Test("file pattern, binary and size limits apply", () =>
            {
                FindInFilesResult md = FindInFiles.Search(new FindInFilesOptions(root, "needle", FilePattern: "*.md"));
                Harness.Equal(5, md.Hits.Count, "only .md files");
                Harness.False(md.Hits.Any(h => h.Path.EndsWith("b.txt", StringComparison.OrdinalIgnoreCase)), "txt excluded");
                FindInFilesResult small = FindInFiles.Search(new FindInFilesOptions(root, "needle", MaxFileBytes: 100));
                Harness.False(small.Hits.Any(h => h.Path.EndsWith("big.md")), "oversized skipped");
                Harness.False(small.Hits.Any(h => h.Path.EndsWith("bin.dat")), "binary skipped");
            });

            Harness.Test("result limit, cancellation and invalid regex are handled", () =>
            {
                FindInFilesResult limited = FindInFiles.Search(new FindInFilesOptions(root, "needle", MaxResults: 1));
                Harness.Equal(1, limited.Hits.Count, "one hit");
                Harness.True(limited.Truncated, "truncated flag");
                using var cts = new CancellationTokenSource();
                cts.Cancel();
                FindInFilesResult canceled = FindInFiles.Search(new FindInFilesOptions(root, "needle"), cts.Token);
                Harness.True(canceled.Canceled, "canceled flag");
                Harness.Equal(0, canceled.Hits.Count, "no hits after cancel");
                FindInFilesResult badRegex = FindInFiles.Search(new FindInFilesOptions(root, "[", Regex: true));
                Harness.Equal(0, badRegex.Hits.Count, "invalid regex returns empty");
                FindInFilesResult missing = FindInFiles.Search(new FindInFilesOptions(Path.Combine(root, "nope"), "x"));
                Harness.Equal(0, missing.Hits.Count, "missing root");
            });

            Harness.Test("dialog constructs and exposes the wiring", () =>
            {
                using var dialog = new FindInFilesDialog(root);
                Harness.Equal(0, dialog.LastResult?.Hits.Count ?? 0, "no result yet");
                Harness.Contains(L.T("menu.findInFiles"), "files", "menu label");
            });
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }
        }

        Harness.Test("find-in-files labels exist in all six languages", () =>
        {
            try
            {
                foreach (string language in L.SupportedLanguages)
                {
                    L.Use(language);
                    foreach (string key in new[] { "menu.findInFiles", "findInFiles.title", "findInFiles.query", "findInFiles.search", "findInFiles.none" })
                    {
                        Harness.True(L.T(key) != key, $"{language}:{key}");
                    }
                }
            }
            finally
            {
                L.Use("en");
            }
        });
    }
}
