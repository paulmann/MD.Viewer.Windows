namespace MdViewer.App;

/// <summary>One navigable position: a session plus an optional anchor/line or scroll/caret.</summary>
public sealed record NavEntry(int SessionId, string? Anchor = null, int? Line = null, float ScrollY = 0f, int Caret = 0);

/// <summary>
/// Back/forward stack over file opens and jumps. Consecutive identical positions
/// collapse, a new push after going back drops the forward branch, and the depth
/// never exceeds <see cref="MaxDepth"/>.
/// </summary>
public sealed class NavigationHistory
{
    public const int MaxDepth = 100;

    private readonly List<NavEntry> _entries = [];
    private int _index = -1;

    public int Count => _entries.Count;

    public int Index => _index;

    public bool CanGoBack => _index > 0;

    public bool CanGoForward => _index >= 0 && _index < _entries.Count - 1;

    public NavEntry? Current => _index >= 0 && _index < _entries.Count ? _entries[_index] : null;

    public bool Push(NavEntry entry)
    {
        if (_entries.Count > 0 && _index >= 0 && Same(_entries[_index], entry))
        {
            return false;
        }

        if (_index < _entries.Count - 1)
        {
            _entries.RemoveRange(_index + 1, _entries.Count - _index - 1);
        }

        _entries.Add(entry);
        while (_entries.Count > MaxDepth)
        {
            _entries.RemoveAt(0);
        }

        _index = _entries.Count - 1;
        return true;
    }

    /// <summary>Refreshes the current position (scroll/caret) without adding an entry.</summary>
    public void UpdateCurrent(NavEntry entry)
    {
        if (_index >= 0 && _index < _entries.Count)
        {
            _entries[_index] = entry;
        }
    }

    public bool TryBack(out NavEntry? entry)
    {
        if (!CanGoBack)
        {
            entry = null;
            return false;
        }

        _index--;
        entry = _entries[_index];
        return true;
    }

    public bool TryForward(out NavEntry? entry)
    {
        if (!CanGoForward)
        {
            entry = null;
            return false;
        }

        _index++;
        entry = _entries[_index];
        return true;
    }

    public void Clear()
    {
        _entries.Clear();
        _index = -1;
    }

    private static bool Same(NavEntry a, NavEntry b) =>
        a.SessionId == b.SessionId
        && string.Equals(a.Anchor, b.Anchor, StringComparison.Ordinal)
        && a.Line == b.Line
        && MathF.Abs(a.ScrollY - b.ScrollY) < 0.5f
        && a.Caret == b.Caret;
}
