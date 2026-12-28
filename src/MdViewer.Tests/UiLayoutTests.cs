using System.Drawing;
using MdViewer.App;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>Geometry checks for the chrome: nothing overlaps, the language picker is a real dropdown.</summary>
public static class UiLayoutTests
{
    public static void Run()
    {
        Harness.Suite("ui layout");

        Harness.Test("toolbar controls never overlap at supported widths", () =>
        {
            AppSettings.DirectoryOverride = Path.Combine(Path.GetTempPath(), "mdview-ui-layout-" + Guid.NewGuid().ToString("N"));
            using var form = new MainForm(new AppSettings { Theme = "light", Mode = "rendered", Zoom = 1f, Outline = true });
            foreach (int width in new[] { 760, 820, 1024, 1280 })
            {
                form.ClientSize = new Size(width, 640);
                (Rectangle[] controls, RectangleF title) = form.DescribeToolbar();
                foreach (Rectangle control in controls)
                {
                    Harness.True(control.Left >= 0 && control.Right <= width, $"control inside {width}: {control}");
                }

                for (int i = 0; i < controls.Length; i++)
                {
                    for (int j = i + 1; j < controls.Length; j++)
                    {
                        Rectangle overlap = Rectangle.Intersect(controls[i], controls[j]);
                        Harness.True(
                            overlap.Width <= 0 || overlap.Height <= 0,
                            $"controls {i} and {j} overlap at {width}: {controls[i]} / {controls[j]}");
                    }
                }

                if (title.Width >= 40f)
                {
                    foreach (Rectangle control in controls)
                    {
                        Harness.False(
                            title.IntersectsWith(control),
                            $"title overlaps a control at {width}: {title} / {control}");
                    }
                }
            }
        });

        Harness.Test("file menu button is the first button in the far-left corner", () =>
        {
            AppSettings.DirectoryOverride = Path.Combine(Path.GetTempPath(), "mdview-ui-menu-" + Guid.NewGuid().ToString("N"));
            using var form = new MainForm(new AppSettings { Theme = "light", Mode = "rendered", Zoom = 1f, Outline = true });
            foreach (int width in new[] { 760, 1024, 1280, 1600 })
            {
                form.ClientSize = new Size(width, 640);
                Rectangle button = form.MenuButtonBounds;
                (Rectangle[] controls, _) = form.DescribeToolbar();
                Harness.Equal(controls.Min(c => c.Left), button.Left, $"menu button leftmost at {width}");
                Harness.True(button.Left == controls.Min(c => c.Left), $"menu x minimum at {width}: {button}");
                Harness.True(controls.Where(c => c != button).All(c => c.Left >= button.Right), $"no control before the menu button at {width}");
            }
        });

        Harness.Test("settings language dropdown offers all languages", () =>
        {
            using var dialog = new SettingsDialog(new AppSettings { Language = "auto" }, "full", ThemeCatalog.Light);
            Harness.Equal(7, dialog.LanguageOptions.Count, "auto plus six languages");
            Harness.Equal("auto,en,ru,de,es,zh,hi", string.Join(",", dialog.LanguageOptions), "ordered codes");
        });

        Harness.Test("settings language dropdown opens, selects and closes", () =>
        {
            using var dialog = new SettingsDialog(new AppSettings { Language = "auto" }, "full", ThemeCatalog.Light);
            int height = dialog.ClientSize.Height;
            dialog.OpenLanguageList();
            Harness.True(dialog.LanguageListOpen, "list open");
            Harness.True(dialog.ClientSize.Height > height, "dialog grows to show the list");
            dialog.ChooseLanguage("de");
            Harness.Equal("de", dialog.Language, "picked");
            Harness.False(dialog.LanguageListOpen, "closed after pick");
            Harness.Equal(height, dialog.ClientSize.Height, "height restored");
            dialog.ChooseLanguage("xx");
            Harness.Equal("auto", dialog.Language, "unsupported falls back to auto");
        });
    }
}
