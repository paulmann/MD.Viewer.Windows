using MdViewer.App;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>Interface language selection, persistence and setting names.</summary>
public static class LocalizationTests
{
    public static void Run()
    {
        Harness.Suite("localization");

        Harness.Test("six interface languages translate core labels", () =>
        {
            var expected = new (string Code, string File, string Language)[]
            {
                ("en", "File", "Language"),
                ("ru", "Файл", "Язык"),
                ("de", "Datei", "Sprache"),
                ("es", "Archivo", "Idioma"),
                ("zh", "文件", "语言"),
                ("hi", "फ़ाइल", "भाषा"),
            };
            try
            {
                foreach (var item in expected)
                {
                    L.Use(item.Code);
                    Harness.Equal(item.Code, L.Current, item.Code + " current");
                    Harness.Equal(item.File, L.T("menu.file"), item.Code + " menu.file");
                    Harness.Equal(item.Language, L.T("prefs.language"), item.Code + " prefs.language");
                }
            }
            finally
            {
                L.Use("en");
            }
        });

        Harness.Test("language codes normalize and cycle", () =>
        {
            Harness.Equal("auto", L.NormalizeLanguage("auto"), "auto");
            Harness.Equal("de", L.NormalizeLanguage("de-DE"), "culture tag");
            Harness.Equal("auto", L.NormalizeLanguage("unknown"), "unknown to auto");
            Harness.Equal("en", L.StepLanguage("auto", 1), "auto -> en");
            Harness.Equal("ru", L.StepLanguage("en", 1), "en -> ru");
            Harness.Equal("auto", L.StepLanguage("hi", 1), "hi -> auto");
            Harness.Equal("hi", L.StepLanguage("auto", -1), "auto backwards");
            Harness.True(L.IsSupportedLanguage("zh"), "zh supported");
            Harness.False(L.IsSupportedLanguage("xx"), "xx unsupported");
        });

        Harness.Test("settings dialog exposes saved language", () =>
        {
            L.Use("en");
            using var dialog = new SettingsDialog(new AppSettings { Language = "zh" }, "full", ThemeCatalog.Light);
            Harness.Equal("zh", dialog.Language, "dialog language");
        });

        Harness.Test("saved language survives settings round-trip", () =>
        {
            string dir = Path.Combine(Path.GetTempPath(), "mdview-lang-" + Guid.NewGuid().ToString("N"));
            string? previous = AppSettings.DirectoryOverride;
            AppSettings.DirectoryOverride = dir;
            try
            {
                AppSettings settings = AppSettings.Load();
                settings.Language = "de";
                settings.Save();
                Harness.Equal("de", AppSettings.Load().Language, "reloaded");
                settings.Reset();
                Harness.Equal("auto", settings.Language, "reset");
            }
            finally
            {
                AppSettings.DirectoryOverride = previous;
                try
                {
                    Directory.Delete(dir, recursive: true);
                }
                catch
                {
                    // best effort
                }
            }
        });

        Harness.Test("MainForm applies saved language", () =>
        {
            string dir = Path.Combine(Path.GetTempPath(), "mdview-form-lang-" + Guid.NewGuid().ToString("N"));
            string? previous = AppSettings.DirectoryOverride;
            AppSettings.DirectoryOverride = dir;
            try
            {
                L.Use("en");
                using var form = new MainForm(new AppSettings { Language = "de" });
                Harness.Equal("de", L.Current, "form language");
            }
            finally
            {
                L.Use("en");
                AppSettings.DirectoryOverride = previous;
                try
                {
                    Directory.Delete(dir, recursive: true);
                }
                catch
                {
                    // best effort
                }
            }
        });

        Harness.Test("--lang accepts all languages and rejects unknown", () =>
        {
            foreach (string code in new[] { "auto", "en", "ru", "de", "es", "zh", "hi" })
            {
                LaunchOptions options = LaunchOptions.Parse(["--lang", code]);
                Harness.Equal(0, options.Errors.Count, code + " accepted");
                if (code != "auto")
                {
                    Harness.Equal(code, options.Language ?? string.Empty, code + " stored");
                }
            }

            LaunchOptions bad = LaunchOptions.Parse(["--lang", "xx"]);
            Harness.True(bad.Errors.Count > 0, "unknown rejected");
            Harness.Contains(LaunchOptions.HelpText(), "--lang <auto|en|ru|de|es|zh|hi>", "help lists languages");
        });
    }
}
