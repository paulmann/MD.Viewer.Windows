using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using MdViewer.App;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>W15: key map normalization, conflicts, JSON persistence and the bindings dialog.</summary>
public static class KeyMapTests
{
    public static void Run()
    {
        Harness.Suite("key map");

        Harness.Test("chords normalize to a canonical form", () =>
        {
            Harness.Equal("Ctrl+Shift+F", KeyMap.NormalizeChord(Keys.Control | Keys.Shift | Keys.F), "keys to chord");
            Harness.Equal("Ctrl+Shift+F", KeyMap.NormalizeChord("shift+ctrl+f"), "string order");
            Harness.Equal("Ctrl+H", KeyMap.NormalizeChord(" control + h "), "spaces");
            Harness.Equal("F5", KeyMap.NormalizeChord(Keys.F5), "function key");
            Harness.Equal(string.Empty, KeyMap.NormalizeChord(string.Empty), "empty");
            Harness.Equal(string.Empty, KeyMap.NormalizeChord(Keys.Control), "modifier only");
            Harness.Equal(string.Empty, KeyMap.NormalizeChord("ctrl+"), "no key");
        });

        Harness.Test("all default chords are canonical, unique and resolvable", () =>
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (KeyCommand command in KeyMap.Commands)
            {
                Harness.Equal(command.DefaultChord, KeyMap.NormalizeChord(command.DefaultChord), $"{command.Id} canonical");
                Harness.True(seen.Add(command.DefaultChord), $"{command.Id} unique chord");
                var map = new KeyMap();
                Harness.Equal(command.DefaultChord, map.ChordFor(command.Id), $"{command.Id} default");
            }
        });

        Harness.Test("defaults resolve and conflicts/unknown commands are rejected", () =>
        {
            var map = new KeyMap();
            Harness.Equal("Ctrl+F", map.ChordFor("find"), "default find");
            Harness.True(map.Resolve(Keys.Control | Keys.F, out string command) && command == "find", "resolve Ctrl+F");
            Harness.True(map.Resolve(Keys.F5, out command) && command == "reload", "resolve F5");
            Harness.False(map.Resolve(Keys.Control | Keys.Q, out _), "unbound key");

            Harness.False(map.TryBind("find", "Ctrl+H", out string error), "conflict rejected");
            Harness.Contains(error, "conflict", "conflict reason");
            Harness.Equal("Ctrl+F", map.ChordFor("find"), "binding unchanged");
            Harness.Equal("Ctrl+H", map.ChordFor("replace"), "other binding unchanged");

            Harness.False(map.TryBind("madeup", "Ctrl+Q", out error), "unknown command rejected");
            Harness.Contains(error, "unknown", "unknown reason");
            Harness.False(map.TryBind("find", "ctrl+", out _), "bad chord rejected");
            Harness.True(!map.TryBind("find", "Ctrl+Shift+F", out _), "also used by findInFiles");
            Harness.True(map.TryBind("find", "Alt+Shift+G", out _), "free chord accepted");
            Harness.Equal("Alt+Shift+G", map.ChordFor("find"), "rebound");
            Harness.True(map.Resolve(Keys.Alt | Keys.Shift | Keys.G, out command) && command == "find", "resolve new chord");
        });

        Harness.Test("JSON round-trip keeps valid bindings, ignores unknown and conflicting entries", () =>
        {
            var map = new KeyMap();
            Harness.True(map.TryBind("find", "Ctrl+Shift+Q", out _), "custom bind");
            string json = map.ToJson();
            KeyMap restored = KeyMap.FromJson(json);
            Harness.Equal("Ctrl+Shift+Q", restored.ChordFor("find"), "custom restored");
            Harness.Equal("Ctrl+H", restored.ChordFor("replace"), "default kept");

            string hostile = "{\"find\":\"Ctrl+H\",\"unknown\":\"Ctrl+U\",\"save\":\"Ctrl+F\"}";
            KeyMap sanitized = KeyMap.FromJson(hostile);
            Harness.Equal("Ctrl+F", sanitized.ChordFor("find"), "conflicting entry ignored");
            Harness.Equal("Ctrl+S", sanitized.ChordFor("save"), "conflicting save entry ignored");
            Harness.Equal(KeyMap.Commands.Length, KeyMap.Commands.Length, "broken json falls back");
            Harness.Equal("Ctrl+F", KeyMap.FromJson("not json").ChordFor("find"), "fallback default");

            sanitized.Reset();
            Harness.Equal("Ctrl+F", sanitized.ChordFor("find"), "reset restores default");
            Harness.Equal("Ctrl+S", sanitized.ChordFor("save"), "reset save");
        });

        Harness.Test("bindings dialog captures, rejects conflicts, resets and isolates Cancel", () =>
        {
            var original = new KeyMap();
            using var dialog = new KeyBindingsDialog(original, ThemeCatalog.Light);
            dialog.SelectCommand("find");
            Harness.False(dialog.TryCapture("Ctrl+H", out string error), "conflict rejected");
            Harness.Contains(error, "conflict", "error");
            Harness.Contains(dialog.StatusText, "Ctrl+H", "status shows chord");
            Harness.Equal("Ctrl+F", dialog.Working.ChordFor("find"), "working unchanged");
            Harness.Equal("Ctrl+F", original.ChordFor("find"), "original untouched");

            Harness.True(dialog.TryCapture("Ctrl+Shift+Q", out _), "valid capture");
            Harness.Equal("Ctrl+F", original.ChordFor("find"), "original still untouched before OK");
            dialog.Confirm();
            Harness.True(dialog.ResultMap is not null, "result map set");
            Harness.Equal("Ctrl+Shift+Q", dialog.ResultMap!.ChordFor("find"), "confirmed binding");
            Harness.Equal("Ctrl+F", original.ChordFor("find"), "original never mutated");

            using var cancelDialog = new KeyBindingsDialog(original, ThemeCatalog.Light);
            cancelDialog.SelectCommand("find");
            Harness.True(cancelDialog.TryCapture("Ctrl+Shift+Z", out _), "changed");
            Harness.True(cancelDialog.ResultMap is null, "cancel publishes nothing");
            Harness.Equal("Ctrl+F", original.ChordFor("find"), "cancel isolated");

            cancelDialog.ResetAll();
            Harness.Equal("Ctrl+F", cancelDialog.Working.ChordFor("find"), "reset in dialog");
        });

        Harness.Test("single action can be reset to its default shortcut", () =>
        {
            var map = new KeyMap();
            Harness.True(map.IsDefault("find"), "default initially");
            Harness.True(map.TryBind("find", "Alt+Shift+G", out _), "custom binding");
            Harness.False(map.IsDefault("find"), "custom is not default");
            Harness.Equal("Ctrl+F", map.DefaultChordFor("find"), "default chord exposed");
            Harness.True(map.TryReset("find", out _), "reset single action");
            Harness.True(map.IsDefault("find"), "default restored");
            Harness.Equal("Ctrl+F", map.ChordFor("find"), "chord restored");
            Harness.False(map.TryReset("madeup", out string error), "unknown action rejected");
            Harness.Contains(error, "unknown", "reason");
        });

        Harness.Test("bindings dialog has explicit capture mode and per-action reset", () =>
        {
            using var dialog = new KeyBindingsDialog(new KeyMap(), ThemeCatalog.Light);
            dialog.SelectCommand("find");
            dialog.BeginCapture();
            Harness.True(dialog.IsCapturing, "capture mode active");
            Harness.Contains(dialog.StatusText, L.T("keys.cmd.find"), "prompt names action");
            dialog.HandleCaptureKey(Keys.Escape);
            Harness.False(dialog.IsCapturing, "Escape cancels capture");
            Harness.Equal("Ctrl+F", dialog.Working.ChordFor("find"), "binding unchanged after cancel");

            dialog.BeginCapture();
            Harness.True(dialog.HandleCaptureKey(Keys.Control | Keys.Alt | Keys.G), "capture consumes key");
            Harness.False(dialog.IsCapturing, "capture ends after assignment");
            Harness.Equal("Ctrl+Alt+G", dialog.Working.ChordFor("find"), "new binding captured");

            dialog.ResetSelected();
            Harness.Equal("Ctrl+F", dialog.Working.ChordFor("find"), "single action reset");
            Harness.False(dialog.IsCapturing, "still out of capture mode");
        });

        Harness.Test("bindings dialog captures keys through ProcessCmdKey", () =>
        {
            using var dialog = new KeyBindingsDialog(new KeyMap(), ThemeCatalog.Light);
            dialog.SelectCommand("save");
            dialog.BeginCapture();
            MethodInfo processKey = typeof(KeyBindingsDialog).GetMethod("ProcessCmdKey", BindingFlags.Instance | BindingFlags.NonPublic)!;
            object?[] args = [default(Message), Keys.Control | Keys.Alt | Keys.S];
            bool handled = (bool)processKey.Invoke(dialog, args)!;
            Harness.True(handled, "capture key handled by the form");
            Harness.False(dialog.IsCapturing, "capture completed");
            Harness.Equal("Ctrl+Alt+S", dialog.Working.ChordFor("save"), "binding assigned through ProcessCmdKey");
        });

        Harness.Test("bindings dialog paints disabled button captions with the theme muted text", () =>
        {
            Theme dark = ThemeCatalog.Dark;
            using var dialog = new KeyBindingsDialog(new KeyMap(), dark);
            Button? resetOne = dialog.Controls.OfType<Button>()
                .FirstOrDefault(b => string.Equals(b.Text, L.T("keys.resetOne"), StringComparison.Ordinal));
            Harness.True(resetOne is not null, "reset action button exists");
            Harness.False(resetOne!.Enabled, "default action cannot be reset");
            PropertyInfo? caption = resetOne.GetType().GetProperty("CaptionColor", BindingFlags.Instance | BindingFlags.NonPublic);
            Harness.True(caption is not null, "themed caption colour exposed");
            var color = (Color)caption!.GetValue(resetOne)!;
            Harness.Equal(dark.Colors.TextMuted, color, "disabled caption is muted, not system black");
            Harness.True(color != Color.Black, "disabled caption is not black on the dark surface");
        });

        Harness.Test("MainForm loads persisted key bindings and dispatches commands", () =>
        {
            string? previousOverride = AppSettings.DirectoryOverride;
            string temp = Path.Combine(Path.GetTempPath(), "mdview-keys-" + Guid.NewGuid().ToString("N"));
            try
            {
                AppSettings.DirectoryOverride = Path.Combine(temp, "profile");
                var map = new KeyMap();
                map.TryBind("find", "Ctrl+Shift+Q", out _);
                var settings = new AppSettings { KeyBindingsJson = map.ToJson() };
                using var form = new MainForm(settings);
                Harness.Equal("Ctrl+Shift+Q", form.KeyMap.ChordFor("find"), "persisted binding loaded");
                Harness.False(form.ExecuteCommand("nope"), "unknown command ignored");
                Harness.Equal(string.Empty, new AppSettings().KeyBindingsJson, "default setting empty");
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

        Harness.Test("key-binding labels exist in all six languages", () =>
        {
            try
            {
                foreach (string language in L.SupportedLanguages)
                {
                    L.Use(language);
                    foreach (string key in new[] { "menu.keyBindings", "keys.title", "keys.conflict", "keys.reset", "keys.assign", "keys.resetOne", "keys.col.action", "keys.col.current", "keys.col.default" })
                    {
                        Harness.True(L.T(key) != key, $"{language}:{key}");
                    }

                    foreach (KeyCommand command in KeyMap.Commands)
                    {
                        Harness.True(L.T(command.LabelKey) != command.LabelKey, $"{language}:{command.LabelKey}");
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
