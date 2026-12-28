using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MdViewer.Render;
using MdViewer.Render.Layout;
using MdViewer.Render.Rendering;
using MdViewer.Render.Text;
using MdViewer.Render.Theming;

namespace MdViewer.App;

/// <summary>
/// The rendered document surface: a scrolling sheet with the measured layout
/// painted on it, plus link hover/click, per-code copy buttons and search hits.
/// Everything is custom-drawn so it looks the same at every zoom level.
/// </summary>
public sealed class DocumentView : Control
{
    private readonly ScrollState _scroll = new();
    private readonly System.Windows.Forms.Timer _scrollTimer;
    private readonly ContextMenuStrip? _contextMenu;
    private string? _hoverLink;
    private string? _hoverControl;
    private LinkRegion? _pressedLink;
    private List<RectangleF> _searchHits = [];
    private int _searchCurrent = -1;
    private bool _draggingScrollbar;
    private float _dragOffset;
    private Dictionary<string, string> _glossary = new(StringComparer.CurrentCultureIgnoreCase);
    private List<string> _terms = [];
    private string? _tipTerm;
    private string? _tipText;
    private Point _tipAt;
    private TextSelectionMap? _textMap;
    private DocumentLayout? _textMapLayout;
    private int _selAnchor = -1;
    private int _selCaret = -1;
    private bool _mouseSelecting;
    private int _focusedLinkIndex = -1;

    public DocumentView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
        BackColor = Color.White;

        _scrollTimer = new System.Windows.Forms.Timer { Interval = 15 };
        _scrollTimer.Tick += (_, _) => AnimateScroll();

        _contextMenu = new ContextMenuStrip { ShowImageMargin = false };
        _contextMenu.Opening += OnContextMenuOpening;
        ContextMenuStrip = _contextMenu;
    }

    public event EventHandler<string>? LinkActivated;

    public event EventHandler<int>? ZoomRequested;

    public event EventHandler? ScrollChanged;

    /// <summary>A plain click on the page; the argument is the layout Y coordinate.</summary>
    public event EventHandler<float>? PositionClicked;

    /// <summary>Raised with a short message for the status toast.</summary>
    public event EventHandler<string>? Toast;

    public MarkdownRenderer? Renderer { get; set; }

    /// <summary>Focus mode dims everything except the block in the viewport centre.</summary>
    public bool FocusMode { get; set; }

    /// <summary>The block currently in focus (the one crossing the viewport centre), or null.</summary>
    public BlockLayout? FocusBlock => FocusMode && Renderer?.Layout is { } layout
        ? layout.FindBlock(_scroll.Value + (ClientSize.Height / 2f))
        : null;

    // ------------------------------------------------------------- accessibility

    /// <summary>The link currently focused with Tab (keyboard navigation).</summary>
    public LinkRegion? FocusedLink =>
        _focusedLinkIndex >= 0 && Renderer?.Layout is { } layout && _focusedLinkIndex < layout.Links.Count
            ? layout.Links[_focusedLinkIndex]
            : null;

    public float ScrollY => _scroll.Value;

    public float ContentHeight => Renderer?.Layout?.Height ?? 0f;

    public bool ShowSheet { get; set; } = true;

    /// <summary>Overrides the theme reading width (points at 100 % zoom).</summary>
    public float? ReadingWidthOverride { get; set; }

    /// <summary>
    /// Share of the free pane used by the reading column: 1 = 100 %, 0.75 = 75 %, 0.5 = 50 %.
    /// 100 % is measured after the outline sidebar, so a wide screen is actually used.
    /// </summary>
    public float WidthFraction { get; set; } = 1f;

    public string? EmptyTitle { get; set; }

    public string? EmptyHint { get; set; }

    public Palette Colors => Renderer?.Theme.Colors ?? ThemeCatalog.Light.Colors;

    // ------------------------------------------------------------- selection

    /// <summary>Flattened selectable text of the current layout (built lazily).</summary>
    public TextSelectionMap? SelectionMap
    {
        get
        {
            DocumentLayout? layout = Renderer?.Layout;
            if (layout is null)
            {
                _textMap = null;
                _textMapLayout = null;
                return null;
            }

            if (!ReferenceEquals(layout, _textMapLayout) || _textMap is null)
            {
                _textMap = TextSelectionMap.Build(layout);
                _textMapLayout = layout;
                _selAnchor = -1;
                _selCaret = -1;
            }

            return _textMap;
        }
    }

    public bool HasSelection => _selAnchor >= 0 && _selCaret >= 0 && _selAnchor != _selCaret;

    public (int Start, int End) SelectionRange => _selAnchor <= _selCaret ? (_selAnchor, _selCaret) : (_selCaret, _selAnchor);

    public string SelectedText
    {
        get
        {
            if (!HasSelection || SelectionMap is not { } map)
            {
                return string.Empty;
            }

            var (start, end) = SelectionRange;
            start = Math.Clamp(start, 0, map.Length);
            end = Math.Clamp(end, 0, map.Length);
            return end > start ? map.Text[start..end] : string.Empty;
        }
    }

    public RectangleF SheetRect => new(SheetLeft, -_scroll.Value, SheetWidth, ContentHeight);

    public float MeasuredContentWidth => ContentWidth;

    public float MeasuredSheetLeft => SheetLeft;

    // ------------------------------------------------------------- geometry
    private float DpiScale => DeviceDpi / 96f;

    private float PaddingX => (Renderer?.Theme.Type.PagePaddingX ?? 56f) * (Renderer?.Theme.Scale ?? 1f) * DpiScale;

    private float ContentWidth
    {
        get
        {
            Theme theme = Renderer?.Theme ?? ThemeCatalog.Light;
            float available = MathF.Max(240f, ClientSize.Width - (2f * PaddingX) - (40f * DpiScale));

            if (ReadingWidthOverride is float fixedWidth)
            {
                // An explicit width (--width) still wins, but it never overflows the pane.
                float scaled = fixedWidth * theme.Scale * DpiScale;
                return MathF.Max(240f, MathF.Min(scaled, available));
            }

            float fraction = WidthFraction <= 0f ? 1f : MathF.Min(1f, WidthFraction);
            return MathF.Max(240f, available * fraction);
        }
    }

    private float SheetWidth => ContentWidth + (2f * PaddingX);

    private float SheetLeft => MathF.Max(0f, (ClientSize.Width - SheetWidth) / 2f);

    public static string NumberedCode(string text)
    {
        string[] lines = text.Length == 0 ? [string.Empty] : text.Split('\n');
        int width = lines.Length.ToString(System.Globalization.CultureInfo.InvariantCulture).Length;
        var sb = new System.Text.StringBuilder(text.Length + (lines.Length * (width + 2)));
        for (int i = 0; i < lines.Length; i++)
        {
            if (i > 0)
            {
                sb.Append('\n');
            }

            sb.Append((i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(width))
                .Append("  ")
                .Append(lines[i]);
        }

        return sb.ToString();
    }

    /// <summary>Moves keyboard focus to the next (or previous) link and scrolls it into view.</summary>
    public LinkRegion? FocusNextLink(int direction = 1)
    {
        if (Renderer?.Layout is not { Links.Count: > 0 } layout)
        {
            return null;
        }

        _focusedLinkIndex = (((_focusedLinkIndex + direction) % layout.Links.Count) + layout.Links.Count) % layout.Links.Count;
        LinkRegion link = layout.Links[_focusedLinkIndex];
        ScrollTo(MathF.Max(0f, link.Bounds.Top - (ClientSize.Height * 0.3f)), animate: false);
        Invalidate();
        return link;
    }

    /// <summary>Activates the keyboard-focused link (Enter).</summary>
    public void ActivateFocusedLink()
    {
        if (FocusedLink is { } link)
        {
            LinkActivated?.Invoke(this, link.Target);
        }
    }

    public void RefreshTheme()
    {
        BackColor = Colors.Canvas;
        Invalidate();
    }

    public void OnLayoutChanged()
    {
        _scroll.Max = Math.Max(0f, ContentHeight);
        if (_scroll.Value > _scroll.Max)
        {
            _scroll.Value = _scroll.Max;
        }

        _textMap = null;
        _textMapLayout = null;
        _selAnchor = -1;
        _selCaret = -1;
        Invalidate();
    }

    public void ScrollTo(float y, bool animate = false)
    {
        float target = Math.Clamp(y, 0f, Math.Max(0f, ContentHeight - ClientSize.Height + 40f));
        if (animate)
        {
            _scroll.Target = target;
            _scrollTimer.Start();
            return;
        }

        _scrollTimer.Stop();
        _scroll.Value = target;
        _scroll.Target = target;
        Invalidate();
        ScrollChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ScrollBy(float delta) => ScrollTo(_scroll.Value + delta, animate: MathF.Abs(delta) < 400f);

    public void ScrollToAnchor(string id, bool animate = true)
    {
        if (Renderer?.Layout is null)
        {
            return;
        }

        if (Renderer.Layout.Anchors.TryGetValue(id, out BlockLayout? block))
        {
            ScrollTo(block.Top - Padding.Top + 12f, animate: animate);
        }
    }

    public void ScrollToRatio(float ratio)
    {
        float max = Math.Max(0f, ContentHeight - ClientSize.Height);
        ScrollTo(max * Math.Clamp(ratio, 0f, 1f));
    }

    public void SetSearchHits(IReadOnlyList<RectangleF> hits, int current)
    {
        _searchHits = [.. hits];
        _searchCurrent = current;
        if (current >= 0 && current < hits.Count)
        {
            var hit = hits[current];
            float target = hit.Top - (ClientSize.Height * 0.4f);
            ScrollTo(target, animate: true);
        }

        Invalidate();
    }

    public void ClearSearch()
    {
        _searchHits = [];
        _searchCurrent = -1;
        Invalidate();
    }

    public void SelectRange(int anchor, int caret)
    {
        if (SelectionMap is not { } map)
        {
            return;
        }

        _selAnchor = Math.Clamp(anchor, 0, map.Length);
        _selCaret = Math.Clamp(caret, 0, map.Length);
        Invalidate();
    }

    public void SelectAll()
    {
        if (SelectionMap is not { Lines.Count: > 0 } map)
        {
            return;
        }

        _selAnchor = 0;
        _selCaret = map.Length;
        Invalidate();
    }

    public void ClearSelection()
    {
        if (_selAnchor < 0 && _selCaret < 0)
        {
            return;
        }

        _selAnchor = -1;
        _selCaret = -1;
        Invalidate();
    }

    public bool CopySelection()
    {
        string text = SelectedText;
        if (text.Length == 0)
        {
            return false;
        }

        try
        {
            Clipboard.SetText(text, TextDataFormat.UnicodeText);
            Toast?.Invoke(this, L.T("toast.copied"));
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Character offset under a point given in layout coordinates.</summary>
    public int HitTestText(PointF content)
    {
        if (SelectionMap is not { Lines.Count: > 0 } map)
        {
            return 0;
        }

        SelectableLine? line = map.NearestLine(content.Y);
        if (line is null)
        {
            return 0;
        }

        return line.Start + LocalCharOffset(line, content.X);
    }

    /// <summary>Rectangles in layout coordinates covering a character range (one per line).</summary>
    public IReadOnlyList<RectangleF> RectanglesForRange(int start, int end)
    {
        if (SelectionMap is not { } map)
        {
            return [];
        }

        start = Math.Clamp(start, 0, map.Length);
        end = Math.Clamp(end, 0, map.Length);
        if (end <= start)
        {
            return [];
        }

        var rects = new List<RectangleF>();
        foreach (SelectableLine line in map.Lines)
        {
            if (line.End <= start || line.Start >= end)
            {
                continue;
            }

            int from = Math.Clamp(start - line.Start, 0, line.Text.Length);
            int to = Math.Clamp(end - line.Start, 0, line.Text.Length);
            if (from == to)
            {
                continue;
            }

            float x1 = Math.Clamp(XAt(line, from), line.Left, line.Right);
            float x2 = Math.Clamp(XAt(line, to), line.Left, line.Right);
            if (to >= line.Text.Length && end > line.End)
            {
                x2 = MathF.Max(x2, line.Right);
            }

            if (x2 <= x1)
            {
                continue;
            }

            rects.Add(new RectangleF(x1, line.Top, x2 - x1, line.Height));
        }

        return rects;
    }

    /// <summary>Selection rectangles in layout coordinates, one per covered line.</summary>
    public IReadOnlyList<RectangleF> SelectionRectangles()
    {
        if (!HasSelection)
        {
            return [];
        }

        var (start, end) = SelectionRange;
        return RectanglesForRange(start, end);
    }

    /// <summary>Terms from two-column tables: hovering them shows the definition.</summary>
    public void SetGlossary(IReadOnlyDictionary<string, string> glossary)
    {
        _glossary = new Dictionary<string, string>(glossary, StringComparer.CurrentCultureIgnoreCase);
        _terms = [.. _glossary.Keys.OrderByDescending(k => k.Length)];
        _tipTerm = null;
        _tipText = null;
        Invalidate();
    }

    /// <summary>Diagnostics/test hook: definition of the glossary term under a content point.</summary>
    public string? ProbeGlossary(PointF content) =>
        Renderer?.Layout is null ? null : FindGlossaryAt(Renderer.Layout, content);

    public void RebindLayout()
    {
        if (Renderer?.Document is null)
        {
            OnLayoutChanged();
            return;
        }

        Renderer.EnsureLayout(ContentWidth);
        OnLayoutChanged();
    }

    protected override bool ProcessDialogKey(Keys keyData)
    {
        Keys key = keyData & Keys.KeyCode;
        if (key == Keys.Tab && Renderer?.Layout is { Links.Count: > 0 })
        {
            FocusNextLink((keyData & Keys.Shift) != 0 ? -1 : 1);
            return true;
        }

        return base.ProcessDialogKey(keyData);
    }

    protected override AccessibleObject CreateAccessibilityInstance() => new DocumentAccessibleObject(this);

    // --------------------------------------------------------------- painting
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using (var canvas = new SolidBrush(Colors.Canvas))
        {
            g.FillRectangle(canvas, ClientRectangle);
        }

        if (Renderer?.Layout is null || Renderer.Document is null)
        {
            PaintEmptyState(g);
            PaintScrollbar(g);
            return;
        }

        DocumentLayout layout = Renderer.Layout;
        float sheetTop = -_scroll.Value;
        float sheetHeight = MathF.Max(layout.Height, ClientSize.Height) + _scroll.Value;

        var sheet = new RectangleF(SheetLeft, sheetTop, SheetWidth, sheetHeight != 0 ? layout.Height : ClientSize.Height);

        if (ShowSheet)
        {
            PaintSheetShadow(g, sheet);
            using var surface = new SolidBrush(Colors.Surface);
            g.FillRectangle(surface, sheet);
            using var border = new Pen(Colors.Border, 1f);
            g.DrawRectangle(border, sheet.X, sheet.Y, sheet.Width, sheet.Height);
        }

        GraphicsState state = g.Save();
        var clip = new RectangleF(0, 0, ClientSize.Width, ClientSize.Height);
        g.SetClip(clip);

        // The scrolled offset is applied *inside* PaintContent, which is also where the
        // viewport culling happens. Translating here as well would make the culling look
        // at the wrong slice and leave everything below the first screen blank.
        g.TranslateTransform(sheet.Left + PaddingX, 0f);

        Renderer.PaintContent(g, _scroll.Value, _hoverLink, _hoverControl);

        if (FocusMode)
        {
            PaintFocusVeil(g);
        }

        // selection sits under the search highlights and shares their coordinate offset
        if (HasSelection)
        {
            g.TranslateTransform(0f, -_scroll.Value);
            using var selectionBrush = new SolidBrush(Color.FromArgb(90, Colors.Accent));
            foreach (RectangleF rect in SelectionRectangles())
            {
                g.FillRectangle(selectionBrush, rect);
            }

            g.TranslateTransform(0f, _scroll.Value);
        }

        // keyboard-focused link outline
        if (FocusedLink is { } focused)
        {
            g.TranslateTransform(0f, -_scroll.Value);
            using var focusPath = PaintContext.RoundedPath(focused.Bounds, 3f);
            using var focusPen = new Pen(Colors.Accent, MathF.Max(1.4f, 1.6f * DpiScale));
            g.DrawPath(focusPen, focusPath);
            g.TranslateTransform(0f, _scroll.Value);
        }

        // search highlights live in layout coordinates, so they need the same offset
        if (_searchHits.Count > 0)
        {
            g.TranslateTransform(0f, -_scroll.Value);
            for (int i = 0; i < _searchHits.Count; i++)
            {
                bool current = i == _searchCurrent;
                Color fill = current ? Color.FromArgb(150, Colors.Accent) : Color.FromArgb(70, Color.Goldenrod);
                using var brush = new SolidBrush(fill);
                RectangleF hit = _searchHits[i];
                g.FillRectangle(brush, hit);
                if (current)
                {
                    using var pen = new Pen(Colors.Accent, 1.4f);
                    g.DrawRectangle(pen, hit.X, hit.Y, hit.Width, hit.Height);
                }
            }

            g.TranslateTransform(0f, _scroll.Value);
        }

        g.Restore(state);

        if (_tipText is not null)
        {
            PaintTooltip(g);
        }

        PaintScrollbar(g);
    }

    // ----------------------------------------------------------------- input
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (ModifierKeys.HasFlag(Keys.Control))
        {
            ZoomRequested?.Invoke(this, e.Delta > 0 ? 1 : -1);
            return;
        }

        float delta = -e.Delta * 0.9f;
        _scroll.Target = Math.Clamp(_scroll.Target + delta, 0f, Math.Max(0f, ContentHeight - ClientSize.Height + 40f));
        _scrollTimer.Start();
        base.OnMouseWheel(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (_draggingScrollbar)
        {
            float trackHeight = ClientSize.Height - 12f;
            float thumbHeight = MathF.Max(40f, trackHeight * (ClientSize.Height / MathF.Max(1f, ContentHeight)));
            float ratio = Math.Clamp((e.Y - _dragOffset - 6f) / MathF.Max(1f, trackHeight - thumbHeight), 0f, 1f);
            ScrollTo(_scroll.Max * ratio);
            return;
        }

        if (Renderer?.Layout is null)
        {
            return;
        }

        if (_mouseSelecting)
        {
            if ((e.Button & MouseButtons.Left) != 0)
            {
                if (e.Y < 24)
                {
                    ScrollBy(-28f);
                }
                else if (e.Y > ClientSize.Height - 24)
                {
                    ScrollBy(28f);
                }

                PointF dragContent = new(e.X - SheetLeft - PaddingX, e.Y + _scroll.Value);
                int caret = HitTestText(dragContent);
                if (caret != _selCaret)
                {
                    _selCaret = caret;
                    Invalidate();
                }

                return;
            }

            _mouseSelecting = false;
        }

        PointF content = new(e.X - SheetLeft - PaddingX, e.Y + _scroll.Value);
        LinkRegion? link = Renderer.Layout.HitTestLink(content);
        string? hoverControl = null;

        if (link is null)
        {
            foreach (BlockLayout block in Renderer.Layout.Blocks)
            {
                if (block is not CodeVisual code || content.Y < code.Top || content.Y > code.Bottom)
                {
                    continue;
                }

                if (code.CopyButton.Contains(content.X, content.Y))
                {
                    hoverControl = "copy:" + code.AnchorId;
                    break;
                }

                if (code.Collapsible && code.CollapseButton.Contains(content.X, content.Y))
                {
                    hoverControl = "expand:" + code.AnchorId;
                    break;
                }
            }
        }

        string? hoverLink = link?.Target;
        if (hoverLink != _hoverLink || hoverControl != _hoverControl)
        {
            _hoverLink = hoverLink;
            _hoverControl = hoverControl;
            Invalidate();
        }

        // glossary tooltip (only when not over a link or a control)
        string? definition = link is null && hoverControl is null ? FindGlossaryAt(Renderer.Layout, content) : null;
        if (definition != _tipText)
        {
            _tipText = definition;
            _tipTerm = definition is null ? null : "term";
            _tipAt = e.Location;
            Invalidate();
        }
        else if (definition is not null)
        {
            _tipAt = e.Location;
        }

        Cursor = link is null ? (hoverControl is null ? Cursors.IBeam : Cursors.Hand) : Cursors.Hand;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();

        float contentHeight = ContentHeight;
        if (contentHeight > ClientSize.Height + 4 && e.X >= ClientSize.Width - 14)
        {
            _draggingScrollbar = true;
            float trackHeight = ClientSize.Height - 12f;
            float thumbHeight = MathF.Max(40f, trackHeight * (ClientSize.Height / MathF.Max(1f, contentHeight)));
            float progress = _scroll.Max <= 0 ? 0f : Math.Clamp(_scroll.Value / _scroll.Max, 0f, 1f);
            float thumbTop = 6f + ((trackHeight - thumbHeight) * progress);
            _dragOffset = e.Y >= thumbTop && e.Y <= thumbTop + thumbHeight ? e.Y - thumbTop : thumbHeight / 2f;
            if (e.Y < thumbTop || e.Y > thumbTop + thumbHeight)
            {
                float ratio = Math.Clamp((e.Y - _dragOffset - 6f) / MathF.Max(1f, trackHeight - thumbHeight), 0f, 1f);
                ScrollTo(_scroll.Max * ratio);
            }

            Invalidate();
            return;
        }

        if (Renderer?.Layout is null)
        {
            return;
        }

        PointF content = new(e.X - SheetLeft - PaddingX, e.Y + _scroll.Value);

        if (e.Button == MouseButtons.Right)
        {
            if (HasSelection)
            {
                var (start, end) = SelectionRange;
                int hit = HitTestText(content);
                if (hit < start || hit > end)
                {
                    ClearSelection();
                }
            }

            return;
        }

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        _pressedLink = Renderer.Layout.HitTestLink(content);
        int offset = HitTestText(content);

        if (e.Clicks >= 3)
        {
            SelectLineAt(offset);
            _pressedLink = null;
            _mouseSelecting = false;
            return;
        }

        if (e.Clicks == 2)
        {
            SelectWordAt(offset);
            _pressedLink = null;
            _mouseSelecting = false;
            return;
        }

        _selAnchor = offset;
        _selCaret = offset;
        _mouseSelecting = true;
        Capture = true;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);

        if (_draggingScrollbar)
        {
            _draggingScrollbar = false;
            Invalidate();
            return;
        }

        if (_mouseSelecting)
        {
            _mouseSelecting = false;
            Capture = false;
            if (HasSelection)
            {
                _pressedLink = null;
                Invalidate();
                return;
            }
        }

        if (Renderer?.Layout is null)
        {
            return;
        }

        PointF content = new(e.X - SheetLeft - PaddingX, e.Y + _scroll.Value);
        LinkRegion? link = Renderer.Layout.HitTestLink(content);

        if (link is not null && _pressedLink is not null && link.Target == _pressedLink.Target)
        {
            LinkActivated?.Invoke(this, link.Target);
            _pressedLink = null;
            return;
        }

        _pressedLink = null;

        foreach (BlockLayout block in Renderer.Layout.Blocks)
        {
            if (block is not CodeVisual code || content.Y < code.Top || content.Y > code.Bottom)
            {
                continue;
            }

            if (code.CopyButton.Contains(content.X, content.Y))
            {
                CopyCode(code);
                return;
            }

            if (code.Collapsible && code.CollapseButton.Contains(content.X, content.Y))
            {
                ToggleCode(code);
                return;
            }
        }

        // A plain click on the page (no link, no code copy) asks the host to sync the editor.
        PositionClicked?.Invoke(this, content.Y);
    }

    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) switch
    {
        Keys.Up or Keys.Down or Keys.Left or Keys.Right or Keys.PageUp or Keys.PageDown or Keys.Home or Keys.End or Keys.Space => true,
        _ => base.IsInputKey(keyData),
    };

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Control && e.KeyCode == Keys.C)
        {
            if (CopySelection())
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
            }

            return;
        }

        if (e.Control && e.KeyCode == Keys.A)
        {
            SelectAll();
            e.Handled = true;
            e.SuppressKeyPress = true;
            return;
        }

        if (e.KeyCode == Keys.Escape && HasSelection)
        {
            ClearSelection();
            e.Handled = true;
            return;
        }

        if (e.KeyCode == Keys.Enter && FocusedLink is not null)
        {
            ActivateFocusedLink();
            e.Handled = true;
            return;
        }

        if (e.Shift && e.KeyCode is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End)
        {
            ExtendSelection(e.KeyCode, e.Control);
            e.Handled = true;
            return;
        }

        switch (e.KeyCode)
        {
            case Keys.Down:
                ScrollBy(50f);
                e.Handled = true;
                break;
            case Keys.Up:
                ScrollBy(-50f);
                e.Handled = true;
                break;
            case Keys.PageDown:
            case Keys.Space:
                ScrollBy(ClientSize.Height * 0.9f);
                e.Handled = true;
                break;
            case Keys.PageUp:
                ScrollBy(-ClientSize.Height * 0.9f);
                e.Handled = true;
                break;
            case Keys.Home:
                ScrollTo(0f);
                e.Handled = true;
                break;
            case Keys.End:
                ScrollTo(ContentHeight);
                e.Handled = true;
                break;
        }

        base.OnKeyDown(e);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        RebindLayout();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        ClearTip();
        if (_hoverLink is not null || _hoverControl is not null)
        {
            _hoverLink = null;
            _hoverControl = null;
            Invalidate();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _scrollTimer.Dispose();
        }

        base.Dispose(disposing);
    }

    private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_' || c == '\'';

    private static int PreviousWordStart(string text, int offset)
    {
        int i = Math.Clamp(offset, 0, text.Length);
        while (i > 0 && char.IsWhiteSpace(text[i - 1]))
        {
            i--;
        }

        while (i > 0 && !char.IsWhiteSpace(text[i - 1]))
        {
            i--;
        }

        return i;
    }

    private static int NextWordEnd(string text, int offset)
    {
        int i = Math.Clamp(offset, 0, text.Length);
        while (i < text.Length && char.IsWhiteSpace(text[i]))
        {
            i++;
        }

        while (i < text.Length && !char.IsWhiteSpace(text[i]))
        {
            i++;
        }

        return i;
    }

    /// <summary>Veils the sheet above and below <see cref="FocusBlock"/> (focus mode).</summary>
    private void PaintFocusVeil(Graphics g)
    {
        if (Renderer?.Layout is not { } layout)
        {
            return;
        }

        float height = ClientSize.Height;
        float top = 0f;
        float bottom = height;
        if (layout.FindBlock(_scroll.Value + (height / 2f)) is { } focus)
        {
            top = MathF.Max(0f, focus.Top - _scroll.Value - (12f * DpiScale));
            bottom = MathF.Min(height, focus.Bottom - _scroll.Value + (12f * DpiScale));
        }

        GraphicsState state = g.Save();
        g.ResetTransform();
        using var veil = new SolidBrush(Color.FromArgb(150, Colors.Surface));
        if (top > 0f)
        {
            g.FillRectangle(veil, 0f, 0f, ClientSize.Width, top);
        }

        if (bottom < height)
        {
            g.FillRectangle(veil, 0f, bottom, ClientSize.Width, height - bottom);
        }

        g.Restore(state);
    }

    private int LocalCharOffset(SelectableLine line, float x)
    {
        if (line.Runs.Count == 0)
        {
            return 0;
        }

        FontBook? fonts = Renderer?.Fonts;
        foreach (SelectableRun sr in line.Runs)
        {
            if (x <= sr.X)
            {
                return sr.Start;
            }

            if (x < sr.End)
            {
                Run run = sr.Run;
                if (run.Math is not null || fonts is null || run.Text.Length == 0)
                {
                    return sr.Start + (x >= sr.X + (sr.Width / 2f) ? run.Text.Length : 0);
                }

                int lo = 0;
                int hi = run.Text.Length;
                while (lo < hi)
                {
                    int mid = (lo + hi + 1) / 2;
                    float width = fonts.Measure(run.Text[..mid], run.Style.Font);
                    if (sr.X + width <= x)
                    {
                        lo = mid;
                    }
                    else
                    {
                        hi = mid - 1;
                    }
                }

                return sr.Start + lo;
            }
        }

        return line.Text.Length;
    }

    private float XAt(SelectableLine line, int charIndex)
    {
        if (line.Runs.Count == 0)
        {
            return line.Left;
        }

        FontBook? fonts = Renderer?.Fonts;
        foreach (SelectableRun sr in line.Runs)
        {
            if (charIndex < sr.Start)
            {
                return sr.X;
            }

            if (charIndex <= sr.Start + sr.Run.Text.Length)
            {
                int inside = charIndex - sr.Start;
                if (inside <= 0)
                {
                    return sr.X;
                }

                if (inside >= sr.Run.Text.Length)
                {
                    return sr.End;
                }

                if (sr.Run.Math is not null || fonts is null)
                {
                    return sr.X + (sr.Width * inside / Math.Max(1, sr.Run.Text.Length));
                }

                return sr.X + fonts.Measure(sr.Run.Text[..inside], sr.Run.Style.Font);
            }
        }

        return line.Runs[^1].End;
    }

    private void SelectWordAt(int offset)
    {
        if (SelectionMap is not { } map || map.Length == 0)
        {
            return;
        }

        string text = map.Text;
        offset = Math.Clamp(offset, 0, text.Length - 1);
        int start = offset;
        int end = offset;
        if (IsWordChar(text[offset]))
        {
            while (start > 0 && IsWordChar(text[start - 1]))
            {
                start--;
            }

            end = offset + 1;
            while (end < text.Length && IsWordChar(text[end]))
            {
                end++;
            }
        }
        else
        {
            end = offset + 1;
        }

        _selAnchor = start;
        _selCaret = end;
        Invalidate();
    }

    private void SelectLineAt(int offset)
    {
        if (SelectionMap is not { Lines.Count: > 0 } map)
        {
            return;
        }

        int index = map.LineIndexAt(Math.Clamp(offset, 0, map.Length));
        SelectableLine line = map.Lines[index];
        _selAnchor = line.Start;
        _selCaret = line.End;
        Invalidate();
    }

    private void ExtendSelection(Keys key, bool ctrl)
    {
        if (SelectionMap is not { Lines.Count: > 0 } map)
        {
            return;
        }

        if (_selAnchor < 0)
        {
            _selAnchor = _selCaret < 0 ? 0 : _selCaret;
            _selCaret = _selAnchor;
        }

        string text = map.Text;
        int caret = Math.Clamp(_selCaret, 0, map.Length);
        int lineIndex = map.LineIndexAt(caret);
        SelectableLine line = map.Lines[lineIndex];

        switch (key)
        {
            case Keys.Left:
                caret = ctrl ? PreviousWordStart(text, caret) : Math.Max(0, caret - 1);
                break;
            case Keys.Right:
                caret = ctrl ? NextWordEnd(text, caret) : Math.Min(map.Length, caret + 1);
                break;
            case Keys.Home:
                caret = line.Start;
                break;
            case Keys.End:
                caret = line.End;
                break;
            case Keys.Up:
            case Keys.Down:
                {
                    int targetIndex = Math.Clamp(lineIndex + (key == Keys.Up ? -1 : 1), 0, map.Lines.Count - 1);
                    SelectableLine target = map.Lines[targetIndex];
                    float x = XAt(line, caret - line.Start);
                    caret = target.Start + LocalCharOffset(target, x);
                    break;
                }
        }

        _selCaret = Math.Clamp(caret, 0, map.Length);
        Invalidate();
    }

    private void OnContextMenuOpening(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_contextMenu is null)
        {
            return;
        }

        _contextMenu.Items.Clear();
        Point client = PointToClient(Cursor.Position);
        PointF content = new(client.X - SheetLeft - PaddingX, client.Y + _scroll.Value);
        LinkRegion? link = Renderer?.Layout?.HitTestLink(content);

        if (HasSelection)
        {
            var copy = new ToolStripMenuItem(L.T("ctx.copy"));
            copy.Click += (_, _) => CopySelection();
            _contextMenu.Items.Add(copy);
        }

        if (link is not null)
        {
            var copyLink = new ToolStripMenuItem(L.T("ctx.copyLink"));
            copyLink.Click += (_, _) => CopyLink(link.Target);
            _contextMenu.Items.Add(copyLink);
        }

        if (Renderer?.Layout?.FindBlock(content.Y) is CodeVisual code)
        {
            var copyCode = new ToolStripMenuItem(L.T("ctx.copyCode"));
            copyCode.Click += (_, _) => CopyCode(code);
            _contextMenu.Items.Add(copyCode);

            var copyNumbered = new ToolStripMenuItem(L.T("ctx.copyCodeNumbers"));
            copyNumbered.Click += (_, _) => CopyCodeWithNumbers(code);
            _contextMenu.Items.Add(copyNumbered);

            if (code.Collapsible)
            {
                var expand = new ToolStripMenuItem(L.T("ctx.expandCode"));
                expand.Click += (_, _) => ToggleCode(code);
                _contextMenu.Items.Add(expand);
            }
            else if (code.CanCollapse && Renderer?.Settings.CollapseCode == true)
            {
                var collapse = new ToolStripMenuItem(L.T("ctx.collapseCode"));
                collapse.Click += (_, _) => ToggleCode(code);
                _contextMenu.Items.Add(collapse);
            }
        }

        var selectAll = new ToolStripMenuItem(L.T("ctx.selectAll"));
        selectAll.Enabled = SelectionMap is { Lines.Count: > 0 };
        selectAll.Click += (_, _) => SelectAll();
        _contextMenu.Items.Add(selectAll);
        ThemeMenuRenderer.Apply(_contextMenu, Renderer?.Theme ?? ThemeCatalog.Light);
    }

    private void CopyLink(string target)
    {
        try
        {
            Clipboard.SetText(target, TextDataFormat.UnicodeText);
            Toast?.Invoke(this, L.T("toast.copiedLink"));
        }
        catch
        {
            // clipboard busy — ignore
        }
    }

    private void ClearTip()
    {
        if (_tipTerm is null && _tipText is null)
        {
            return;
        }

        _tipTerm = null;
        _tipText = null;
        Invalidate();
    }

    /// <summary>Finds a glossary term under the point (case-insensitive, multi-word aware).</summary>
    private string? FindGlossaryAt(DocumentLayout layout, PointF content)
    {
        if (_terms.Count == 0 || layout.FindBlock(content.Y) is not TextVisual text)
        {
            return null;
        }

        float y = text.Top;
        foreach (ShapedLine line in text.Lines)
        {
            if (content.Y < y || content.Y > y + line.Height)
            {
                y += line.Height;
                continue;
            }

            var builder = new System.Text.StringBuilder();
            var spans = new List<(int Start, int Length, Run Run)>(line.Runs.Count);
            foreach (Run run in line.Runs)
            {
                spans.Add((builder.Length, run.Text.Length, run));
                builder.Append(run.Text);
            }

            string lineText = builder.ToString();
            float localX = content.X - text.Left;

            foreach (string term in _terms)
            {
                int index = 0;
                while (index <= lineText.Length - term.Length)
                {
                    int found = lineText.IndexOf(term, index, StringComparison.CurrentCultureIgnoreCase);
                    if (found < 0)
                    {
                        break;
                    }

                    float x1 = XInLine(spans, found);
                    float x2 = XInLine(spans, found + term.Length);
                    if (localX >= x1 && localX <= x2)
                    {
                        return _glossary.TryGetValue(term, out string? definition) ? definition : null;
                    }

                    index = found + Math.Max(1, term.Length);
                }
            }

            return null;
        }

        return null;
    }

    private float XInLine(List<(int Start, int Length, Run Run)> spans, int charIndex)
    {
        foreach ((int start, int length, Run run) in spans)
        {
            if (charIndex <= start + length)
            {
                int inside = Math.Clamp(charIndex - start, 0, length);
                return run.X + (inside == 0 ? 0f : Renderer!.Fonts.Measure(run.Text[..inside], run.Style.Font));
            }
        }

        return spans.Count == 0 ? 0f : spans[^1].Run.X + spans[^1].Run.Width;
    }

    private void PaintSheetShadow(Graphics g, RectangleF sheet)
    {
        for (int i = 6; i >= 1; i--)
        {
            int alpha = (int)(Colors.Shadow.A * 0.16f / i);
            using var pen = new Pen(Color.FromArgb(Math.Max(2, alpha), Colors.Shadow), i * 1.2f);
            g.DrawRectangle(pen, sheet.X - i, sheet.Y - i, sheet.Width + (i * 2), sheet.Height + (i * 2));
        }
    }

    private void PaintEmptyState(Graphics g)
    {
        Theme theme = Renderer?.Theme ?? ThemeCatalog.Light;
        Font title = new(theme.SerifReading ? "Georgia" : "Segoe UI", 17f * theme.Scale, FontStyle.Bold);
        Font hint = new("Segoe UI", 10.5f * theme.Scale);
        try
        {
            string text = EmptyTitle ?? L.T("empty.title");
            string sub = EmptyHint ?? L.T("empty.hint");
            SizeF size = g.MeasureString(text, title, int.MaxValue, TextFormat.Typographic);
            SizeF size2 = g.MeasureString(sub, hint, int.MaxValue, TextFormat.Typographic);
            float cx = ClientSize.Width / 2f;
            float cy = (ClientSize.Height / 2f) - 30f;

            using (var brush = new SolidBrush(Color.FromArgb(26, Colors.Text)))
            {
                var docRect = new RectangleF(cx - 22f, cy - 92f, 44f, 54f);
                g.FillRoundRect(brush, docRect, 7f);
            }

            using (var brush = new SolidBrush(Colors.Text))
            using (var brush2 = new SolidBrush(Colors.TextMuted))
            {
                g.DrawString(text, title, brush, cx - (size.Width / 2f), cy);
                g.DrawString(sub, hint, brush2, cx - (size2.Width / 2f), cy + size.Height + 10f);
            }
        }
        finally
        {
            title.Dispose();
            hint.Dispose();
        }
    }

    private void PaintScrollbar(Graphics g)
    {
        float contentHeight = ContentHeight;
        if (contentHeight <= ClientSize.Height + 4 || _scroll.Max <= 0)
        {
            return;
        }

        const float width = 8f;
        float x = ClientSize.Width - width - 3f;
        float trackTop = 6f;
        float trackHeight = ClientSize.Height - 12f;
        float viewport = ClientSize.Height;
        float thumbHeight = MathF.Max(40f, trackHeight * (viewport / contentHeight));
        float progress = _scroll.Max <= 0 ? 0f : Math.Clamp(_scroll.Value / _scroll.Max, 0f, 1f);
        float thumbTop = trackTop + ((trackHeight - thumbHeight) * progress);

        Color color = _draggingScrollbar ? Colors.ScrollThumbHover : Colors.ScrollThumb;
        using var brush = new SolidBrush(Color.FromArgb(_draggingScrollbar ? 230 : 170, color));
        var rect = new RectangleF(x, thumbTop, width, thumbHeight);
        using GraphicsPath path = PaintContext.RoundedPath(rect, width / 2f);
        g.FillPath(brush, path);
    }

    private void CopyCode(CodeVisual code)
    {
        if (code.Source is not MdViewer.Core.Markdown.CodeBlock block)
        {
            return;
        }

        try
        {
            Clipboard.SetText(block.Text);
            Toast?.Invoke(this, L.T("toast.copiedCode"));
        }
        catch
        {
            // clipboard busy — ignore
        }
    }

    /// <summary>Copies the source with right-aligned 1-based line numbers in front of each line.</summary>
    private void CopyCodeWithNumbers(CodeVisual code)
    {
        if (code.Source is not MdViewer.Core.Markdown.CodeBlock block)
        {
            return;
        }

        try
        {
            Clipboard.SetText(NumberedCode(block.Text));
            Toast?.Invoke(this, L.T("toast.copiedCodeNumbers"));
        }
        catch
        {
            // clipboard busy — ignore
        }
    }

    private void ToggleCode(CodeVisual code)
    {
        if (Renderer is null || code.AnchorId is not { Length: > 0 } anchor)
        {
            return;
        }

        Renderer.ToggleCodeExpanded(anchor);
        RebindLayout();
        _hoverControl = null;
        Invalidate();
    }

    /// <summary>Floating definition card for a glossary term.</summary>
    private void PaintTooltip(Graphics g)
    {
        if (_tipText is null || Renderer is null)
        {
            return;
        }

        float scale = Renderer.Theme.Scale * DpiScale;
        Font font = Renderer.Fonts.UiFont(11.4f * Renderer.Theme.Scale);
        float padX = 12f * scale;
        float padY = 9f * scale;
        float maxWidth = 300f * scale;

        var lines = new List<string>();
        foreach (string paragraph in _tipText.Split('\n'))
        {
            string current = string.Empty;
            foreach (string word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string candidate = current.Length == 0 ? word : current + " " + word;
                if (Renderer.Fonts.Measure(candidate, font) <= maxWidth - (padX * 2f) || current.Length == 0)
                {
                    current = candidate;
                    continue;
                }

                lines.Add(current);
                current = word;
            }

            lines.Add(current);
        }

        if (lines.Count == 0)
        {
            return;
        }

        float lineHeight = Renderer.Fonts.Metrics(font).LineSpacing;
        float width = lines.Max(l => Renderer.Fonts.Measure(l, font)) + (padX * 2f);
        float height = (lines.Count * lineHeight) + (padY * 2f);
        float x = _tipAt.X + (16f * scale);
        float y = _tipAt.Y + (22f * scale);

        if (x + width > ClientSize.Width - 8f)
        {
            x = ClientSize.Width - width - 8f;
        }

        if (y + height > ClientSize.Height - 8f)
        {
            y = _tipAt.Y - height - (12f * scale);
        }

        x = MathF.Max(8f, x);
        y = MathF.Max(8f, y);

        var rect = new RectangleF(x, y, width, height);
        using (var shadow = new SolidBrush(Color.FromArgb(30, Colors.Text)))
        using (var shadowPath = PaintContext.RoundedPath(new RectangleF(rect.X + 2f, rect.Y + 3f, rect.Width, rect.Height), 8f * scale))
        {
            g.FillPath(shadow, shadowPath);
        }

        using (var path = PaintContext.RoundedPath(rect, 8f * scale))
        {
            using var fill = new SolidBrush(Colors.Elevated);
            g.FillPath(fill, path);
            using var pen = new Pen(Colors.BorderStrong, MathF.Max(1f, scale));
            g.DrawPath(pen, path);
        }

        float textY = rect.Top + padY;
        using var textBrush = new SolidBrush(Colors.Text);
        foreach (string line in lines)
        {
            g.DrawString(line, font, textBrush, rect.Left + padX, textY);
            textY += lineHeight;
        }
    }

    private void AnimateScroll()
    {
        float distance = _scroll.Target - _scroll.Value;
        if (MathF.Abs(distance) < 1.2f)
        {
            _scroll.Value = _scroll.Target;
            _scrollTimer.Stop();
        }
        else
        {
            _scroll.Value += distance * 0.32f;
        }

        Invalidate();
        ScrollChanged?.Invoke(this, EventArgs.Empty);
    }

    private sealed class DocumentAccessibleObject(DocumentView owner) : AccessibleObject
    {
        public override AccessibleRole Role => AccessibleRole.Document;

        public override string Name => L.T("a11y.document");

        public override string Value => owner.SelectionMap?.Text ?? string.Empty;

        public override string Description => L.T("a11y.document.hint");

        public override AccessibleStates State => AccessibleStates.ReadOnly | AccessibleStates.Focusable | AccessibleStates.Selectable;
    }

    private sealed class ScrollState
    {
        public float Value;
        public float Target;
        public float Max;
    }
}

internal static class GraphicsExtensions
{
    public static void FillRoundRect(this Graphics g, Brush brush, RectangleF rect, float radius)
    {
        using GraphicsPath path = PaintContext.RoundedPath(rect, radius);
        g.FillPath(brush, path);
    }
}
