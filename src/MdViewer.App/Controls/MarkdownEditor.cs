using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;
using MdViewer.Core.Highlighting;
using MdViewer.Core.Markdown;
using MdViewer.Render.Text;
using MdViewer.Render.Theming;

namespace MdViewer.App;

/// <summary>Markdown formatting actions offered by the editor menu and shortcuts.</summary>
public enum FormatKind
{
    Heading1,
    Heading2,
    Heading3,
    Heading4,
    Heading5,
    Heading6,
    Bold,
    Italic,
    Strike,
    InlineCode,
    Quote,
    BulletList,
    NumberedList,
    TaskList,
    CodeBlock,
    MathBlock,
    MermaidBlock,
    Link,
    Image,
    HorizontalRule,
    Table,
    ToggleTask,
}

/// <summary>Raised when a link, image or badge is double-clicked in the editor.</summary>
public sealed class InlineObjectEventArgs(InlineObject obj) : EventArgs
{
    public InlineObject Object { get; } = obj;
}

/// <summary>
/// A small, self-contained Markdown text editor: soft wrap, syntax colouring,
/// line numbers, block indent, undo history, find highlighting and the usual
/// caret/selection editing verbs. No RichEdit, no third-party control.
/// </summary>
public sealed class MarkdownEditor : Control
{
    private readonly List<UndoEntry> _undo = [];

    private readonly List<UndoEntry> _redo = [];
    private readonly System.Windows.Forms.Timer _blink;
    private readonly VScroll _scroll = new();
    private readonly List<(string Text, float X, Brush Brush)> _runPool = [];

    private readonly Dictionary<TokenKind, SolidBrush> _brushes = [];

    private string _text = string.Empty;

    private string? _objectsText;
    private List<InlineObject>? _objects;
    private List<VisualLine> _lines = [];
    private int[] _logicalLineStarts = [0];
    private int _wrapWidth = -1;
    private string _wrapText = "\u0000";
    private int _caret;

    private int _anchor;
    private bool _caretVisible = true;
    private bool _dragging;
    private int _clickCount;
    private DateTime _lastClick = DateTime.MinValue;
    private Point _lastClickPoint;
    private float _scrollY;
    private List<Token> _tokens = [];
    private readonly List<(int Start, int Length)> _hits = [];
    private int _currentHit = -1;
    private Theme _theme = ThemeCatalog.Light;
    private FontBook _fonts = new(1f);
    private readonly ContextMenuStrip? _contextMenu;
    private bool _slashOpen;
    private int _slashStart;
    private int _slashIndex;
    private List<SlashCommand> _slashItems = [];
    private bool _completionOpen;
    private int _completionStart;
    private int _completionIndex;
    private List<CompletionItem> _completionItems = [];
    public MarkdownEditor()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
        AllowDrop = true;

        _blink = new System.Windows.Forms.Timer { Interval = 530 };
        _blink.Tick += (sender, args) =>
        {
            if (!Focused)
            {
                return;
            }

            _caretVisible = !_caretVisible;
            InvalidateCaret();
        };

        _contextMenu = new ContextMenuStrip { ShowImageMargin = false };
        _contextMenu.Opening += OnContextMenuOpening;
        ContextMenuStrip = _contextMenu;
    }


    public event EventHandler? TextChangedByUser;

    public event EventHandler? CaretMoved;

    public event EventHandler<int>? ZoomRequested;

    /// <summary>An image from the clipboard that the host should save next to the document.</summary>
    public event EventHandler<Image>? ImagePasteRequested;

    /// <summary>Files dropped onto the editor: the host computes the links and inserts them.</summary>
    public event EventHandler<string[]>? FilesDropped;

    /// <summary>The user asked for the symbol and template palette.</summary>
    public event EventHandler? SymbolPaletteRequested;

    /// <summary>The user asked to open the table editor for the table under the caret.</summary>
    public event EventHandler? TableEditorRequested;

    /// <summary>The editor viewport scrolled (wheel or caret scroll) — preview sync listens.</summary>
    public event EventHandler? ViewportChanged;

    /// <summary>A link, image or badge was double-clicked; the host opens the object editor.</summary>
    public event EventHandler<InlineObjectEventArgs>? ComplexObjectActivated;

    public new event EventHandler? TextChanged;

    /// <summary>W13: completion sources (anchors, files) supplied by the host window.</summary>
    public CompletionContext CompletionContext { get; set; } = CompletionContext.Empty;

    public bool CompletionOpen => _completionOpen;

    public IReadOnlyList<CompletionItem> CompletionItems => _completionItems;

    public int CompletionIndex => _completionIndex;

    public new string Text
    {
        get
        {
            return _text;
        }

        set
        {
            string normalized = (value ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n');
            if (normalized == _text)
            {
                return;
            }

            _text = normalized;
            _caret = Math.Min(_caret, _text.Length);
            _anchor = Math.Min(_anchor, _text.Length);
            InvalidateWrap();
            TextChanged?.Invoke(this, EventArgs.Empty);
        }
    }


    public bool IsReadOnly { get; set; }

    public bool Dirty { get; set; }

    public bool ShowLineNumbers { get; set; } = true;

    public bool HighlightMarkdown { get; set; } = true;

    // W03: slash-command menu state and test hooks.
    public bool SlashMenuOpen => _slashOpen;

    public IReadOnlyList<SlashCommand> SlashMenuItems => _slashItems;

    public int SlashMenuIndex => _slashIndex;

    public int CaretIndex => _caret;

    public int LineCount
    {
        get
        {
            EnsureWrap();
            return _logicalLineStarts.Length;
        }
    }


    public (int Line, int Column) CaretPosition
    {
        get
        {
            EnsureWrap();
            int visual = LineOf(_caret);
            int line = LogicalLineNumber(visual);
            int lineStart = _lines[_logicalLineStarts[line - 1]].Start;
            return (line, _caret - lineStart + 1);
        }
    }


    public int CaretLine => CaretPosition.Line;

    public string SelectedText
    {
        get
        {
            (int start, int end) = Selection;
            return start == end ? string.Empty : _text[start..end];
        }
    }


    public bool HasSelection => _caret != _anchor;

    /// <summary>First logical line visible at the top of the editor (1-based).</summary>
    public int FirstVisibleLine
    {
        get
        {
            EnsureWrap();
            int visual = Math.Clamp((int)(_scrollY / MathF.Max(1f, LineHeight)), 0, Math.Max(0, _lines.Count - 1));
            return LogicalLineNumber(visual);
        }
    }


    public int HitCount => _hits.Count;

    public int CurrentHit => _currentHit;

    private float DpiScale => DeviceDpi / 96f;

    private float LineHeight => MathF.Round(_theme.Type.MonoSize * _theme.Scale * DpiScale * 1.62f, 1);

    private Font MonoFont => _fonts.MonoFont(_theme.Type.MonoSize * _theme.Scale);

    private Typography Type => _theme.Type;

    private Palette Colors => _theme.Colors;

    private float GutterWidth
    {
        get
        {
            if (!ShowLineNumbers)
            {
                return 0f;
            }

            int digits = Math.Max(2, _logicalLineStarts.Length.ToString(System.Globalization.CultureInfo.InvariantCulture).Length);
            return _fonts.Measure(new string('0', digits), _fonts.MonoFont(Type.MonoSize * 0.86f * _theme.Scale)) + (22f * _theme.Scale * DpiScale);
        }
    }


    private float TextLeft => GutterWidth + (12f * _theme.Scale * DpiScale);

    private float WrapWidth => MathF.Max(120f, ClientSize.Width - TextLeft - 18f);

    // ------------------------------------------------------------------ input
    private (int Start, int End) Selection => _caret < _anchor ? (_caret, _anchor) : (_anchor, _caret);

    public void CompletionMove(int delta)
    {
        if (!_completionOpen || _completionItems.Count == 0)
        {
            return;
        }

        _completionIndex = (((_completionIndex + delta) % _completionItems.Count) + _completionItems.Count) % _completionItems.Count;
        Invalidate();
    }


    public void CompletionCancel()
    {
        if (!_completionOpen)
        {
            return;
        }

        _completionOpen = false;
        _completionItems = [];
        _completionIndex = 0;
        Invalidate();
    }


    public bool CompletionAccept()
    {
        if (!_completionOpen || _completionItems.Count == 0 || IsReadOnly)
        {
            return false;
        }

        CompletionItem item = _completionItems[Math.Clamp(_completionIndex, 0, _completionItems.Count - 1)];
        int start = Math.Clamp(_completionStart, 0, _text.Length);
        int length = Math.Clamp(_caret - start, 0, _text.Length - start);
        _completionOpen = false;
        _completionItems = [];
        _completionIndex = 0;
        ApplyEdit(start, length, item.Insert, start + item.Insert.Length, start + item.Insert.Length);
        return true;
    }


    public void SlashMove(int delta)
    {
        if (!_slashOpen || _slashItems.Count == 0)
        {
            return;
        }

        _slashIndex = (((_slashIndex + delta) % _slashItems.Count) + _slashItems.Count) % _slashItems.Count;
        Invalidate();
    }


    public void SlashCancel()
    {
        if (!_slashOpen)
        {
            return;
        }

        _slashOpen = false;
        _slashItems = [];
        _slashIndex = 0;
        Invalidate();
    }


    public bool SlashAccept(int rows = 2, int cols = 2)
    {
        if (!_slashOpen || _slashItems.Count == 0 || IsReadOnly)
        {
            return false;
        }

        SlashCommand command = _slashItems[Math.Clamp(_slashIndex, 0, _slashItems.Count - 1)];
        (string replacement, int caretOffset) = SlashCommands.Build(command, rows, cols);
        int start = Math.Clamp(_slashStart, 0, _text.Length);
        int length = Math.Clamp(_caret - start, 0, _text.Length - start);
        _slashOpen = false;
        _slashItems = [];
        _slashIndex = 0;
        ApplyEdit(start, length, replacement, start + caretOffset, start + caretOffset);
        return true;
    }


    /// <summary>Logical (1-based) source line that contains a character offset.</summary>
    public int LineForOffset(int offset)
    {
        EnsureWrap();
        int clamped = Math.Clamp(offset, 0, _text.Length);
        return LogicalLineNumber(LineOf(clamped));
    }


    public void ApplyTheme(Theme theme, FontBook fonts)
    {
        _theme = theme;
        _fonts = fonts;
        InvalidateWrap();
        Invalidate();
    }


    public void ScrollToLine(int oneBasedLine)
    {
        int index = VisualLineIndexForLogicalLine(oneBasedLine);
        int offset = _lines[index].Start;
        SetCaret(offset, select: false);
    }


    /// <summary>Scrolls the editor viewport (without moving the caret) to bring a line into view.</summary>
    public void ScrollViewportToLine(int oneBasedLine)
    {
        int index = VisualLineIndexForLogicalLine(oneBasedLine);
        float target = MathF.Max(0f, (index * LineHeight) - (ClientSize.Height * 0.25f));
        if (MathF.Abs(target - _scrollY) < 0.5f)
        {
            return;
        }

        _scrollY = target;
        ClampScroll();
        Invalidate();
        ViewportChanged?.Invoke(this, EventArgs.Empty);
    }


    public void GoToOffset(int offset, bool select = false)
    {
        SetCaret(Math.Clamp(offset, 0, _text.Length), select);
    }


    /// <summary>Selects a range of characters (used by formatting, menus and tests).</summary>
    public void SetSelection(int start, int end)
    {
        _anchor = Math.Clamp(start, 0, _text.Length);
        _caret = Math.Clamp(end, 0, _text.Length);
        EnsureCaretVisible();
        Invalidate();
        CaretMoved?.Invoke(this, EventArgs.Empty);
    }


    /// <summary>Types one character with auto-pairing; returns true when handled.</summary>
    public bool TypeCharacter(char c)
    {
        if (IsReadOnly)
        {
            return false;
        }

        if (TryAutoPair(c))
        {
            UpdateSlashMenu();
            UpdateCompletion();
            return true;
        }

        InsertText(c.ToString());
        UpdateSlashMenu();
        UpdateCompletion();
        return true;
    }


    public void InsertText(string value)
    {
        if (IsReadOnly)
        {
            return;
        }

        RecordUndo(typing: true);
        DeleteSelectionCore();

        _text = _text.Insert(_caret, value);
        _caret += value.Length;
        _anchor = _caret;
        Dirty = true;
        InvalidateWrap();
        EnsureCaretVisible();
        Invalidate();
        TextChanged?.Invoke(this, EventArgs.Empty);
        TextChangedByUser?.Invoke(this, EventArgs.Empty);
        CaretMoved?.Invoke(this, EventArgs.Empty);
    }


    public void InsertNewline()
    {
        if (IsReadOnly)
        {
            return;
        }

        int lineStart = LineStart(_caret);
        string line = _text[lineStart.._caret];
        string indent = new(' ', line.Length - line.TrimStart().Length);
        string trimmed = line.TrimStart();

        // A fenced code block opened on its own line gets a closing fence below.
        if (trimmed.Length >= 3
            && (trimmed.StartsWith("```", StringComparison.Ordinal) || trimmed.StartsWith("~~~", StringComparison.Ordinal))
            && _caret == LineEnd(_caret))
        {
            string fence = trimmed.StartsWith("~~~", StringComparison.Ordinal) ? "~~~" : "```";
            InsertText("\n\n" + fence);
            _caret = lineStart + line.Length + 1;
            _anchor = _caret;
            EnsureCaretVisible();
            Invalidate();
            CaretMoved?.Invoke(this, EventArgs.Empty);
            return;
        }

        // Task list items continue as unchecked tasks; an empty item ends the list.
        if (TryTaskMarker(trimmed, out string taskMarker))
        {
            string taskRest = trimmed[taskMarker.Length..];
            if (taskRest.Trim().Length == 0)
            {
                RemoveLineContent(lineStart, indent.Length, line.Length);
                return;
            }

            InsertText("\n" + indent + taskMarker);
            return;
        }

        // Blockquotes continue with "> ", an empty quote ends the quote.
        if (trimmed.StartsWith("> ", StringComparison.Ordinal) || trimmed == ">")
        {
            string quoteRest = trimmed == ">" ? string.Empty : trimmed[2..];
            if (quoteRest.Trim().Length == 0)
            {
                RemoveLineContent(lineStart, indent.Length, line.Length);
                return;
            }

            InsertText("\n" + indent + "> ");
            return;
        }

        int markerEnd = ListMarkerLength(trimmed);
        if (markerEnd > 0)
        {
            string marker = trimmed[..markerEnd];
            if (trimmed.Length <= markerEnd)
            {
                // empty list item: pressing Enter ends the list
                RemoveLineContent(lineStart, indent.Length, line.Length);
                return;
            }

            if (char.IsAsciiDigit(marker[0]))
            {
                int digits = 0;
                while (digits < marker.Length && char.IsAsciiDigit(marker[digits]))
                {
                    digits++;
                }

                if (int.TryParse(marker[..digits], out int value))
                {
                    marker = (value + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + marker[digits..];
                }
            }

            InsertText("\n" + indent + marker);
            return;
        }

        InsertText("\n" + indent);
    }


    /// <summary>Applies one formatting action to the selection or the current line.</summary>
    public void ApplyFormat(FormatKind kind)
    {
        if (IsReadOnly)
        {
            return;
        }

        switch (kind)
        {
            case FormatKind.Heading1:
            case FormatKind.Heading2:
            case FormatKind.Heading3:
            case FormatKind.Heading4:
            case FormatKind.Heading5:
            case FormatKind.Heading6:
                ToggleHeading(kind - FormatKind.Heading1 + 1);
                return;
            case FormatKind.Bold:
                WrapSelection("**");
                return;
            case FormatKind.Italic:
                WrapSelection("*");
                return;
            case FormatKind.Strike:
                WrapSelection("~~");
                return;
            case FormatKind.InlineCode:
                WrapSelection("`");
                return;
            case FormatKind.Link:
                WrapSelection("[", "](https://)");
                return;
            case FormatKind.Image:
                WrapSelection("![", "](image.png)");
                return;
            case FormatKind.Quote:
                ToggleBlockPrefix("quote");
                return;
            case FormatKind.BulletList:
                ToggleBlockPrefix("bullet");
                return;
            case FormatKind.NumberedList:
                ToggleBlockPrefix("numbered");
                return;
            case FormatKind.TaskList:
                ToggleBlockPrefix("task");
                return;
            case FormatKind.CodeBlock:
                WrapBlock("```", "```");
                return;
            case FormatKind.MathBlock:
                WrapBlock("$$", "$$");
                return;
            case FormatKind.MermaidBlock:
                WrapBlock("```mermaid", "```");
                return;
            case FormatKind.HorizontalRule:
                InsertHorizontalRule();
                return;
            case FormatKind.Table:
                InsertTable();
                return;
            case FormatKind.ToggleTask:
                ToggleTaskCheckbox();
                return;
        }
    }


    /// <summary>Moves the current line or selected block one line up or down.</summary>
    public void MoveLines(int direction)
    {
        if (IsReadOnly)
        {
            return;
        }

        (int selStart, int selEnd) = Selection;
        int firstLine = LineStart(selStart);
        int lastLineEnd = LineEnd(selEnd);

        if (direction < 0)
        {
            if (firstLine == 0)
            {
                return;
            }

            int prevStart = LineStart(firstLine - 1);
            string prevLine = _text[prevStart..(firstLine - 1)];
            string block = _text[firstLine..lastLineEnd];
            string replacement = block + "\n" + prevLine;
            int shift = -(prevLine.Length + 1);
            ApplyEdit(prevStart, lastLineEnd - prevStart, replacement, _caret + shift, _anchor + shift);
            return;
        }

        if (lastLineEnd >= _text.Length)
        {
            return;
        }

        int nextStart = lastLineEnd + 1;
        int nextEnd = LineEnd(nextStart);
        string nextLine = _text[nextStart..nextEnd];
        string current = _text[firstLine..lastLineEnd];
        string moved = nextLine + "\n" + current;
        int delta = nextLine.Length + 1;
        ApplyEdit(firstLine, nextEnd - firstLine, moved, _caret + delta, _anchor + delta);
    }


    /// <summary>Finds the pipe table around the caret, if there is one.</summary>
    public (int Start, int Length, MarkdownTableModel Model)? TableAtCaret()
    {
        int lineStart = LineStart(_caret);
        int lineEnd = LineEnd(_caret);
        if (lineStart >= _text.Length || !MarkdownTableModel.IsTableLine(_text[lineStart..lineEnd]))
        {
            return null;
        }

        int first = lineStart;
        while (first > 0)
        {
            int previousNewline = first - 1;
            if (previousNewline < 0 || _text[previousNewline] != '\n')
            {
                break;
            }

            int previousStart = LineStart(previousNewline);
            int previousEnd = previousNewline;
            if (previousEnd <= previousStart || !MarkdownTableModel.IsTableLine(_text[previousStart..previousEnd]))
            {
                break;
            }

            first = previousStart;
        }

        int last = lineEnd;
        while (last < _text.Length)
        {
            int nextStart = last + 1;
            int nextEnd = LineEnd(nextStart);
            string nextLine = _text[nextStart..nextEnd];
            if (nextLine.Trim().Length == 0 || !MarkdownTableModel.IsTableLine(nextLine))
            {
                break;
            }

            last = nextEnd;
        }

        string block = _text[first..last];
        if (!MarkdownTableModel.TryParse(block.Split('\n'), out MarkdownTableModel? model) || model is null)
        {
            return null;
        }

        return (first, last - first, model);
    }


    /// <summary>Replaces a character range with new text (used by the table editor).</summary>
    public void ReplaceRange(int start, int length, string replacement)
    {
        if (IsReadOnly)
        {
            return;
        }

        start = Math.Clamp(start, 0, _text.Length);
        length = Math.Clamp(length, 0, _text.Length - start);
        ApplyEdit(start, length, replacement, start + replacement.Length, start + replacement.Length);
    }


    /// <summary>Duplicates the current line below it.</summary>
    public void DuplicateLine()
    {
        if (IsReadOnly)
        {
            return;
        }

        int start = LineStart(_caret);
        int end = LineEnd(_caret);
        string line = _text[start..end];
        ApplyEdit(end, 0, "\n" + line, _caret + line.Length + 1, _anchor + line.Length + 1);
    }


    /// <summary>W04: converts a CF_HTML clipboard payload (or plain HTML) to Markdown and inserts it.</summary>
    public bool PasteHtml(string? cfHtml)
    {
        if (IsReadOnly || string.IsNullOrEmpty(cfHtml))
        {
            return false;
        }

        string payload = cfHtml;
        string html = CfHtml.TryParse(payload, out _, out string fragment, out _) && fragment.Length > 0
            ? fragment
            : payload;
        string markdown = HtmlToMarkdown.Convert(html);
        if (markdown.Length == 0)
        {
            return false;
        }

        InsertText(markdown);
        return true;
    }


    // --------------------------------------------------------------- search
    public void SetSearch(string query, bool selectFirst = false, SearchOptions? options = null)
    {
        _hits.Clear();
        _currentHit = -1;

        foreach (SearchMatch match in SearchMatcher.FindAll(_text, query, options))
        {
            _hits.Add((match.Start, match.Length));
        }

        if (selectFirst && _hits.Count > 0)
        {
            SelectHit(0);
        }

        Invalidate();
    }


    /// <summary>Selects the next (or previous) match relative to the current selection.</summary>
    public bool FindNext(string query, SearchOptions? options = null, bool forward = true)
    {
        List<SearchMatch> matches = SearchMatcher.FindAll(_text, query, options);
        if (matches.Count == 0)
        {
            return false;
        }

        (int start, int end) = Selection;
        int index;
        if (forward)
        {
            index = matches.FindIndex(m => m.Start >= end);
            if (index < 0)
            {
                index = 0;
            }
        }
        else
        {
            index = matches.FindLastIndex(m => m.End <= start);
            if (index < 0)
            {
                index = matches.Count - 1;
            }
        }

        _anchor = matches[index].Start;
        _caret = matches[index].End;
        EnsureCaretVisible();
        Invalidate();
        CaretMoved?.Invoke(this, EventArgs.Empty);
        return true;
    }


    /// <summary>True when the current selection equals a search match under the given options.</summary>
    public bool SelectionMatches(string query, SearchOptions? options = null) =>
        HasSelection && SearchMatcher.Matches(SelectedText, query, options);

    /// <summary>Replaces the current selection with the replacement text.</summary>
    public void ReplaceSelection(string replacement)
    {
        if (IsReadOnly || !HasSelection)
        {
            return;
        }

        (int start, int end) = Selection;
        ApplyEdit(start, end - start, replacement, start + replacement.Length, start + replacement.Length);
    }


    /// <summary>Replaces every match; returns how many replacements were made.</summary>
    public int ReplaceAll(string query, string replacement, SearchOptions? options = null)
    {
        if (IsReadOnly)
        {
            return 0;
        }

        List<SearchMatch> matches = SearchMatcher.FindAll(_text, query, options);
        if (matches.Count == 0)
        {
            return 0;
        }

        RecordUndo(typing: false);
        var sb = new StringBuilder(_text.Length + (matches.Count * Math.Max(0, replacement.Length - 1)));
        int cursor = 0;
        foreach (SearchMatch match in matches)
        {
            sb.Append(_text, cursor, match.Start - cursor);
            sb.Append(replacement);
            cursor = match.End;
        }

        sb.Append(_text, cursor, _text.Length - cursor);
        _text = sb.ToString();
        _caret = Math.Clamp(_caret, 0, _text.Length);
        _anchor = Math.Clamp(_anchor, 0, _text.Length);
        Dirty = true;
        InvalidateWrap();
        EnsureCaretVisible();
        Invalidate();
        TextChanged?.Invoke(this, EventArgs.Empty);
        TextChangedByUser?.Invoke(this, EventArgs.Empty);
        return matches.Count;
    }


    public bool SelectHit(int index)
    {
        if (_hits.Count == 0)
        {
            return false;
        }

        _currentHit = ((index % _hits.Count) + _hits.Count) % _hits.Count;
        (int start, int length) = _hits[_currentHit];
        _anchor = start;
        _caret = start + length;
        EnsureCaretVisible();
        Invalidate();
        CaretMoved?.Invoke(this, EventArgs.Empty);
        return true;
    }


    public void ClearSearch()
    {
        _hits.Clear();
        _currentHit = -1;
        Invalidate();
    }


    /// <summary>Returns the link, image or badge covering a character offset, if any.</summary>
    public InlineObject? ObjectAtOffset(int offset)
    {
        if (!ReferenceEquals(_objectsText, _text))
        {
            _objects = InlineObjectParser.FindAll(_text);
            _objectsText = _text;
        }

        return InlineObjectParser.FindAt(_objects!, offset);
    }


    /// <summary>
    /// Selects the complex inline object at <paramref name="offset"/> and asks the host
    /// to open its editor. Returns false when the offset is not inside such an object.
    /// </summary>
    public bool ActivateObjectAt(int offset)
    {
        InlineObject? obj = ObjectAtOffset(offset);
        if (obj is null)
        {
            return false;
        }

        _anchor = Math.Clamp(obj.Start, 0, _text.Length);
        _caret = Math.Clamp(obj.Start + obj.Length, 0, _text.Length);
        _dragging = false;
        EnsureCaretVisible();
        Invalidate();
        CaretMoved?.Invoke(this, EventArgs.Empty);
        ComplexObjectActivated?.Invoke(this, new InlineObjectEventArgs(obj));
        return true;
    }


    /// <summary>
    /// Replaces a range from the complex-object editor. Works in Source mode too:
    /// the dialog is an explicit edit even though ordinary typing stays read-only.
    /// </summary>
    public void ReplaceObject(int start, int length, string replacement)
    {
        start = Math.Clamp(start, 0, _text.Length);
        length = Math.Clamp(length, 0, _text.Length - start);
        ApplyEdit(start, length, replacement ?? string.Empty, start + (replacement ?? string.Empty).Length, start + (replacement ?? string.Empty).Length);
    }


    // ----------------------------------------------------------------- paint
    protected override void OnPaint(PaintEventArgs e)
    {
        EnsureWrap();
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        using (var back = new SolidBrush(Colors.Surface))
        {
            g.FillRectangle(back, ClientRectangle);
        }

        Font mono = MonoFont;
        float lineHeight = LineHeight;
        int first = Math.Max(0, (int)(_scrollY / lineHeight) - 1);
        int last = Math.Min(_lines.Count - 1, first + (int)(ClientSize.Height / lineHeight) + 2);

        (int selStart, int selEnd) = Selection;

        int caretVisualLine = LineOf(_caret);
        int caretLogicalLine = LogicalLineNumber(caretVisualLine);

        // current line highlight
        if (Focused && !HasSelection)
        {
            using var brush = new SolidBrush(Color.FromArgb(18, Colors.Accent));
            g.FillRectangle(brush, 0f, LineTop(caretVisualLine), ClientSize.Width, lineHeight);
        }

        for (int i = first; i <= last; i++)
        {
            VisualLine line = _lines[i];
            float y = LineTop(i);

            if (ShowLineNumbers)
            {
                int logicalLine = LogicalLineNumber(i);
                if (i == _logicalLineStarts[logicalLine - 1])
                {
                    string number = logicalLine.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    Font gutterFont = _fonts.MonoFont(Type.MonoSize * 0.86f * _theme.Scale);
                    float width = _fonts.Measure(number, gutterFont);
                    using var gutterBrush = new SolidBrush(caretLogicalLine == logicalLine ? Colors.TextMuted : Colors.TextFaint);
                    g.DrawString(number, gutterFont, gutterBrush, GutterWidth - width - (10f * _theme.Scale * DpiScale), y + 2f, TextFormat.Typographic);
                }
            }

            // selection
            if (selStart != selEnd)
            {
                int lineFrom = Math.Max(selStart, line.Start);
                int lineTo = Math.Min(selEnd, line.Start + line.Length);
                if (lineFrom < lineTo)
                {
                    float x1 = XInLine(i, lineFrom);
                    float x2 = XInLine(i, lineTo);
                    using var brush = new SolidBrush(Colors.Selection);
                    g.FillRectangle(brush, x1, y, MathF.Max(2f, x2 - x1), lineHeight);
                }
                else if (line.Length == 0 && selStart <= line.Start && selEnd > line.Start)
                {
                    using var brush = new SolidBrush(Colors.Selection);
                    g.FillRectangle(brush, TextLeft, y, 6f, lineHeight);
                }
            }

            if (line.Length == 0)
            {
                continue;
            }

            string content = _text.Substring(line.Start, line.Length);
            int indexInLine = 0;
            foreach (var run in BuildLineRuns(line, content, y, lineHeight))
            {
                // The painter measures with TextFormat.Typographic; drawing with the
                // default GDI+ format made glyphs wider than the selection and caret
                // rectangles and hid the last few characters of every line from selection.
                g.DrawString(run.Text, mono, run.Brush, run.X, y + 1f, TextFormat.Typographic);
                indexInLine += run.Text.Length;
            }

            _ = indexInLine;
            _ = content;
        }

        // search hits
        foreach (var hit in _hits)
        {
            int lineIndex = LineOf(hit.Start);
            if (lineIndex < first - 1 || lineIndex > last + 1)
            {
                continue;
            }

            float x1 = XInLine(lineIndex, hit.Start);
            float x2 = XInLine(lineIndex, hit.Start + hit.Length);
            using var brush = new SolidBrush(Color.FromArgb(90, Color.Goldenrod));
            g.FillRectangle(brush, x1, LineTop(lineIndex), MathF.Max(2f, x2 - x1), lineHeight);
        }

        // caret
        if (Focused && _caretVisible)
        {
            int caretLine = LineOf(_caret);
            float x = XInLine(caretLine, _caret);
            using var pen = new Pen(Colors.Accent, MathF.Max(1.4f, _theme.Scale * 1.4f));
            g.DrawLine(pen, x, LineTop(caretLine) + 1f, x, LineTop(caretLine) + lineHeight - 1f);
        }

        PaintSlashMenu(g);
        PaintCompletion(g);
        PaintScrollbar(g);
    }


    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        if (IsReadOnly || (e.KeyChar < ' ' && e.KeyChar != '\t'))
        {
            base.OnKeyPress(e);
            return;
        }

        if (e.KeyChar == '\t')
        {
            IndentSelection(indent: !ModifierKeys.HasFlag(Keys.Shift));
            e.Handled = true;
            return;
        }

        TypeCharacter(e.KeyChar);
        e.Handled = true;
    }


    protected override void OnKeyDown(KeyEventArgs e)
    {
        bool ctrl = e.Control;
        bool shift = e.Shift;

        if (_completionOpen)
        {
            switch (e.KeyCode)
            {
                case Keys.Up:
                    CompletionMove(-1);
                    e.Handled = true;
                    return;
                case Keys.Down:
                    CompletionMove(1);
                    e.Handled = true;
                    return;
                case Keys.Enter or Keys.Tab:
                    CompletionAccept();
                    e.Handled = true;
                    return;
                case Keys.Escape:
                    CompletionCancel();
                    e.Handled = true;
                    return;
            }
        }

        if (_slashOpen)
        {
            switch (e.KeyCode)
            {
                case Keys.Up:
                    SlashMove(-1);
                    e.Handled = true;
                    return;
                case Keys.Down:
                    SlashMove(1);
                    e.Handled = true;
                    return;
                case Keys.Enter or Keys.Tab:
                    {
                        SlashCommand current = _slashItems[Math.Clamp(_slashIndex, 0, _slashItems.Count - 1)];
                        if (current.Id == "table")
                        {
                            using var sizeDialog = new TableSizeDialog();
                            if (sizeDialog.ShowDialog(FindForm()) != DialogResult.OK)
                            {
                                SlashCancel();
                            }
                            else
                            {
                                SlashAccept(sizeDialog.Rows, sizeDialog.Columns);
                            }
                        }
                        else
                        {
                            SlashAccept();
                        }

                        e.Handled = true;
                        return;
                    }

                case Keys.Escape:
                    SlashCancel();
                    e.Handled = true;
                    return;
            }
        }

        if (e.Alt && (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down))
        {
            MoveLines(e.KeyCode == Keys.Up ? -1 : 1);
            e.Handled = true;
            return;
        }

        switch (e.KeyCode)
        {
            case Keys.Left:
                MoveCaret(ctrl ? PreviousWord(_caret) : _caret - 1, shift);
                e.Handled = true;
                return;
            case Keys.Right:
                MoveCaret(ctrl ? NextWord(_caret) : _caret + 1, shift);
                e.Handled = true;
                return;
            case Keys.Up:
                MoveCaret(LineUp(_caret), shift);
                e.Handled = true;
                return;
            case Keys.Down:
                MoveCaret(LineDown(_caret), shift);
                e.Handled = true;
                return;
            case Keys.Home:
                MoveCaret(ctrl ? 0 : LineStart(_caret), shift);
                e.Handled = true;
                return;
            case Keys.End:
                MoveCaret(ctrl ? _text.Length : LineEnd(_caret), shift);
                e.Handled = true;
                return;
            case Keys.PageUp:
                MoveCaret(Math.Max(0, _caret - ((int)(ClientSize.Height / LineHeight) * 40)), shift);
                e.Handled = true;
                return;
            case Keys.PageDown:
                MoveCaret(Math.Min(_text.Length, _caret + ((int)(ClientSize.Height / LineHeight) * 40)), shift);
                e.Handled = true;
                return;
        }

        if (ctrl)
        {
            switch (e.KeyCode)
            {
                case Keys.A:
                    _anchor = 0;
                    _caret = _text.Length;
                    Invalidate();
                    e.Handled = true;
                    return;
                case Keys.C:
                    CopySelection();
                    e.Handled = true;
                    return;
                case Keys.X when !IsReadOnly:
                    CopySelection();
                    DeleteSelection();
                    e.Handled = true;
                    return;
                case Keys.V when !IsReadOnly:
                    Paste();
                    e.Handled = true;
                    return;
                case Keys.Z when !IsReadOnly:
                    Undo(shift);
                    e.Handled = true;
                    return;
                case Keys.Y when !IsReadOnly:
                    Redo();
                    e.Handled = true;
                    return;
                case Keys.B when !IsReadOnly:
                    ApplyFormat(FormatKind.Bold);
                    e.Handled = true;
                    return;
                case Keys.I when !IsReadOnly:
                    ApplyFormat(FormatKind.Italic);
                    e.Handled = true;
                    return;
                case Keys.K when !IsReadOnly && shift:
                    ApplyFormat(FormatKind.CodeBlock);
                    e.Handled = true;
                    return;
                case Keys.K when !IsReadOnly:
                    ApplyFormat(FormatKind.Link);
                    e.Handled = true;
                    return;
                case Keys.X when !IsReadOnly && shift:
                    ApplyFormat(FormatKind.Strike);
                    e.Handled = true;
                    return;
                case Keys.D when !IsReadOnly:
                    DuplicateLine();
                    e.Handled = true;
                    return;
                case Keys.D1 when !IsReadOnly:
                    ApplyFormat(FormatKind.Heading1);
                    e.Handled = true;
                    return;
                case Keys.D2 when !IsReadOnly:
                    ApplyFormat(FormatKind.Heading2);
                    e.Handled = true;
                    return;
                case Keys.D3 when !IsReadOnly:
                    ApplyFormat(FormatKind.Heading3);
                    e.Handled = true;
                    return;
                case Keys.D4 when !IsReadOnly:
                    ApplyFormat(FormatKind.Heading4);
                    e.Handled = true;
                    return;
                case Keys.D5 when !IsReadOnly:
                    ApplyFormat(FormatKind.Heading5);
                    e.Handled = true;
                    return;
                case Keys.D6 when !IsReadOnly:
                    ApplyFormat(FormatKind.Heading6);
                    e.Handled = true;
                    return;
            }
        }

        if (!IsReadOnly && !ctrl)
        {
            switch (e.KeyCode)
            {
                case Keys.Back:
                    Backspace();
                    e.Handled = true;
                    return;
                case Keys.Delete:
                    DeleteForward();
                    e.Handled = true;
                    return;
                case Keys.Enter:
                    InsertNewline();
                    e.Handled = true;
                    return;
                case Keys.Tab:
                    IndentSelection(indent: !shift);
                    e.Handled = true;
                    return;
            }
        }

        base.OnKeyDown(e);
    }


    protected override void OnDragEnter(DragEventArgs drgevent)
    {
        base.OnDragEnter(drgevent);
        if (!IsReadOnly && drgevent.Data is not null && drgevent.Data.GetDataPresent(DataFormats.FileDrop))
        {
            drgevent.Effect = DragDropEffects.Copy;
        }
    }


    protected override void OnDragDrop(DragEventArgs drgevent)
    {
        base.OnDragDrop(drgevent);
        if (IsReadOnly || drgevent.Data is null || !drgevent.Data.GetDataPresent(DataFormats.FileDrop))
        {
            return;
        }

        if (drgevent.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
        {
            Focus();
            FilesDropped?.Invoke(this, files);
        }
    }


    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        int offset = OffsetAt(e.Location);

        _clickCount = (DateTime.UtcNow - _lastClick).TotalMilliseconds < 400 && Math.Abs(e.X - _lastClickPoint.X) < 4 && Math.Abs(e.Y - _lastClickPoint.Y) < 4
            ? _clickCount + 1
            : 1;
        _lastClick = DateTime.UtcNow;
        _lastClickPoint = e.Location;

        switch (_clickCount)
        {
            case 2:
                {
                    // A double click on a link, image or badge opens its structured editor;
                    // anywhere else it keeps the familiar word selection.
                    if (ActivateObjectAt(offset))
                    {
                        return;
                    }

                    int start = offset;
                    while (start > 0 && !char.IsWhiteSpace(_text[start - 1]))
                    {
                        start--;
                    }

                    int end = offset;
                    while (end < _text.Length && !char.IsWhiteSpace(_text[end]))
                    {
                        end++;
                    }

                    _anchor = start;
                    _caret = end;
                    break;
                }

            case 3:
                _anchor = LineStart(offset);
                _caret = LineEnd(offset);
                break;

            default:
                _caret = offset;
                _anchor = offset;
                _dragging = true;
                break;
        }

        EnsureCaretVisible();
        Invalidate();
        CaretMoved?.Invoke(this, EventArgs.Empty);
    }


    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_dragging)
        {
            return;
        }

        _caret = OffsetAt(e.Location);
        EnsureCaretVisible();
        Invalidate();
        CaretMoved?.Invoke(this, EventArgs.Empty);
    }


    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _dragging = false;
    }


    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (ModifierKeys.HasFlag(Keys.Control))
        {
            ZoomRequested?.Invoke(this, e.Delta > 0 ? 1 : -1);
            return;
        }

        _scrollY = Math.Clamp(_scrollY - (e.Delta * 0.6f), 0f, MathF.Max(0f, (_lines.Count * LineHeight) - ClientSize.Height + 10f));
        Invalidate();
        ViewportChanged?.Invoke(this, EventArgs.Empty);
    }


    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        _blink.Start();
        _caretVisible = true;
        Invalidate();
    }


    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        _blink.Stop();
        Invalidate();
    }


    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        InvalidateWrap();
        Invalidate();
    }


    protected override bool IsInputKey(Keys keyData) => true;

    protected override AccessibleObject CreateAccessibilityInstance() => new EditorAccessibleObject(this);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _blink.Dispose();
            foreach (SolidBrush brush in _brushes.Values)
            {
                brush.Dispose();
            }
        }

        base.Dispose(disposing);
    }


    private static bool TryTaskMarker(string trimmed, out string marker)
    {
        marker = string.Empty;
        foreach (string bullet in new[] { "- ", "* ", "+ " })
        {
            if (!trimmed.StartsWith(bullet, StringComparison.Ordinal))
            {
                continue;
            }

            int bodyStart = bullet.Length;
            if (trimmed.Length >= bodyStart + 3
                && trimmed[bodyStart] == '['
                && trimmed[bodyStart + 1] is ' ' or 'x' or 'X'
                && trimmed[bodyStart + 2] == ']')
            {
                int end = bodyStart + 3;
                if (end < trimmed.Length && trimmed[end] == ' ')
                {
                    end++;
                }

                marker = trimmed[..end];
                return true;
            }
        }

        return false;
    }


    private static int ListMarkerLength(string trimmed)
    {
        if (trimmed.Length >= 2 && (trimmed[0] is '-' or '*' or '+') && trimmed[1] == ' ')
        {
            return 2;
        }

        int digits = 0;
        while (digits < trimmed.Length && char.IsAsciiDigit(trimmed[digits]))
        {
            digits++;
        }

        if (digits > 0 && digits + 1 < trimmed.Length && trimmed[digits] is '.' or ')' && trimmed[digits + 1] == ' ')
        {
            return digits + 2;
        }

        return 0;
    }


    private static string LeadingWhitespace(string line)
    {
        int n = 0;
        while (n < line.Length && line[n] == ' ')
        {
            n++;
        }

        return line[..n];
    }


    private static string RemoveTaskPrefix(string body)
    {
        foreach (string marker in new[] { "- ", "* ", "+ " })
        {
            if (body.StartsWith(marker, StringComparison.Ordinal)
                && body.Length >= marker.Length + 3
                && body[marker.Length] == '['
                && body[marker.Length + 1] is ' ' or 'x' or 'X'
                && body[marker.Length + 2] == ']')
            {
                int cut = marker.Length + 3;
                if (cut < body.Length && body[cut] == ' ')
                {
                    cut++;
                }

                return body[cut..];
            }
        }

        return body;
    }


    private static string RemoveBulletPrefix(string body)
    {
        foreach (string marker in new[] { "- ", "* ", "+ " })
        {
            if (body.StartsWith(marker, StringComparison.Ordinal))
            {
                return body[marker.Length..];
            }
        }

        return body;
    }


    private static string RemoveOrderedPrefix(string body)
    {
        int i = 0;
        while (i < body.Length && char.IsAsciiDigit(body[i]))
        {
            i++;
        }

        if (i > 0 && i + 1 < body.Length && body[i] == '.' && body[i + 1] == ' ')
        {
            return body[(i + 2)..];
        }

        return body;
    }


    private static string RemoveQuotePrefix(string body)
    {
        if (body.StartsWith("> ", StringComparison.Ordinal))
        {
            return body[2..];
        }

        return body == ">" ? string.Empty : body;
    }


    private static char? ClosingPair(char c) => c switch
    {
        '(' => ')',
        '[' => ']',
        '{' => '}',
        '"' => '"',
        '\'' => '\'',
        '`' => '`',
        '*' => '*',
        '_' => '_',
        '~' => '~',
        '$' => '$',
        _ => null,
    };

    private static bool ClipboardContainsImage()
    {
        try
        {
            return Clipboard.ContainsImage();
        }
        catch
        {
            return false;
        }
    }


    private void UpdateCompletion()
    {
        if (IsReadOnly || _slashOpen)
        {
            _completionOpen = false;
            _completionItems = [];
            return;
        }

        CompletionState? state = EditorCompletion.GetState(_text, _caret, CompletionContext);
        if (state is null || state.Items.Count == 0)
        {
            _completionOpen = false;
            _completionItems = [];
            _completionIndex = 0;
            Invalidate();
            return;
        }

        _completionOpen = true;
        _completionStart = state.Start;
        _completionItems = [.. state.Items];
        _completionIndex = 0;
        Invalidate();
    }


    private void UpdateSlashMenu()
    {
        if (IsReadOnly)
        {
            _slashOpen = false;
            return;
        }

        if (SlashCommands.TryMatch(_text, _caret, out SlashMatch match))
        {
            _slashOpen = true;
            _slashStart = match.Start;
            _slashItems = [.. match.Items];
            _slashIndex = 0;
        }
        else
        {
            _slashOpen = false;
            _slashItems = [];
            _slashIndex = 0;
        }

        Invalidate();
    }


    // ------------------------------------------------------------- wrapping
    private void InvalidateWrap()
    {
        _wrapText = "\u0000";
        _tokens.Clear();
    }


    private void EnsureWrap()
    {
        if (_wrapText == _text && Math.Abs(_wrapWidth - WrapWidth) < 0.5f)
        {
            return;
        }

        _wrapText = _text;
        _wrapWidth = (int)WrapWidth;
        _lines = BuildLines(_text, MonoFont, WrapWidth);
        BuildLogicalLineIndex();
        _tokens = HighlightMarkdown
            ? SyntaxHighlighter.Tokenize(_text, LanguageMode.Markdown, new HighlightState())
            : [];
        _scroll.Max = MathF.Max(0f, (_lines.Count * LineHeight) - ClientSize.Height + 8f);
    }


    private List<VisualLine> BuildLines(string text, Font font, float width)
    {
        var lines = new List<VisualLine>(Math.Max(4, text.Length / 60));
        int index = 0;

        while (index <= text.Length)
        {
            int newline = text.IndexOf('\n', index);
            int end = newline < 0 ? text.Length : newline;

            if (end - index <= 0)
            {
                lines.Add(new VisualLine { Start = index, Length = 0, HardBreak = newline >= 0 });
                index = end + 1;
                if (newline < 0)
                {
                    break;
                }

                continue;
            }

            int cursor = index;
            while (cursor < end)
            {
                float measured = _fonts.Measure(text[cursor..end], font);
                if (measured <= width)
                {
                    lines.Add(new VisualLine { Start = cursor, Length = end - cursor, HardBreak = newline >= 0 });
                    cursor = end;
                    break;
                }

                // find the furthest word boundary that fits
                int best = -1;
                int probe = cursor + 1;
                while (probe <= end)
                {
                    int space = text.IndexOf(' ', probe, end - probe);
                    int candidate = space < 0 ? end : space;
                    float w = _fonts.Measure(text[cursor..candidate], font);
                    if (w <= width)
                    {
                        best = candidate;
                        if (space < 0)
                        {
                            break;
                        }

                        probe = space + 1;
                        continue;
                    }

                    break;
                }

                if (best <= cursor)
                {
                    // no space fits: hard-break by characters
                    int chars = Math.Max(1, (int)((width / MathF.Max(1f, _fonts.Measure(text[cursor..end], font))) * (end - cursor)));
                    best = Math.Min(end, cursor + chars);
                    if (best <= cursor)
                    {
                        best = cursor + 1;
                    }
                }

                lines.Add(new VisualLine { Start = cursor, Length = best - cursor, HardBreak = false });
                cursor = best;
                if (cursor < end && text[cursor] == ' ')
                {
                    cursor++;
                }

                if (cursor >= end)
                {
                    lines[^1].HardBreak = newline >= 0;
                }
            }

            index = end + 1;
            if (newline < 0)
            {
                break;
            }
        }

        if (lines.Count == 0)
        {
            lines.Add(new VisualLine { Start = 0, Length = 0 });
        }

        return lines;
    }


    private int LineOf(int offset)
    {
        EnsureWrap();
        int lo = 0;
        int hi = _lines.Count - 1;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) / 2;
            if (_lines[mid].Start <= offset)
            {
                lo = mid;
            }
            else
            {
                hi = mid - 1;
            }
        }

        return lo;
    }


    private float LineTop(int index) => (index * LineHeight) - _scrollY;

    private float XInLine(int lineIndex, int offset)
    {
        VisualLine line = _lines[lineIndex];
        int from = line.Start;
        int length = Math.Clamp(offset - from, 0, line.Length);
        return TextLeft + _fonts.Measure(_text.Substring(from, length), MonoFont);
    }


    // -------------------------------------------------------------- scrolling
    private void BuildLogicalLineIndex()
    {
        var starts = new List<int> { 0 };
        for (int i = 1; i < _lines.Count; i++)
        {
            if (_lines[i - 1].HardBreak)
            {
                starts.Add(i);
            }
        }

        _logicalLineStarts = [.. starts];
    }


    private int LogicalLineNumber(int visualIndex)
    {
        int lo = 0;
        int hi = _logicalLineStarts.Length - 1;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) / 2;
            if (_logicalLineStarts[mid] <= visualIndex)
            {
                lo = mid;
            }
            else
            {
                hi = mid - 1;
            }
        }

        return lo + 1;
    }


    private int VisualLineIndexForLogicalLine(int oneBasedLine)
    {
        EnsureWrap();
        int target = Math.Clamp(oneBasedLine, 1, _logicalLineStarts.Length);
        return _logicalLineStarts[target - 1];
    }


    private void EnsureCaretVisible()
    {
        int line = LineOf(_caret);
        float top = line * LineHeight;
        float bottom = top + LineHeight;
        float previous = _scrollY;

        if (top - _scrollY < 0)
        {
            _scrollY = MathF.Max(0f, top - LineHeight);
        }
        else if (bottom - _scrollY > ClientSize.Height - 6)
        {
            _scrollY = bottom - ClientSize.Height + 12f;
        }

        ClampScroll();
        if (MathF.Abs(previous - _scrollY) > 0.5f)
        {
            ViewportChanged?.Invoke(this, EventArgs.Empty);
        }
    }


    private void ClampScroll()
    {
        float max = MathF.Max(0f, (_lines.Count * LineHeight) - ClientSize.Height + 10f);
        _scrollY = Math.Clamp(_scrollY, 0f, max);
    }


    private void PaintCompletion(Graphics g)
    {
        if (!_completionOpen || _completionItems.Count == 0)
        {
            return;
        }

        var labels = new List<string>(_completionItems.Count);
        foreach (CompletionItem item in _completionItems)
        {
            labels.Add(item.Label);
        }

        PaintPopup(g, labels, _completionIndex);
    }


    private void PaintPopup(Graphics g, IReadOnlyList<string> labels, int selected)
    {
        if (labels.Count == 0)
        {
            return;
        }

        Font font = MonoFont;
        float itemHeight = MathF.Max(20f, LineHeight);
        float width = 260f;
        float x = MathF.Min(TextLeft + 28f, MathF.Max(4f, ClientSize.Width - width - 6f));
        int caretLine = Math.Clamp(LineOf(_caret), 0, Math.Max(0, _lines.Count - 1));
        float y = LineTop(caretLine) + LineHeight;
        float height = (itemHeight * labels.Count) + 8f;
        if (y + height > ClientSize.Height - 8f)
        {
            y = MathF.Max(4f, LineTop(caretLine) - height);
        }

        var box = new RectangleF(x, y, width, height);
        using (var fill = new SolidBrush(_theme.Colors.Surface))
        {
            g.FillRectangle(fill, box);
        }

        using (var border = new Pen(_theme.Colors.BorderStrong, 1f))
        {
            g.DrawRectangle(border, box.X, box.Y, box.Width, box.Height);
        }

        for (int i = 0; i < labels.Count; i++)
        {
            var item = new RectangleF(box.X + 3f, box.Y + 4f + (i * itemHeight), box.Width - 6f, itemHeight);
            if (i == selected)
            {
                using var sel = new SolidBrush(_theme.Colors.AccentSoft);
                g.FillRectangle(sel, item);
            }

            using var text = new SolidBrush(_theme.Colors.Text);
            g.DrawString(labels[i], font, text, item.X + 4f, item.Y + 1f, TextFormat.Typographic);
        }
    }


    private void PaintSlashMenu(Graphics g)
    {
        if (!_slashOpen || _slashItems.Count == 0)
        {
            return;
        }

        var labels = new List<string>(_slashItems.Count);
        foreach (SlashCommand command in _slashItems)
        {
            labels.Add(L.T(command.LabelKey));
        }

        PaintPopup(g, labels, _slashIndex);
    }


    private List<(string Text, float X, Brush Brush)> BuildLineRuns(VisualLine line, string content, float y, float lineHeight)
    {
        _runPool.Clear();
        Font mono = MonoFont;
        float x = TextLeft;
        int i = 0;

        while (i < content.Length)
        {
            TokenKind kind = TokenAt(line.Start + i);
            int start = i;
            while (i < content.Length && TokenAt(line.Start + i) == kind)
            {
                i++;
            }

            string chunk = content[start..i];
            _runPool.Add((chunk, x, GetBrush(kind)));
            x += _fonts.Measure(chunk, mono);
        }

        _ = y;
        _ = lineHeight;
        return _runPool;
    }


    private Brush GetBrush(TokenKind kind)
    {
        if (_brushes.TryGetValue(kind, out SolidBrush? cached) && cached.Color.ToArgb() == ColorFor(kind).ToArgb())
        {
            return cached;
        }

        if (cached is not null)
        {
            cached.Dispose();
        }

        var brush = new SolidBrush(ColorFor(kind));
        _brushes[kind] = brush;
        return brush;
    }


    private Color ColorFor(TokenKind kind) => kind switch
    {
        TokenKind.Keyword => Colors.Keyword,
        TokenKind.String => Colors.String,
        TokenKind.Number => Colors.Number,
        TokenKind.Comment => Colors.Comment,
        TokenKind.Type => Colors.TypeName,
        TokenKind.Function => Colors.Function,
        TokenKind.Punctuation => Colors.Punctuation,
        TokenKind.Property => Colors.TypeName,
        TokenKind.Tag => Colors.Accent,
        TokenKind.Attribute => Colors.Function,
        TokenKind.ImageAlt => Colors.MarkdownImageAlt,
        TokenKind.ImageUrl => Colors.MarkdownImageUrl,
        TokenKind.ImageTitle => Colors.MarkdownImageTitle,
        TokenKind.LinkText => Colors.MarkdownLinkText,
        TokenKind.LinkUrl => Colors.MarkdownLinkUrl,
        TokenKind.LinkTitle => Colors.MarkdownLinkTitle,
        _ => Colors.Text,
    };

    private TokenKind TokenAt(int index)
    {
        if (_tokens.Count == 0)
        {
            return TokenKind.Plain;
        }

        int lo = 0;
        int hi = _tokens.Count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            Token token = _tokens[mid];
            if (index < token.Start)
            {
                hi = mid - 1;
            }
            else if (index >= token.Start + token.Length)
            {
                lo = mid + 1;
            }
            else
            {
                return token.Kind;
            }
        }

        return TokenKind.Plain;
    }


    private void PaintScrollbar(Graphics g)
    {
        float content = _lines.Count * LineHeight;
        if (content <= ClientSize.Height)
        {
            return;
        }

        const float width = 7f;
        float x = ClientSize.Width - width - 2f;
        float trackHeight = ClientSize.Height - 8f;
        float thumbHeight = MathF.Max(36f, trackHeight * (ClientSize.Height / content));
        float progress = _scrollY / MathF.Max(1f, content - ClientSize.Height);
        float top = 4f + ((trackHeight - thumbHeight) * Math.Clamp(progress, 0f, 1f));

        using var brush = new SolidBrush(Color.FromArgb(150, Colors.ScrollThumb));
        using GraphicsPath path = MdViewer.Render.Rendering.PaintContext.RoundedPath(new RectangleF(x, top, width, thumbHeight), width / 2f);
        g.FillPath(brush, path);
    }


    private void InvalidateCaret()
    {
        int line = LineOf(_caret);
        Invalidate(new Rectangle(0, (int)LineTop(line) - 2, ClientSize.Width, (int)LineHeight + 4));
    }


    private void SetCaret(int offset, bool select)
    {
        _caret = Math.Clamp(offset, 0, _text.Length);
        if (!select)
        {
            _anchor = _caret;
        }

        Dirty = true;
        EnsureCaretVisible();
        _caretVisible = true;
        _blink.Stop();
        _blink.Start();
        Invalidate();
        CaretMoved?.Invoke(this, EventArgs.Empty);
    }


    private void MoveCaret(int offset, bool select)
    {
        SetCaret(offset, select);
    }


    private int PreviousWord(int from)
    {
        int i = Math.Max(0, from - 1);
        while (i > 0 && char.IsWhiteSpace(_text[i]))
        {
            i--;
        }

        while (i > 0 && !char.IsWhiteSpace(_text[i - 1]))
        {
            i--;
        }

        return i;
    }


    private int NextWord(int from)
    {
        int i = Math.Min(_text.Length, from);
        while (i < _text.Length && !char.IsWhiteSpace(_text[i]))
        {
            i++;
        }

        while (i < _text.Length && char.IsWhiteSpace(_text[i]))
        {
            i++;
        }

        return i;
    }


    private int LineStart(int offset)
    {
        int index = _text.LastIndexOf('\n', Math.Max(0, offset - 1));
        return index < 0 ? 0 : index + 1;
    }


    private int LineEnd(int offset)
    {
        int index = _text.IndexOf('\n', Math.Min(offset, _text.Length));
        return index < 0 ? _text.Length : index;
    }


    private int LineUp(int offset)
    {
        int start = LineStart(offset);
        if (start == 0)
        {
            return 0;
        }

        int previousStart = LineStart(start - 1);
        int column = offset - start;
        return Math.Min(previousStart + column, start - 1);
    }


    private int LineDown(int offset)
    {
        int end = LineEnd(offset);
        if (end >= _text.Length)
        {
            return _text.Length;
        }

        int nextStart = end + 1;
        int nextEnd = LineEnd(nextStart);
        int column = offset - LineStart(offset);
        return Math.Min(nextStart + column, nextEnd);
    }


    // --------------------------------------------------------------- editing
    private void RecordUndo(bool typing)
    {
        DateTime now = DateTime.UtcNow;
        if (typing && _undo.Count > 0 && _undo[^1].Typing && (now - _undo[^1].Stamp).TotalMilliseconds < 900)
        {
            _undo[^1].Stamp = now;
            return;
        }

        _undo.Add(new UndoEntry { Text = _text, Caret = _caret, Anchor = _anchor, Stamp = now, Typing = typing });
        if (_undo.Count > 400)
        {
            _undo.RemoveAt(0);
        }

        _redo.Clear();
    }


    private void DeleteSelectionCore()
    {
        (int start, int end) = Selection;
        if (start == end)
        {
            return;
        }

        _text = _text.Remove(start, end - start);
        _caret = start;
        _anchor = start;
        InvalidateWrap();
    }


    private void DeleteSelection()
    {
        if (!HasSelection)
        {
            return;
        }

        RecordUndo(typing: false);
        DeleteSelectionCore();
        Dirty = true;
        Invalidate();
        TextChanged?.Invoke(this, EventArgs.Empty);
        TextChangedByUser?.Invoke(this, EventArgs.Empty);
    }


    private void Backspace()
    {
        if (!HasSelection)
        {
            if (_caret == 0)
            {
                return;
            }

            int start = _caret;
            int length = 1;
            while (start > 0 && char.IsLowSurrogate(_text[Math.Max(0, start - 1)]))
            {
                start--;
                length++;
            }

            RecordUndo(typing: false);
            _text = _text.Remove(start - 1, length);
            _caret = start - 1;
            _anchor = _caret;
        }
        else
        {
            RecordUndo(typing: false);
            DeleteSelectionCore();
        }

        Dirty = true;
        InvalidateWrap();
        EnsureCaretVisible();
        Invalidate();
        TextChanged?.Invoke(this, EventArgs.Empty);
        TextChangedByUser?.Invoke(this, EventArgs.Empty);
    }


    private void DeleteForward()
    {
        if (HasSelection)
        {
            DeleteSelection();
            return;
        }

        if (_caret >= _text.Length)
        {
            return;
        }

        RecordUndo(typing: false);
        _text = _text.Remove(_caret, 1);
        Dirty = true;
        InvalidateWrap();
        Invalidate();
        TextChanged?.Invoke(this, EventArgs.Empty);
        TextChangedByUser?.Invoke(this, EventArgs.Empty);
    }


    private void RemoveLineContent(int lineStart, int indentLength, int lineLength)
    {
        // Removes the marker from the current line, keeping indentation.
        int remove = Math.Min(lineLength, indentLength);
        ApplyEdit(lineStart + remove, lineLength - remove, string.Empty, lineStart + remove, lineStart + remove);
    }


    private void IndentSelection(bool indent)
    {
        (int start, int end) = Selection;
        int firstLine = LineStart(start);
        int lastLine = LineEnd(end);
        RecordUndo(typing: false);

        string block = _text[firstLine..lastLine];
        string[] lines = block.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            if (indent)
            {
                lines[i] = "    " + lines[i];
            }
            else if (lines[i].StartsWith("    ", StringComparison.Ordinal))
            {
                lines[i] = lines[i][4..];
            }
            else if (lines[i].StartsWith(' '))
            {
                lines[i] = lines[i][1..];
            }
        }

        string replacement = string.Join('\n', lines);
        _text = _text.Remove(firstLine, lastLine - firstLine).Insert(firstLine, replacement);
        int delta = replacement.Length - block.Length;
        _caret = Math.Clamp(_caret + (indent ? 4 : -Math.Min(4, delta == 0 ? 0 : 4)), 0, _text.Length);
        _anchor = Math.Clamp(_anchor, 0, _text.Length);
        Dirty = true;
        InvalidateWrap();
        Invalidate();
        TextChanged?.Invoke(this, EventArgs.Empty);
        TextChangedByUser?.Invoke(this, EventArgs.Empty);
    }


    private void WrapSelection(string prefix, string? suffix = null)
    {
        suffix ??= prefix;
        (int start, int end) = Selection;
        if (start == end)
        {
            InsertText(prefix + suffix);
            _caret = start + prefix.Length;
            _anchor = _caret;
            Invalidate();
            return;
        }

        RecordUndo(typing: false);
        string selected = _text[start..end];

        // Toggle: strip the markers when they already wrap the selection or sit around it.
        if (selected.Length >= prefix.Length + suffix.Length
            && selected.StartsWith(prefix, StringComparison.Ordinal)
            && selected.EndsWith(suffix, StringComparison.Ordinal))
        {
            string inner = selected[prefix.Length..^suffix.Length];
            _text = _text.Remove(start, end - start).Insert(start, inner);
            _anchor = start;
            _caret = start + inner.Length;
        }
        else if (start >= prefix.Length
            && end + suffix.Length <= _text.Length
            && _text.AsSpan(start - prefix.Length, prefix.Length).SequenceEqual(prefix)
            && _text.AsSpan(end, suffix.Length).SequenceEqual(suffix))
        {
            _text = _text.Remove(end, suffix.Length).Remove(start - prefix.Length, prefix.Length);
            _anchor = start - prefix.Length;
            _caret = end - prefix.Length;
        }
        else
        {
            _text = _text.Remove(start, end - start).Insert(start, prefix + selected + suffix);
            _caret = start + prefix.Length + selected.Length;
            _anchor = start + prefix.Length;
        }

        Dirty = true;
        InvalidateWrap();
        Invalidate();
        TextChanged?.Invoke(this, EventArgs.Empty);
        TextChangedByUser?.Invoke(this, EventArgs.Empty);
    }


    // ------------------------------------------------------------ formatting
    private void ApplyEdit(int start, int length, string replacement, int caret, int anchor)
    {
        RecordUndo(typing: false);
        _text = _text.Remove(start, length).Insert(start, replacement);
        _caret = Math.Clamp(caret, 0, _text.Length);
        _anchor = Math.Clamp(anchor, 0, _text.Length);
        Dirty = true;
        InvalidateWrap();
        EnsureCaretVisible();
        Invalidate();
        TextChanged?.Invoke(this, EventArgs.Empty);
        TextChangedByUser?.Invoke(this, EventArgs.Empty);
        CaretMoved?.Invoke(this, EventArgs.Empty);
    }


    private void ToggleHeading(int level)
    {
        int lineStart = LineStart(_caret);
        int lineEnd = LineEnd(_caret);
        string line = _text[lineStart..lineEnd];
        int indentLength = line.Length - line.TrimStart().Length;
        string indent = line[..indentLength];
        string body = line[indentLength..];

        int existing = 0;
        while (existing < body.Length && body[existing] == '#')
        {
            existing++;
        }

        bool hasSpace = existing > 0 && existing < body.Length && body[existing] == ' ';
        int strip = existing == 0 ? 0 : (hasSpace ? existing + 1 : existing);

        if (existing == level && hasSpace)
        {
            // Same level: toggle the heading off.
            string bare = body[strip..];
            ApplyEdit(lineStart + indentLength, body.Length, bare, lineStart + indentLength + Math.Max(0, _caret - lineStart - indentLength - strip), lineStart + indentLength);
            return;
        }

        string prefix = new string('#', level) + " ";
        string replacement = prefix + body[strip..];
        int newCaret = lineStart + indentLength + prefix.Length + Math.Max(0, _caret - lineStart - indentLength - strip);
        ApplyEdit(lineStart + indentLength, body.Length, replacement, newCaret, lineStart + indentLength + prefix.Length);
    }


    private void ToggleBlockPrefix(string kind)
    {
        (int selStart, int selEnd) = Selection;
        int firstLine = LineStart(selStart);
        int lastLine = LineEnd(selEnd);
        string block = _text[firstLine..lastLine];
        string[] lines = block.Split('\n');

        bool HasPrefix(string line)
        {
            string body = line.TrimStart();
            return kind switch
            {
                "quote" => body.StartsWith("> ", StringComparison.Ordinal) || body == ">",
                "bullet" => RemoveBulletPrefix(body) != body && RemoveTaskPrefix(body) == body,
                "numbered" => RemoveOrderedPrefix(body) != body,
                _ => RemoveTaskPrefix(body) != body,
            };
        }

        bool allHave = lines.Length > 0 && lines.All(HasPrefix);
        var result = new string[lines.Length];
        int number = 1;
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            string indent = LeadingWhitespace(line);
            string body = line[indent.Length..];
            if (allHave)
            {
                string bare = kind switch
                {
                    "quote" => RemoveQuotePrefix(body),
                    "bullet" => RemoveBulletPrefix(body),
                    "numbered" => RemoveOrderedPrefix(body),
                    _ => RemoveTaskPrefix(body),
                };
                result[i] = indent + bare;
                continue;
            }

            string stripped = kind switch
            {
                "bullet" => RemoveBulletPrefix(RemoveTaskPrefix(body)),
                "numbered" => RemoveOrderedPrefix(RemoveTaskPrefix(RemoveBulletPrefix(body))),
                "task" => RemoveTaskPrefix(RemoveBulletPrefix(body)),
                _ => body,
            };

            result[i] = kind switch
            {
                "quote" => indent + "> " + body,
                "bullet" => indent + "- " + stripped,
                "numbered" => indent + (number++).ToString(System.Globalization.CultureInfo.InvariantCulture) + ". " + stripped,
                _ => indent + "- [ ] " + stripped,
            };
        }

        string replacement = string.Join('\n', result);
        if (replacement == block)
        {
            return;
        }

        ApplyEdit(firstLine, block.Length, replacement, firstLine + replacement.Length, firstLine + replacement.Length);
    }


    private void WrapBlock(string open, string close)
    {
        (int start, int end) = Selection;
        if (start == end)
        {
            string block = open + "\n\n" + close;
            ApplyEdit(start, 0, block, start + open.Length + 1, start + open.Length + 1);
            return;
        }

        string selected = _text[start..end];
        string replacement = open + "\n" + selected + "\n" + close;
        ApplyEdit(start, end - start, replacement, start + replacement.Length, start + replacement.Length);
    }


    private void InsertHorizontalRule()
    {
        int at = LineEnd(_caret);
        bool emptyLine = _text[LineStart(_caret)..at].Trim().Length == 0;
        string insertion = (emptyLine ? string.Empty : "\n") + "---\n";
        ApplyEdit(at, 0, insertion, at + insertion.Length, at + insertion.Length);
    }


    private void InsertTable()
    {
        const string template = "| Column 1 | Column 2 |\n| --- | --- |\n|  |  |\n";
        int lineStart = LineStart(_caret);
        bool emptyLine = _text[lineStart..LineEnd(_caret)].Trim().Length == 0;
        string insertion = (emptyLine ? string.Empty : "\n") + template;
        ApplyEdit(lineStart, 0, insertion, lineStart + insertion.Length, lineStart + insertion.Length);
    }


    private void ToggleTaskCheckbox()
    {
        int start = LineStart(_caret);
        int end = LineEnd(_caret);
        string line = _text[start..end];
        int open = line.IndexOf("[ ]", StringComparison.Ordinal);
        if (open >= 0)
        {
            ApplyEdit(start + open, 3, "[x]", _caret, _anchor);
            return;
        }

        open = line.IndexOf("[x]", StringComparison.Ordinal);
        if (open < 0)
        {
            open = line.IndexOf("[X]", StringComparison.Ordinal);
        }

        if (open >= 0)
        {
            ApplyEdit(start + open, 3, "[ ]", _caret, _anchor);
            return;
        }

        int indentLength = line.Length - line.TrimStart().Length;
        string indent = line[..indentLength];
        string bare = RemoveBulletPrefix(line[indentLength..]);
        string replacement = indent + "- [ ] " + bare;
        ApplyEdit(start, line.Length, replacement, start + replacement.Length, start + replacement.Length);
    }


    private bool TryAutoPair(char c)
    {
        // Closing brackets step over an auto-inserted twin instead of doubling it.
        if ((c is ')' or ']' or '}') && _caret < _text.Length && _text[_caret] == c)
        {
            SetCaret(_caret + 1, select: false);
            return true;
        }

        char? close = ClosingPair(c);
        if (close is null)
        {
            return false;
        }

        if (c == '\'' && _caret > 0 && char.IsLetterOrDigit(_text[_caret - 1]))
        {
            return false;
        }

        if (HasSelection)
        {
            (int start, int end) = Selection;
            string selected = _text[start..end];
            string wrapped = c + selected + close.Value;
            ApplyEdit(start, end - start, wrapped, start + wrapped.Length, start + wrapped.Length);
            return true;
        }

        // Symmetric marker directly under the caret: step over it.
        if (c == close.Value && _caret < _text.Length && _text[_caret] == c)
        {
            SetCaret(_caret + 1, select: false);
            return true;
        }

        string pair = string.Concat(c, close.Value);
        ApplyEdit(_caret, 0, pair, _caret + 1, _caret + 1);
        return true;
    }


    private void OnContextMenuOpening(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_contextMenu is null)
        {
            return;
        }

        _contextMenu.Items.Clear();

        void Add(string key, Action action, bool enabled = true)
        {
            var item = new ToolStripMenuItem(L.T(key)) { Enabled = enabled };
            item.Click += (_, _) => action();
            _contextMenu.Items.Add(item);
        }

        bool hasText;
        try
        {
            hasText = Clipboard.ContainsText();
        }
        catch
        {
            hasText = false;
        }

        Add(
            "ctx.cut",
            () =>
            {
                CopySelection();
                DeleteSelection();
            },
            !IsReadOnly && HasSelection);
        Add("ctx.copy", CopySelection, HasSelection);
        Add("ctx.paste", Paste, !IsReadOnly && (hasText || ClipboardContainsImage()));
        Add("ctx.selectAll", () =>
        {
            _anchor = 0;
            _caret = _text.Length;
            Invalidate();
        });
        _contextMenu.Items.Add(new ToolStripSeparator());

        var format = new ToolStripMenuItem(L.T("menu.format"));
        void AddFormat(string key, FormatKind kind)
        {
            var item = new ToolStripMenuItem(L.T(key)) { Enabled = !IsReadOnly };
            item.Click += (_, _) => ApplyFormat(kind);
            format.DropDownItems.Add(item);
        }

        AddFormat("fmt.h1", FormatKind.Heading1);
        AddFormat("fmt.h2", FormatKind.Heading2);
        AddFormat("fmt.h3", FormatKind.Heading3);
        format.DropDownItems.Add(new ToolStripSeparator());
        AddFormat("fmt.bold", FormatKind.Bold);
        AddFormat("fmt.italic", FormatKind.Italic);
        AddFormat("fmt.strike", FormatKind.Strike);
        AddFormat("fmt.code", FormatKind.InlineCode);
        format.DropDownItems.Add(new ToolStripSeparator());
        AddFormat("fmt.quote", FormatKind.Quote);
        AddFormat("fmt.bullet", FormatKind.BulletList);
        AddFormat("fmt.numbered", FormatKind.NumberedList);
        AddFormat("fmt.task", FormatKind.TaskList);
        format.DropDownItems.Add(new ToolStripSeparator());
        AddFormat("fmt.codeBlock", FormatKind.CodeBlock);
        AddFormat("fmt.mathBlock", FormatKind.MathBlock);
        AddFormat("fmt.mermaidBlock", FormatKind.MermaidBlock);
        AddFormat("fmt.link", FormatKind.Link);
        AddFormat("fmt.image", FormatKind.Image);
        AddFormat("fmt.table", FormatKind.Table);
        AddFormat("fmt.hr", FormatKind.HorizontalRule);
        format.DropDownItems.Add(new ToolStripSeparator());
        AddFormat("fmt.toggleTask", FormatKind.ToggleTask);
        format.DropDownItems.Add(new ToolStripSeparator());
        var tableEditor = new ToolStripMenuItem(L.T("fmt.tableEditor")) { Enabled = !IsReadOnly };
        tableEditor.Click += (_, _) => TableEditorRequested?.Invoke(this, EventArgs.Empty);
        format.DropDownItems.Add(tableEditor);
        _contextMenu.Items.Add(format);
        Add("fmt.symbols", () => SymbolPaletteRequested?.Invoke(this, EventArgs.Empty), !IsReadOnly);
    }


    private void CopySelection()
    {
        string text = SelectedText;
        if (text.Length > 0)
        {
            Clipboard.SetText(text);
        }
    }


    private void Paste()
    {
        try
        {
            if (Clipboard.ContainsImage())
            {
                Image? image = Clipboard.GetImage();
                if (image is not null)
                {
                    ImagePasteRequested?.Invoke(this, image);
                    return;
                }
            }

            if (Clipboard.ContainsData(DataFormats.Html))
            {
                if (Clipboard.GetDataObject()?.GetData(DataFormats.Html) is string cfHtml && PasteHtml(cfHtml))
                {
                    return;
                }
            }

            if (!Clipboard.ContainsText())
            {
                return;
            }

            InsertText(Clipboard.GetText().Replace("\r\n", "\n"));
        }
        catch
        {
            // clipboard unavailable
        }
    }


    private void Undo(bool redo)
    {
        if (redo)
        {
            Redo();
            return;
        }

        if (_undo.Count == 0)
        {
            return;
        }

        UndoEntry entry = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        _redo.Add(new UndoEntry { Text = _text, Caret = _caret, Anchor = _anchor, Stamp = DateTime.UtcNow });
        _text = entry.Text;
        _caret = Math.Min(entry.Caret, _text.Length);
        _anchor = Math.Min(entry.Anchor, _text.Length);
        Dirty = true;
        InvalidateWrap();
        EnsureCaretVisible();
        Invalidate();
        TextChanged?.Invoke(this, EventArgs.Empty);
        TextChangedByUser?.Invoke(this, EventArgs.Empty);
    }


    private void Redo()
    {
        if (_redo.Count == 0)
        {
            return;
        }

        UndoEntry entry = _redo[^1];
        _redo.RemoveAt(_redo.Count - 1);
        _undo.Add(new UndoEntry { Text = _text, Caret = _caret, Anchor = _anchor, Stamp = DateTime.UtcNow });
        _text = entry.Text;
        _caret = Math.Min(entry.Caret, _text.Length);
        _anchor = Math.Min(entry.Anchor, _text.Length);
        Dirty = true;
        InvalidateWrap();
        EnsureCaretVisible();
        Invalidate();
        TextChanged?.Invoke(this, EventArgs.Empty);
        TextChangedByUser?.Invoke(this, EventArgs.Empty);
    }


    // ---------------------------------------------------------------- mouse
    private int OffsetAt(Point point)
    {
        EnsureWrap();
        int lineIndex = Math.Clamp((int)((point.Y + _scrollY) / LineHeight), 0, _lines.Count - 1);
        VisualLine line = _lines[lineIndex];
        if (line.Length == 0)
        {
            return line.Start;
        }

        float target = point.X - TextLeft;
        if (target <= 0)
        {
            return line.Start;
        }

        string content = _text.Substring(line.Start, line.Length);
        int best = line.Length;
        float previous = 0f;
        for (int i = 1; i <= content.Length; i++)
        {
            float width = _fonts.Measure(content[..i], MonoFont);
            if (target < (previous + width) / 2f)
            {
                best = i - 1;
                break;
            }

            previous = width;
        }

        return line.Start + best;
    }


    private sealed class VisualLine
    {
        public int Start;
        public int Length;
        public bool HardBreak;
    }

    private sealed class UndoEntry
    {
        public string Text = string.Empty;
        public int Caret;
        public int Anchor;
        public DateTime Stamp;
        public bool Typing;
    }

    private sealed class EditorAccessibleObject(MarkdownEditor owner) : AccessibleObject
    {
        public override AccessibleRole Role => AccessibleRole.Text;

        public override string Name => L.T("a11y.editor");

        public override string Value => owner.Text;

        public override string Description => L.T("a11y.editor.hint");

        public override AccessibleStates State =>
            AccessibleStates.Focusable | (owner.IsReadOnly ? AccessibleStates.ReadOnly : AccessibleStates.None);
    }

    private sealed class VScroll
    {
        public float Max;
    }
}
