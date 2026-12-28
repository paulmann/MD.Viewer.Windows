using System.Text.Json;

namespace MdViewer.App;

public sealed record KeyCommand(string Id, string LabelKey, string DefaultChord);

/// <summary>
/// W15: keyboard map with stable command ids, canonical chord strings ("Ctrl+Shift+F"),
/// conflict detection and a JSON representation persisted in AppSettings.KeyBindingsJson.
/// </summary>
public sealed class KeyMap
{
    public static readonly KeyCommand[] Commands =
    [
        new("open", "keys.cmd.open", "Ctrl+O"),
        new("openUrl", "keys.cmd.openUrl", "Ctrl+L"),
        new("save", "keys.cmd.save", "Ctrl+S"),
        new("saveAs", "keys.cmd.saveAs", "Ctrl+Shift+S"),
        new("closeTab", "keys.cmd.closeTab", "Ctrl+W"),
        new("newTab", "keys.cmd.newTab", "Ctrl+T"),
        new("nextTab", "keys.cmd.nextTab", "Ctrl+Tab"),
        new("reload", "keys.cmd.reload", "F5"),
        new("reloadAll", "keys.cmd.reloadAll", "Shift+F5"),
        new("back", "keys.cmd.back", "Alt+Left"),
        new("forward", "keys.cmd.forward", "Alt+Right"),
        new("find", "keys.cmd.find", "Ctrl+F"),
        new("findAgain", "keys.cmd.findAgain", "F3"),
        new("replace", "keys.cmd.replace", "Ctrl+H"),
        new("findInFiles", "keys.cmd.findInFiles", "Ctrl+Shift+F"),
        new("commandPalette", "keys.cmd.commandPalette", "Ctrl+K"),
        new("print", "keys.cmd.print", "Ctrl+P"),
        new("modeRendered", "keys.cmd.modeRendered", "Ctrl+R"),
        new("modeSource", "keys.cmd.modeSource", "Ctrl+U"),
        new("modeEditor", "keys.cmd.modeEditor", "Ctrl+E"),
        new("cycleMode", "keys.cmd.cycleMode", "Ctrl+Shift+M"),
        new("toggleTheme", "keys.cmd.toggleTheme", "Ctrl+Shift+L"),
        new("copyMarkdown", "keys.cmd.copyMarkdown", "Ctrl+Shift+C"),
        new("copyHtml", "keys.cmd.copyHtml", "Ctrl+Shift+H"),
        new("zoomIn", "keys.cmd.zoomIn", "Ctrl+OemPlus"),
        new("zoomOut", "keys.cmd.zoomOut", "Ctrl+OemMinus"),
        new("zoomReset", "keys.cmd.zoomReset", "Ctrl+0"),
        new("toggleOutline", "keys.cmd.toggleOutline", "Ctrl+OemBackslash"),
        new("togglePreview", "keys.cmd.togglePreview", "Ctrl+Shift+P"),
        new("shortcuts", "keys.cmd.shortcuts", "F1"),
        new("preferences", "keys.cmd.preferences", "Ctrl+OemComma"),
    ];

    private readonly Dictionary<string, string> _bindings = new(StringComparer.Ordinal);

    public KeyMap()
    {
        Reset();
    }

    public static bool IsKnown(string? id) => id is not null && Commands.Any(c => c.Id == id);

    public static KeyMap FromJson(string? json)
    {
        var map = new KeyMap();
        if (string.IsNullOrWhiteSpace(json))
        {
            return map;
        }

        try
        {
            Dictionary<string, string>? loaded = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
            if (loaded is null)
            {
                return map;
            }

            foreach (KeyCommand command in Commands)
            {
                if (loaded.TryGetValue(command.Id, out string? chord))
                {
                    map.TryBind(command.Id, chord, out _);
                }
            }
        }
        catch (JsonException)
        {
            // a broken key map falls back to the defaults
        }

        return map;
    }

    public static string NormalizeChord(System.Windows.Forms.Keys keyData)
    {
        int keyCode = (int)(keyData & System.Windows.Forms.Keys.KeyCode);
        if (keyCode == 0
            || keyCode == (int)System.Windows.Forms.Keys.ControlKey
            || keyCode == (int)System.Windows.Forms.Keys.ShiftKey
            || keyCode == (int)System.Windows.Forms.Keys.Menu
            || keyCode == (int)System.Windows.Forms.Keys.LWin
            || keyCode == (int)System.Windows.Forms.Keys.RWin)
        {
            return string.Empty;
        }

        string keyName = KeyName(keyCode);
        if (keyName.Length == 0)
        {
            return string.Empty;
        }

        var parts = new List<string>();
        if (keyData.HasFlag(System.Windows.Forms.Keys.Control))
        {
            parts.Add("Ctrl");
        }

        if (keyData.HasFlag(System.Windows.Forms.Keys.Alt))
        {
            parts.Add("Alt");
        }

        if (keyData.HasFlag(System.Windows.Forms.Keys.Shift))
        {
            parts.Add("Shift");
        }

        parts.Add(keyName);
        return string.Join('+', parts);
    }

    public static string NormalizeChord(string? chord)
    {
        if (string.IsNullOrWhiteSpace(chord))
        {
            return string.Empty;
        }

        bool ctrl = false;
        bool alt = false;
        bool shift = false;
        string key = string.Empty;
        foreach (string raw in chord.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            switch (raw.ToLowerInvariant())
            {
                case "ctrl":
                case "control":
                    ctrl = true;
                    break;
                case "alt":
                    alt = true;
                    break;
                case "shift":
                    shift = true;
                    break;
                default:
                    key = NormalizeKeyName(raw);
                    break;
            }
        }

        if (key.Length == 0)
        {
            return string.Empty;
        }

        var parts = new List<string>();
        if (ctrl)
        {
            parts.Add("Ctrl");
        }

        if (alt)
        {
            parts.Add("Alt");
        }

        if (shift)
        {
            parts.Add("Shift");
        }

        parts.Add(key);
        return string.Join('+', parts);
    }

    public void Reset()
    {
        _bindings.Clear();
        foreach (KeyCommand command in Commands)
        {
            _bindings[command.Id] = command.DefaultChord;
        }
    }

    public string ChordFor(string commandId) => _bindings.TryGetValue(commandId, out string? chord) ? chord : string.Empty;

    public string DefaultChordFor(string commandId) =>
        Commands.FirstOrDefault(c => string.Equals(c.Id, commandId, StringComparison.Ordinal))?.DefaultChord ?? string.Empty;

    public bool IsDefault(string commandId) =>
        string.Equals(ChordFor(commandId), DefaultChordFor(commandId), StringComparison.Ordinal);

    public bool TryReset(string commandId, out string error)
    {
        KeyCommand? command = Commands.FirstOrDefault(c => string.Equals(c.Id, commandId, StringComparison.Ordinal));
        if (command is null)
        {
            error = "unknown command";
            return false;
        }

        return TryBind(commandId, command.DefaultChord, out error);
    }

    public bool TryBind(string commandId, string? chord, out string error)
    {
        error = string.Empty;
        if (!IsKnown(commandId))
        {
            error = "unknown command";
            return false;
        }

        string normalized = NormalizeChord(chord);
        if (normalized.Length == 0)
        {
            error = "bad chord";
            return false;
        }

        foreach ((string id, string bound) in _bindings)
        {
            if (id != commandId && string.Equals(bound, normalized, StringComparison.Ordinal))
            {
                error = "conflict with " + id;
                return false;
            }
        }

        _bindings[commandId] = normalized;
        return true;
    }

    public bool Resolve(System.Windows.Forms.Keys keyData, out string commandId)
    {
        commandId = string.Empty;
        string normalized = NormalizeChord(keyData);
        if (normalized.Length == 0)
        {
            return false;
        }

        foreach (KeyCommand command in Commands)
        {
            if (string.Equals(ChordFor(command.Id), normalized, StringComparison.Ordinal))
            {
                commandId = command.Id;
                return true;
            }
        }

        return false;
    }

    public string ToJson()
    {
        var ordered = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (KeyCommand command in Commands)
        {
            ordered[command.Id] = ChordFor(command.Id);
        }

        return JsonSerializer.Serialize(ordered);
    }

    private static string KeyName(int keyCode)
    {
        System.Windows.Forms.Keys key = (System.Windows.Forms.Keys)keyCode;
        if (keyCode >= (int)System.Windows.Forms.Keys.A && keyCode <= (int)System.Windows.Forms.Keys.Z)
        {
            return ((char)keyCode).ToString();
        }

        if (keyCode >= (int)System.Windows.Forms.Keys.D0 && keyCode <= (int)System.Windows.Forms.Keys.D9)
        {
            return ((char)keyCode).ToString();
        }

        if (keyCode >= (int)System.Windows.Forms.Keys.F1 && keyCode <= (int)System.Windows.Forms.Keys.F12)
        {
            return "F" + (keyCode - (int)System.Windows.Forms.Keys.F1 + 1);
        }

        return key switch
        {
            System.Windows.Forms.Keys.Oemcomma => "OemComma",
            System.Windows.Forms.Keys.OemPeriod => "OemPeriod",
            System.Windows.Forms.Keys.OemMinus => "OemMinus",
            System.Windows.Forms.Keys.Oemplus => "OemPlus",
            System.Windows.Forms.Keys.OemQuestion => "OemQuestion",
            System.Windows.Forms.Keys.OemBackslash => "OemBackslash",
            System.Windows.Forms.Keys.OemPipe => "OemPipe",
            System.Windows.Forms.Keys.OemOpenBrackets => "OemOpenBrackets",
            System.Windows.Forms.Keys.OemCloseBrackets => "OemCloseBrackets",
            System.Windows.Forms.Keys.OemSemicolon => "OemSemicolon",
            System.Windows.Forms.Keys.OemQuotes => "OemQuotes",
            System.Windows.Forms.Keys.Oemtilde => "OemTilde",
            System.Windows.Forms.Keys.Space => "Space",
            System.Windows.Forms.Keys.Enter => "Enter",
            System.Windows.Forms.Keys.Tab => "Tab",
            System.Windows.Forms.Keys.Escape => "Escape",
            System.Windows.Forms.Keys.Home => "Home",
            System.Windows.Forms.Keys.End => "End",
            System.Windows.Forms.Keys.PageUp => "PageUp",
            System.Windows.Forms.Keys.PageDown => "PageDown",
            System.Windows.Forms.Keys.Delete => "Delete",
            System.Windows.Forms.Keys.Back => "Back",
            System.Windows.Forms.Keys.Left => "Left",
            System.Windows.Forms.Keys.Right => "Right",
            System.Windows.Forms.Keys.Up => "Up",
            System.Windows.Forms.Keys.Down => "Down",
            System.Windows.Forms.Keys.Insert => "Insert",
            System.Windows.Forms.Keys.Add => "Add",
            System.Windows.Forms.Keys.Subtract => "Subtract",
            System.Windows.Forms.Keys.Multiply => "Multiply",
            System.Windows.Forms.Keys.Divide => "Divide",
            System.Windows.Forms.Keys.Decimal => "Decimal",
            _ => key.ToString(),
        };
    }

    private static string NormalizeKeyName(string raw)
    {
        string value = raw.Trim();
        if (value.Length == 1)
        {
            return char.ToUpperInvariant(value[0]).ToString();
        }

        string lower = value.ToLowerInvariant();
        if (lower.StartsWith('f') && int.TryParse(lower[1..], out int fn) && fn is >= 1 and <= 12)
        {
            return "F" + fn;
        }

        return lower switch
        {
            "space" => "Space",
            "enter" or "return" => "Enter",
            "tab" => "Tab",
            "escape" or "esc" => "Escape",
            "home" => "Home",
            "end" => "End",
            "pageup" => "PageUp",
            "pagedown" => "PageDown",
            "delete" or "del" => "Delete",
            "back" or "backspace" => "Back",
            "comma" or "oemcomma" => "OemComma",
            "period" or "dot" or "oemperiod" => "OemPeriod",
            "minus" or "oemminus" => "OemMinus",
            "plus" or "oemplus" => "OemPlus",
            "left" => "Left",
            "right" => "Right",
            "up" => "Up",
            "down" => "Down",
            "insert" or "ins" => "Insert",
            "backslash" or "oembackslash" => "OemBackslash",
            "pipe" or "oempipe" or "\\" => "OemPipe",
            "oemopenbrackets" or "[" => "OemOpenBrackets",
            "oemclosebrackets" or "]" => "OemCloseBrackets",
            "slash" or "oemquestion" or "/" => "OemQuestion",
            "semicolon" or "oemsemicolon" or ";" => "OemSemicolon",
            "quotes" or "oemquotes" or "'" => "OemQuotes",
            "tilde" or "oemtilde" or "`" => "OemTilde",
            "add" => "Add",
            "subtract" => "Subtract",
            "multiply" => "Multiply",
            "divide" => "Divide",
            "decimal" => "Decimal",
            _ => string.Empty,
        };
    }
}
