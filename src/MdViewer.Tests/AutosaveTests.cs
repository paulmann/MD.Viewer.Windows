using MdViewer.App;

namespace MdViewer.Tests;

/// <summary>W06: draft autosave store, settings and MainForm restore.</summary>
public static class AutosaveTests
{
    public static void Run()
    {
        Harness.Suite("autosave & history");

        Harness.Test("autosave settings default to 15 seconds and clamp to 5..300", () =>
        {
            var settings = new AppSettings();
            Harness.Equal(15, settings.AutosaveSeconds, "default");
            Harness.Equal(15, settings.EffectiveAutosaveSeconds, "effective default");
            settings.AutosaveSeconds = 1;
            Harness.Equal(5, settings.EffectiveAutosaveSeconds, "lower clamp");
            settings.AutosaveSeconds = 9999;
            Harness.Equal(300, settings.EffectiveAutosaveSeconds, "upper clamp");
            settings.Reset();
            Harness.Equal(15, settings.AutosaveSeconds, "reset");
        });

        Harness.Test("store keys are SHA-256 hex and drafts round-trip", () =>
        {
            string temp = Path.Combine(Path.GetTempPath(), "mdview-autosave-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new AutosaveStore(Path.Combine(temp, "store"));
                string path = Path.Combine(temp, "doc.md");
                string key = AutosaveStore.KeyFor(path);
                Harness.Equal(64, key.Length, "sha-256 hex length");
                Harness.True(key.All(c => "0123456789abcdef".Contains(c)), "hex chars");
                Harness.Equal(key, AutosaveStore.KeyFor(path.ToUpperInvariant()), "case-insensitive path");
                Harness.False(store.TryLoad(path, out _), "empty store");
                Harness.True(store.Save(path, "# Draft\n"), "saved");
                Harness.True(store.TryLoad(path, out string text) && text == "# Draft\n", "loaded");
                Harness.True(File.Exists(Path.Combine(store.Directory, key + ".json")), "key-named file");
                store.Delete(path);
                Harness.False(store.TryLoad(path, out _), "deleted");
                Harness.Equal(0, store.Snapshots(path).Count, "snapshots removed");
            }
            finally
            {
                if (Directory.Exists(temp))
                {
                    Directory.Delete(temp, true);
                }
            }
        });

        Harness.Test("store rejects oversized text and keeps at most 20 snapshots", () =>
        {
            string temp = Path.Combine(Path.GetTempPath(), "mdview-autosave-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new AutosaveStore(Path.Combine(temp, "store"));
                string path = Path.Combine(temp, "doc.md");
                Harness.False(store.Save(path, new string('x', AutosaveStore.MaxTextChars + 1)), "too long rejected");
                Harness.False(store.Save(string.Empty, "text"), "no path rejected");
                for (int i = 0; i < 26; i++)
                {
                    Harness.True(store.Save(path, "line " + i), $"save {i}");
                }

                IReadOnlyList<string> snapshots = store.Snapshots(path);
                Harness.True(snapshots.Count <= AutosaveStore.MaxSnapshots, $"snapshots {snapshots.Count} <= {AutosaveStore.MaxSnapshots}");
                Harness.Equal(AutosaveStore.MaxSnapshots, snapshots.Count, "bounded to 20");
            }
            finally
            {
                if (Directory.Exists(temp))
                {
                    Directory.Delete(temp, true);
                }
            }
        });

        Harness.Test("MainForm autosaves the editor draft and restores it on open", () =>
        {
            string temp = Path.Combine(Path.GetTempPath(), "mdview-autosave-" + Guid.NewGuid().ToString("N"));
            string? previousOverride = AppSettings.DirectoryOverride;
            try
            {
                Directory.CreateDirectory(temp);
                string path = Path.Combine(temp, "doc.md");
                File.WriteAllText(path, "# Original\n");
                AppSettings.DirectoryOverride = Path.Combine(temp, "profile");
                var settings = new AppSettings { AutosaveSeconds = 7 };
                using (var form = new MainForm(settings))
                {
                    form.OpenFile(path);
                    Harness.Equal(7, form.AutosaveIntervalSeconds, "timer follows setting");
                    form.SetMode(ViewMode.Editor, persist: false);
                    form.Editor.Text = "# Draft text\n";
                    Harness.True(form.AutosaveNow(), "autosave wrote a draft");
                    Harness.True(form.Autosave.TryLoad(path, out string stored) && stored == "# Draft text\n", "draft stored");
                    Harness.Contains(form.LastToast ?? string.Empty, "saved", "saved toast");
                }

                using (var restored = new MainForm(settings))
                {
                    restored.OpenFile(path);
                    Harness.True(restored.AutosaveRestored, "restore flag");
                    Harness.Equal("# Draft text\n", restored.ActiveText, "draft restored on open");
                    Harness.Contains(restored.LastToast ?? string.Empty, "restored", "restored toast");
                }
            }
            finally
            {
                AppSettings.DirectoryOverride = previousOverride;
                if (Directory.Exists(temp))
                {
                    Directory.Delete(temp, true);
                }
            }
        });
    }
}
