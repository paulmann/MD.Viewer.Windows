using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using MdViewer.App.Controls;
using MdViewer.Core.Formats;
using MdViewer.Core.Markdown;
using MdViewer.Core.Text;
using MdViewer.Render;
using MdViewer.Render.Layout;
using MdViewer.Render.Text;
using MdViewer.Render.Theming;

namespace MdViewer.App;

/// <summary>One open document and its per-view state.</summary>
public sealed class Session
{
    public int Id { get; init; }

    public string? Path { get; set; }

    public string Text { get; set; } = string.Empty;

    public bool Dirty { get; set; }

    /// <summary>Explicit user permission to load external http/https images in this document.</summary>
    public bool AllowExternalImages { get; set; }

    public TextEncodingKind Encoding { get; set; } = TextEncodingKind.Utf8;

    /// <summary>Code-page name when <see cref="Encoding"/> is <see cref="TextEncodingKind.Other"/>.</summary>
    public string? EncodingName { get; set; }

    public string EncodingLabel => TextFile.DisplayName(Encoding, EncodingName);

    public MarkdownDocument? Document { get; set; }

    public DocumentStatistics? Statistics { get; set; }

    public DocumentStatistics? LiveStatistics { get; set; }

    public float ScrollY { get; set; }

    public int Caret { get; set; }

    public string? PendingAnchor { get; set; }

    public bool Missing { get; set; }

    /// <summary>A document opened from http/https is always read-only on disk (Save goes to Save As).</summary>
    public bool IsWeb => DocumentSource.IsWebUrl(Path);

    public string Title => Path is null ? L.T("tabs.new") : DocumentSource.DisplayName(Path);

    public string Subtitle => Path is null ? string.Empty : DocumentSource.Location(Path);
}

public sealed partial class MainForm : Form
{
    private const int BackgroundLayoutThreshold = 200_000;

    private const int NavigationBackgroundThreshold = 8_000;
    private readonly AppSettings _settings;
    private readonly List<Session> _sessions = [];
    private readonly MarkdownRenderer _renderer;
    private readonly System.Windows.Forms.Timer _previewTimer;
    private readonly System.Windows.Forms.Timer _toastTimer;
    private readonly System.Windows.Forms.Timer _statsTimer;
    private readonly System.Windows.Forms.Timer _watchTimer;
    private readonly NavigationHistory _history = new();
    private readonly Dictionary<ToolButton, ToolTip> _buttonTips = [];
    private readonly string? _profileOverride;
    private readonly AutosaveStore _autosave = new();
    private readonly System.Windows.Forms.Timer _autosaveTimer;

    private readonly Panel _toolbar;

    private readonly ToolButton _btnOutline;
    private readonly ToolButton _btnOpen;
    private readonly ToolButton _btnSave;
    private readonly ToolButton _btnCopyMd;
    private readonly ToolButton _btnCopyHtml;
    private readonly ToolButton _btnSearch;
    private readonly ToolButton _btnZoomOut;
    private readonly ToolButton _btnZoomIn;
    private readonly ToolButton _btnWidth;
    private readonly ToolButton _btnTheme;
    private readonly ToolButton _btnMore;
    private readonly ModeSwitcher _modes;
    private readonly TabStrip _tabs;
    private readonly OutlinePanel _outline;
    private readonly DocumentView _view;
    private readonly MarkdownEditor _editor;
    private readonly FindBar _find;
    private readonly ExternalImagesBar _externalImages;
    private readonly StatusBarView _status;
    private int _nextSessionId;
    private bool _navigatingHistory;
    private Session? _pendingReload;
    private KeyMap _keyMap;
    private bool _autosaveRestored;

    private Session? _active;
    private Theme _theme;
    private ThemeMode _themeMode;
    private ViewMode _mode;
    private bool _outlineVisible;
    private bool _previewVisible;
    private float _toolbarTitleLeft;
    private float _toolbarTitleRight;
    private string? _toast;
    private FileSystemWatcher? _watcher;
    private bool _suppressEditorEvents;
    private bool _uiReady;
    private SearchOptions _searchOptions = SearchOptions.Default;
    private List<RectangleF> _renderedHits = [];
    private int _renderedHitIndex;
    private ReplaceDialog? _replaceDialog;
    private bool _syncingFromView;
    private CancellationTokenSource? _layoutCts;
    private int _layoutRevision;
    private int _navigationParseRevision;
    private CancellationTokenSource? _navigationCts;
    private MarkdownRenderer? _backgroundRenderer;

    // Runtime mirror of the persisted preferences: command-line switches change these
    // for the session only, while user gestures write through to _settings.
    private bool _serif;
    private bool _lineNumbers;
    private bool _wrapCode;
    private bool _collapseCode;
    private bool _numbering;
    private float _readingFontSize;
    private float _readingLineHeight;
    private string _readingFont;
    private string _paletteJson;
    private bool _focusMode;

    /// <summary>Rendered width: <c>full</c>, <c>75</c> or <c>50</c> (percent of the free pane).</summary>
    private string _widthMode;

    public MainForm(AppSettings settings, LaunchOptions? launch = null)
    {
        LaunchOptions options = launch ?? new LaunchOptions();
        _settings = settings;
        L.Use(options.Language ?? settings.Language);

        _serif = options.Serif ?? settings.Serif;
        _lineNumbers = options.LineNumbers ?? settings.LineNumbers;
        _wrapCode = options.WrapCode ?? settings.WrapCode;
        _collapseCode = options.CollapseCode ?? settings.CollapseCode;
        _numbering = options.Numbering ?? settings.Numbering;
        _readingFontSize = options.ReadingFontSize ?? settings.ReadingFontSize;
        _readingLineHeight = options.ReadingLineHeight ?? settings.ReadingLineHeight;
        _readingFont = options.ReadingFont ?? settings.ReadingFont;
        _paletteJson = options.PaletteJson ?? settings.PaletteJson;
        _profileOverride = options.Profile;
        _focusMode = options.FocusMode ?? settings.FocusMode;

        _themeMode = options.Theme ?? ParseTheme(settings.Theme);
        float zoom = options.Zoom ?? settings.Zoom;
        _theme = BuildTheme(_themeMode, zoom, _serif);

        // Files open in the rendered view unless the user asked to remember the last mode
        // (or passed --mode). The saved mode is still kept for the case it is enabled.
        _mode = options.Mode ?? (settings.RememberMode ? ParseMode(settings.Mode) : ViewMode.Rendered);
        _outlineVisible = options.ToggleOutline ?? settings.Outline;
        _previewVisible = settings.EditorPreview;
        _widthMode = NormalizeWidthMode(settings.WidthMode);

        _renderer = new MarkdownRenderer(_theme, DeviceDpi / 96f)
        {
            Settings = new RenderSettings
            {
                NumberHeadings = _numbering,
                CodeLineNumbers = _lineNumbers,
                WrapCode = _wrapCode,
                CollapseCode = _collapseCode,
                UnderlineLinks = false,
            },
        };
        _renderer.SetReadingFont(_readingFont);

        Text = L.T("app.title");
        MinimumSize = new Size(760, 460);
        StartPosition = FormStartPosition.Manual;
        Icon = AppIcon.Create();
        KeyPreview = true;
        AllowDrop = true;

        _toolbar = new Panel { Dock = DockStyle.None, Height = 52 };
        _toolbar.Paint += PaintToolbar;

        _btnOutline = NewButton(IconKind.Outline, L.T("menu.outline"), () => ToggleOutline());
        _btnOpen = NewButton(IconKind.Folder, L.T("menu.open"), OpenFileDialog);
        _btnSave = NewButton(IconKind.Save, L.T("menu.save"), () => SaveActive(false));
        _btnCopyMd = NewButton(IconKind.CopyMarkdown, L.T("menu.copyMarkdown.tip"), () => CopyAsMarkdown());
        _btnCopyHtml = NewButton(IconKind.CopyHtml, L.T("menu.copyHtml.tip"), () => CopyHtml());
        _btnSearch = NewButton(IconKind.Search, L.T("find.placeholder"), () => ShowFind());
        _btnZoomOut = NewButton(IconKind.Minus, L.T("menu.zoomOut"), () => SetZoom(_theme.Scale - 0.1f));
        _btnZoomIn = NewButton(IconKind.Plus, L.T("menu.zoomIn"), () => SetZoom(_theme.Scale + 0.1f));
        _btnWidth = NewButton(IconKind.Width, L.T("menu.width.tip"), CycleWidth);
        _btnWidth.Label = WidthLabel(_widthMode);
        _btnTheme = NewButton(IconKind.Auto, L.T("menu.theme.tip"), ToggleTheme);
        _btnMore = NewButton(IconKind.More, L.T("menu.file"), ShowMenu);

        // The button answers the right mouse button as well: that is how people try to open it.
        _btnMore.MouseUp += (_, e) =>
        {
            if (e.Button == MouseButtons.Right)
            {
                ShowMenu();
            }
        };

        _modes = new ModeSwitcher
        {
            Items = [L.T("mode.render"), L.T("mode.source"), L.T("mode.editor")],
            SelectedIndex = (int)_mode,
        };
        _modes.SelectedIndexChanged += (_, _) => SetMode((ViewMode)_modes.SelectedIndex);
        _toolbar.Controls.Add(_modes);

        _tabs = new TabStrip { Visible = false };
        _tabs.TabSelected += (_, index) => ActivateSession(index);
        _tabs.TabClosed += (_, index) => CloseSession(index);
        _tabs.TabDragStarted += (_, index) => StartTabDrag(index);
        _tabs.TabDropReceived = HandleTabDrop;

        _outline = new OutlinePanel { Visible = _outlineVisible };
        _outline.AnchorActivated += (_, id) => NavigateToAnchor(id);

        _view = new DocumentView { Renderer = _renderer, Dock = DockStyle.None };

        // --width pins an explicit column; otherwise the toolbar decides between 100/75/50 %.
        _view.ReadingWidthOverride = options.ReadingWidth ?? (settings.ColumnWidth > 0f ? settings.ColumnWidth : null);
        _view.WidthFraction = WidthFraction(_widthMode);
        _view.FocusMode = _focusMode;
        _view.LinkActivated += (_, url) => HandleLink(url);
        _view.ScrollChanged += (_, _) => OnViewScrolled();
        _view.ZoomRequested += (_, direction) => SetZoom(_theme.Scale + (direction * 0.1f), fromWheel: true);
        _view.Toast += (_, message) => Toast(message);
        _view.PositionClicked += (_, contentY) => OnViewPositionClicked(contentY);

        _editor = new MarkdownEditor { Dock = DockStyle.None, ShowLineNumbers = _lineNumbers };
        _editor.CaretMoved += (_, _) =>
        {
            UpdateStatus();
            SyncPreviewToEditor();
        };
        _editor.ViewportChanged += (_, _) => SyncPreviewViewport();
        _editor.TextChangedByUser += (_, _) => OnEditorChanged();
        _editor.ZoomRequested += (_, direction) => SetZoom(_theme.Scale + (direction * 0.1f), fromWheel: true);
        _editor.ImagePasteRequested += (_, image) => SaveEditorImage(image);
        _editor.FilesDropped += (_, files) => InsertEditorFiles(files);
        _editor.SymbolPaletteRequested += (_, _) => ShowSymbolPalette();
        _editor.TableEditorRequested += (_, _) => ShowTableEditor();
        _editor.ComplexObjectActivated += (_, e) => ShowComplexObjectEditor(e.Object);

        _find = new FindBar { Visible = false };
        _find.QueryChanged += (_, query) => RunSearch(query);
        _find.Navigate += (_, direction) => NavigateSearch(direction);
        _find.CloseRequested += (_, _) => HideFind();

        _externalImages = new ExternalImagesBar { Visible = false };
        _externalImages.AllowRequested += (_, _) => AllowExternalImagesForActiveDocument();

        _status = new StatusBarView { Dock = DockStyle.None };

        _keyMap = KeyMap.FromJson(settings.KeyBindingsJson);
        _autosaveTimer = new System.Windows.Forms.Timer { Interval = Math.Clamp(settings.AutosaveSeconds, 5, 300) * 1000 };
        _autosaveTimer.Tick += (_, _) => AutosaveNow();
        _autosaveTimer.Start();

        _previewTimer = new System.Windows.Forms.Timer { Interval = 220 };
        _previewTimer.Tick += (_, _) =>
        {
            _previewTimer.Stop();
            RefreshPreview();
        };

        _toastTimer = new System.Windows.Forms.Timer { Interval = 2200 };
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            _toast = null;
            UpdateStatus();
        };

        _statsTimer = new System.Windows.Forms.Timer { Interval = 220 };
        _statsTimer.Tick += (_, _) =>
        {
            _statsTimer.Stop();
            if (_active is not null)
            {
                _active.LiveStatistics = DocumentStatistics.FromText(_active.Text, _active.Document);
                UpdateStatus();
            }
        };

        _watchTimer = new System.Windows.Forms.Timer { Interval = 180 };
        _watchTimer.Tick += (_, _) =>
        {
            _watchTimer.Stop();
            Session? target = _pendingReload;
            _pendingReload = null;
            if (target is not null && _sessions.Contains(target))
            {
                ReloadSession(target, forced: null, showToast: ReferenceEquals(target, _active));
            }
        };

        _status.LeftClicked += (_, _) => CopyFilePath();

        Controls.AddRange([_toolbar, _tabs, _externalImages, _outline, _view, _editor, _find, _status]);

        _uiReady = true;
        ApplyTheme();
        RestoreWindow();

        DragEnter += OnDragEnter;
        DragDrop += OnDragDrop;
        FormClosing += OnFormClosing;
    }

    public KeyMap KeyMap => _keyMap;

    public bool AutosaveRestored => _autosaveRestored;

    public int AutosaveIntervalSeconds => Math.Max(0, _autosaveTimer.Interval / 1000);

    public AutosaveStore Autosave => _autosave;

    public MarkdownEditor Editor => _editor;

    public int SessionCount => _sessions.Count;

    public string? ActivePath => _active?.Path;

    public string ActiveEncoding => _active?.EncodingLabel ?? string.Empty;

    public string ActiveText => _active?.Text ?? string.Empty;

    public MarkdownDocument? ActiveDocument => _active?.Document;

    public string? LastToast => _toast;

    /// <summary>Live tab pills (development / tests).</summary>
    public int TabCount => _tabs.Tabs.Count;

    public bool TabsVisible => _tabs.Visible;

    /// <summary>True when the layout gives the tab strip room (two or more documents).</summary>
    public bool TabsRequested => _sessions.Count > 1;

    /// <summary>Content width the rendered view is laying out for, in device pixels.</summary>
    public float MeasuredWidth => _view.MeasuredContentWidth;

    // --------------------------------------------------- editor ↔ preview sync
    private bool SplitPreviewActive => _mode == ViewMode.Editor && _previewVisible && _active is not null;

    /// <summary>Test hook: saves the active document through the normal Ctrl+S path.</summary>
    public bool SaveActiveDocument() => SaveActive(false);

    /// <summary>Test hook: reloads the active document with a forced encoding (menu action).</summary>
    public void ReloadActiveAs(TextEncodingKind kind) => ReloadWithEncoding(kind);

    // -------------------------------------------------------------- sessions
    public void OpenFile(string path, ViewMode? mode = null, string? anchor = null, int? line = null)
    {
        if (!DocumentSource.TryNormalize(path, out string address, out string? invalid))
        {
            MessageBox.Show(this, string.Format(L.T("error.open"), path, invalid ?? L.T("error.badSource")), L.T("app.title"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Session? existing = FindSession(address);
        if (existing is not null)
        {
            ActivateSession(_sessions.IndexOf(existing));
            if (anchor is not null)
            {
                NavigateToAnchor(anchor, record: false);
            }

            if (line is int lineNumber)
            {
                GoToLine(lineNumber, record: false);
            }

            RecordNavigation(new NavEntry(existing.Id, anchor, line));
            return;
        }

        var session = new Session { Id = ++_nextSessionId, Path = address };
        bool remote = DocumentSource.IsRemote(address);
        Cursor? previousCursor = null;
        if (remote)
        {
            previousCursor = Cursor;
            Cursor = Cursors.WaitCursor;
        }

        try
        {
            if (DocumentSource.IsWebUrl(address))
            {
                WebFetchResult fetched = WebFetch.Fetch(address, WebFetch.MaxDocumentBytes);
                string finalAddress = DocumentSource.NormalizeWebUri(fetched.FinalUri);
                if (!string.Equals(finalAddress, address, StringComparison.OrdinalIgnoreCase))
                {
                    Session? redirected = FindSession(finalAddress);
                    if (redirected is not null)
                    {
                        ActivateSession(_sessions.IndexOf(redirected));
                        if (anchor is not null)
                        {
                            NavigateToAnchor(anchor, record: false);
                        }

                        if (line is int lineNumber)
                        {
                            GoToLine(lineNumber, record: false);
                        }

                        RecordNavigation(new NavEntry(redirected.Id, anchor, line));
                        return;
                    }

                    session.Path = finalAddress;
                    address = finalAddress;
                }

                if (FileGuard.LooksBinary(fetched.Bytes.AsSpan(0, Math.Min(4096, fetched.Bytes.Length))))
                {
                    if (!ConfirmBinary(address))
                    {
                        return;
                    }
                }

                TextFileContent content = TextFile.Decode(fetched.Bytes, fetched.Charset);
                session.Text = InputFormats.Convert(content.Text, session.Path);
                session.Encoding = content.Encoding;
                session.EncodingName = content.EncodingName;
            }
            else
            {
                string fullPath = address;
                long length = new FileInfo(fullPath).Length;
                if (!FileGuard.CanOpen(fullPath, length))
                {
                    MessageBox.Show(
                        this,
                        L.T("error.tooLarge"),
                        L.T("app.title"),
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                if (FileGuard.LooksBinary(FileGuard.ReadHead(fullPath)) && !ConfirmBinary(fullPath))
                {
                    return;
                }

                TextFileContent content = TextFile.Read(fullPath);
                session.Text = InputFormats.Convert(content.Text, session.Path);
                session.Encoding = content.Encoding;
                session.EncodingName = content.EncodingName;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, string.Format(L.T("error.open"), address, ex.Message), L.T("app.title"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        finally
        {
            if (previousCursor is not null)
            {
                Cursor = previousCursor;
            }
        }

        RestoreAutosave(session);
        session.Document = Parse(session.Text, address);
        UpdateStatistics(session);
        UpdateCompletionContext();
        session.PendingAnchor = anchor;
        _sessions.Add(session);
        _settings.AddRecent(address);
        ActivateSession(_sessions.Count - 1);

        if (mode is ViewMode requested)
        {
            ViewMode previous = _mode;
            SetMode(requested);
            if (previous != requested && anchor is { Length: > 0 })
            {
                NavigateToAnchor(anchor, record: false);
            }
        }

        if (line is int target)
        {
            GoToLine(target, record: false);
        }

        RecordNavigation(new NavEntry(session.Id, anchor, line));
    }

    public void OpenUntitled(string? initialText = null, string? suggestedName = null)
    {
        var session = new Session { Id = ++_nextSessionId, Path = null, Text = initialText ?? string.Empty };
        session.Document = Parse(session.Text, null);
        UpdateStatistics(session);
        _sessions.Add(session);
        ActivateSession(_sessions.Count - 1);
        RecordNavigation(new NavEntry(session.Id));
    }

    /// <summary>W06: stores the active document draft (editor text or the session text when dirty).</summary>
    public bool AutosaveNow()
    {
        Session? active = _active;
        if (active is null || string.IsNullOrEmpty(active.Path))
        {
            return false;
        }

        string text = _mode == ViewMode.Editor ? _editor.Text : active.Text;
        bool changed = active.Dirty || !string.Equals(text, active.Text, StringComparison.Ordinal);
        if (text.Length == 0 || !changed)
        {
            return false;
        }

        if (!_autosave.Save(active.Path, text))
        {
            return false;
        }

        Toast(L.T("autosave.saved"));
        return true;
    }

    // -------------------------------------------------------- dragged tabs

    /// <summary>
    /// The user pulled a tab away. Dropping it on another MD Viewer window makes it a tab
    /// there (that window returns Move and this one lets it go); dropping it on any other
    /// place — the desktop, another monitor — opens a new window exactly where it landed.
    /// </summary>
    public void StartTabDrag(int index)
    {
        if (index < 0 || index >= _sessions.Count)
        {
            return;
        }

        Session session = _sessions[index];
        if (session.Path is null)
        {
            Toast(L.T("tabdrag.untitled"));
            return;
        }

        DragDropEffects effect = _tabs.DoDragDrop(TabDrag.Create(session.Path, Handle.ToInt64()), DragDropEffects.Move);
        if (effect == DragDropEffects.Move)
        {
            RemoveSessionQuietly(session);
            return;
        }

        if (effect != DragDropEffects.None)
        {
            return;
        }

        // Dropped outside every MD Viewer window: the document gets its own window there.
        if (session.Dirty && !SaveSession(session))
        {
            Toast(string.Format(L.T("tabdrag.failed"), session.Title));
            return;
        }

        if (DetachToNewWindow(session, Cursor.Position))
        {
            RemoveSessionQuietly(session);
        }
    }

    /// <summary>A dropped tab: Move means this window takes it and the source closes its copy.</summary>
    public DragDropEffects HandleTabDrop(string path, long sourceHandle)
    {
        if (!DocumentSource.TryNormalize(path, out string fullPath, out _))
        {
            return DragDropEffects.None;
        }

        // Every tab drop requires a live window handle owned by this process: a payload with
        // handle 0 (or a foreign process handle) must not make the window open a chosen path.
        if (!TabDrag.IsOwnWindow(sourceHandle))
        {
            return DragDropEffects.None;
        }

        bool fromThisWindow = sourceHandle == Handle.ToInt64();
        bool alreadyOpen = FindSession(fullPath) is not null;
        DragDropEffects effect = TabDrag.Decide(fromThisWindow, alreadyOpen);

        if (effect is DragDropEffects.Move or DragDropEffects.Link)
        {
            OpenFile(fullPath);
        }

        return effect;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutChrome();
    }

    private static void UpdateStatistics(Session session)
    {
        session.Statistics = session.Document is null ? null : DocumentStatistics.FromDocument(session.Document);
        session.LiveStatistics = null;
    }

    private static DocumentStatistics EffectiveStats(Session session) =>
        session.LiveStatistics
        ?? session.Statistics
        ?? (session.Document is null ? DocumentStatistics.FromText(session.Text) : DocumentStatistics.FromDocument(session.Document));

    private static string SanitizeFileName(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c, '-');
        }

        return string.IsNullOrWhiteSpace(name) ? "image" : name;
    }

    // ------------------------------------------------------------------- UI
    private ToolButton NewButton(IconKind icon, string tooltip, Action action)
    {
        var button = new ToolButton { Icon = icon, ToolTipText = tooltip, Size = new Size(34, 34) };
        button.Click += (_, _) => action();
        var tip = new ToolTip();
        tip.SetToolTip(button, tooltip);
        _buttonTips[button] = tip;
        _toolbar.Controls.Add(button);
        return button;
    }

    private void PaintToolbar(object? sender, PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Palette colors = _theme.Colors;
        using (var brush = new SolidBrush(colors.Surface))
        {
            g.FillRectangle(brush, _toolbar.ClientRectangle);
        }

        using (var pen = new Pen(colors.Border, 1f))
        {
            g.DrawLine(pen, 0, _toolbar.Height - 1, _toolbar.Width, _toolbar.Height - 1);
        }

        if (_active is null)
        {
            return;
        }

        float maxWidth = _toolbarTitleRight - _toolbarTitleLeft;
        if (maxWidth < 40f)
        {
            // A narrow window gives the buttons and the mode switcher priority: the
            // document name is still in the window caption, so the title is omitted
            // instead of being painted underneath them.
            return;
        }

        Font nameFont = _renderer.Fonts.UiFont(13f * _theme.Scale, FontStyle.Bold);
        Font pathFont = _renderer.Fonts.UiFont(10.8f * _theme.Scale);
        float x = _toolbarTitleLeft;
        string title = _active.Title + (_active.Dirty ? " •" : string.Empty);
        using (var titleBrush = new SolidBrush(colors.Text))
        using (var pathBrush = new SolidBrush(colors.TextFaint))
        {
            g.DrawString(FitToolbarText(title, nameFont, maxWidth), nameFont, titleBrush, x, (_toolbar.Height / 2f) - 17f);
            string subtitle = _active.Subtitle;
            if (subtitle.Length > 0)
            {
                g.DrawString(FitToolbarText(subtitle, pathFont, maxWidth), pathFont, pathBrush, x, (_toolbar.Height / 2f) + 3f);
            }
        }
    }

    private string FitToolbarText(string text, Font font, float maxWidth)
    {
        if (string.IsNullOrEmpty(text) || maxWidth <= 0f)
        {
            return string.Empty;
        }

        if (_renderer.Fonts.Measure(text, font) <= maxWidth)
        {
            return text;
        }

        string trimmed = text;
        while (trimmed.Length > 1 && _renderer.Fonts.Measure(trimmed + "…", font) > maxWidth)
        {
            trimmed = trimmed[..^1];
        }

        return trimmed + "…";
    }

    private void LayoutChrome()
    {
        if (!_uiReady || WindowState == FormWindowState.Minimized)
        {
            return;
        }

        float dpi = DeviceDpi / 96f;
        int toolbarHeight = (int)(52 * dpi);
        int tabsHeight = _tabs.Visible ? (int)(36 * dpi) : 0;
        bool showExternalBar = ShouldShowExternalImagesBar();
        if (_externalImages.Visible != showExternalBar)
        {
            _externalImages.Visible = showExternalBar;
        }

        int externalHeight = showExternalBar ? (int)(38 * dpi) : 0;
        int statusHeight = (int)(28 * dpi);
        int outlineWidth = _outlineVisible ? (int)(262 * dpi) : 0;

        _toolbar.SetBounds(0, 0, ClientSize.Width, toolbarHeight);
        _tabs.SetBounds(0, toolbarHeight, ClientSize.Width, tabsHeight);
        _externalImages.SetBounds(0, toolbarHeight + tabsHeight, ClientSize.Width, externalHeight);
        _status.SetBounds(0, ClientSize.Height - statusHeight, ClientSize.Width, statusHeight);

        int bodyTop = toolbarHeight + tabsHeight + externalHeight;
        int bodyHeight = Math.Max(40, ClientSize.Height - bodyTop - statusHeight);

        _outline.SetBounds(0, bodyTop, outlineWidth, bodyHeight);

        int contentLeft = outlineWidth;
        int contentWidth = Math.Max(120, ClientSize.Width - outlineWidth);

        bool split = _mode == ViewMode.Editor && _previewVisible;
        if (split)
        {
            int half = contentWidth / 2;
            _editor.SetBounds(contentLeft, bodyTop, half - 1, bodyHeight);
            _view.SetBounds(contentLeft + half, bodyTop, contentWidth - half, bodyHeight);
            _view.Visible = true;
            _editor.Visible = true;
        }
        else
        {
            _view.SetBounds(contentLeft, bodyTop, contentWidth, bodyHeight);
            _editor.SetBounds(contentLeft, bodyTop, contentWidth, bodyHeight);
            _view.Visible = _mode == ViewMode.Rendered;
            _editor.Visible = _mode != ViewMode.Rendered;
        }

        int findWidth = (int)(420 * dpi);
        _find.SetBounds(contentLeft + contentWidth - findWidth - (int)(24 * dpi), bodyTop + (int)(16 * dpi), findWidth, (int)(40 * dpi));
        _find.BringToFront();

        LayoutToolbar(dpi);
    }

    private void LayoutToolbar(float dpi)
    {
        int y = (int)(9 * dpi);
        int x = (int)(10 * dpi);
        int gap = (int)(2 * dpi);

        void Place(ToolButton button)
        {
            button.Size = new Size((int)(34 * dpi), (int)(34 * dpi));
            button.Location = new Point(x, y);
            x += button.Width + gap;
        }

        // The File menu button sits in the far-left corner: its main menu opens under it and
        // second/third-level menus unfold to the right, staying on the same monitor.
        Place(_btnMore);
        Place(_btnOutline);
        Place(_btnOpen);
        Place(_btnSave);
        Place(_btnCopyMd);
        Place(_btnCopyHtml);
        int leftEnd = x - gap;
        int leftBoundary = x + (int)(8 * dpi);

        Size modesSize = _modes.GetPreferredSize(Size.Empty);
        _modes.Bounds = new Rectangle(0, 0, modesSize.Width + (int)(6 * dpi), (int)(34 * dpi));

        int right = ClientSize.Width - (int)(10 * dpi);
        void PlaceRight(ToolButton button, Size? explicitSize = null)
        {
            Size size = explicitSize ?? new Size((int)(34 * dpi), (int)(34 * dpi));
            button.Size = size;
            right -= size.Width;
            button.Location = new Point(right, y);
            right -= gap;
        }

        PlaceRight(_btnTheme);
        PlaceRight(_btnZoomIn);
        PlaceRight(_btnZoomOut);

        // The width switch sits next to the magnifier and carries its own percentage label.
        Size widthSize = _btnWidth.GetPreferredSize(Size.Empty);
        PlaceRight(_btnWidth, new Size(Math.Max((int)(34 * dpi), widthSize.Width), (int)(34 * dpi)));

        PlaceRight(_btnSearch);

        int rightBoundary = right - (int)(8 * dpi);
        int centerX = (_toolbar.Width - _modes.Width) / 2;
        int titleMinimum = (int)(120 * dpi);
        int modesLeft;

        if (centerX >= leftBoundary
            && centerX + _modes.Width <= rightBoundary
            && centerX - leftBoundary >= titleMinimum + (int)(12 * dpi))
        {
            // Centered switcher with room for the document title on its left.
            modesLeft = centerX;
            _toolbarTitleLeft = leftBoundary;
            _toolbarTitleRight = modesLeft - (int)(8 * dpi);
        }
        else
        {
            // Tight window: keep the switcher right after the buttons and let the title
            // use whatever room is left before the right-hand group.
            modesLeft = leftBoundary;
            if (modesLeft + _modes.Width > rightBoundary)
            {
                modesLeft = Math.Max(leftBoundary, rightBoundary - _modes.Width);
            }

            _toolbarTitleLeft = modesLeft + _modes.Width + (int)(8 * dpi);
            _toolbarTitleRight = rightBoundary;
        }

        _modes.Location = new Point(modesLeft, (int)(9 * dpi));
    }

    private Session? FindSession(string address) =>
        _sessions.FirstOrDefault(s => string.Equals(s.Path, address, StringComparison.OrdinalIgnoreCase));

    private bool ConfirmBinary(string address)
    {
        DialogResult binary = MessageBox.Show(
            this,
            L.T("dialog.binary"),
            L.T("app.title"),
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);
        return binary == DialogResult.Yes;
    }

    private void RestoreAutosave(Session session)
    {
        if (session.Path is not { Length: > 0 } path)
        {
            return;
        }

        if (_autosave.TryLoad(path, out string draft)
            && draft.Length > 0
            && !string.Equals(draft, session.Text, StringComparison.Ordinal))
        {
            session.Text = draft;
            session.Dirty = true;
            _autosaveRestored = true;
            Toast(L.T("autosave.restored"));
        }
    }

    private MarkdownOptions ParseOptions()
    {
        MarkdownOptions profile = MarkdownProfiles.For(_profileOverride ?? _settings.MarkdownProfile);
        bool legacy = profile.Profile is MarkdownProfiles.Full or MarkdownProfiles.Obsidian;
        return profile.With(
            doubleLineBreaks: legacy ? _settings.LineBreaks : profile.DoubleLineBreaks,
            smartPunctuation: legacy ? _settings.SmartPunctuation : profile.SmartPunctuation,
            headingNumbering: _numbering);
    }

    private MarkdownDocument Parse(string text, string? path) =>
        new MarkdownParser().Parse(text, ParseOptions(), path);

    private void ActivateSession(int index)
    {
        if (index < 0 || index >= _sessions.Count)
        {
            return;
        }

        if (_active is not null)
        {
            _active.ScrollY = _view.ScrollY;
            if (_mode != ViewMode.Rendered)
            {
                _active.Caret = _editor.CaretIndex;
            }
        }

        _active = _sessions[index];
        UpdateCompletionContext();
        _tabs.SelectedIndex = index;
        _tabs.Invalidate();

        _renderer.Images.AllowRemoteImages = _active.AllowExternalImages;
        if (_externalImages.Visible != ShouldShowExternalImagesBar())
        {
            _externalImages.Visible = ShouldShowExternalImagesBar();
        }

        _renderer.SetDocument(_active.Document);
        _view.RebindLayout();
        _view.ScrollTo(_active.ScrollY, animate: false);

        _suppressEditorEvents = true;
        _editor.Text = _active.Text;
        _editor.Dirty = _active.Dirty;
        _editor.IsReadOnly = _mode == ViewMode.Source;
        _editor.GoToOffset(_active.Caret);
        _suppressEditorEvents = false;

        _outline.SetDocument(_active.Document);
        _outline.SetHeader(_active.Title, Stats(_active));
        SyncGlossary();

        UpdateTitle();
        UpdateTabs();
        UpdateModeVisibility();
        UpdateExternalImagesBar();
        UpdateStatus();

        if (_active.PendingAnchor is { Length: > 0 } anchor)
        {
            _active.PendingAnchor = null;
            NavigateToAnchor(anchor, record: false);
        }

        WatchFile();
        HideFind();
    }

    private void SyncGlossary() => _view.SetGlossary(_active?.Document?.Glossary ?? new Dictionary<string, string>());

    private string Stats(Session session)
    {
        DocumentStatistics stats = EffectiveStats(session);
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        return string.Format(culture, L.T("status.words"), stats.Words)
            + " · "
            + string.Format(culture, L.T("status.chars"), stats.Characters)
            + " · "
            + string.Format(culture, L.T("status.reading"), stats.ReadingMinutes);
    }

    private void UpdateTabs()
    {
        _tabs.Tabs.Clear();
        foreach (Session session in _sessions)
        {
            _tabs.Tabs.Add(new TabItem { Title = session.Title, Dirty = session.Dirty, Path = session.Path });
        }

        bool show = _sessions.Count > 1;
        if (_tabs.Visible != show)
        {
            _tabs.Visible = show;
            LayoutChrome();
        }

        _tabs.Invalidate();
    }

    private void UpdateTitle()
    {
        if (_active is null)
        {
            Text = L.T("app.title");
            return;
        }

        Text = _active.Title + (_active.Dirty ? " •" : string.Empty) + " — " + L.T("app.title");
    }

    private void UpdateModeVisibility()
    {
        bool rendered = _mode == ViewMode.Rendered;
        bool split = _mode == ViewMode.Editor && _previewVisible;

        _view.Visible = rendered || split;
        _editor.Visible = !rendered;
        _editor.IsReadOnly = _mode == ViewMode.Source;
        _modes.SelectedIndex = (int)_mode;
        _btnOutline.Active = _outlineVisible;
        LayoutChrome();

        if (rendered)
        {
            _view.Focus();
            _view.RebindLayout();
        }
        else
        {
            _editor.Focus();
        }
    }

    // --------------------------------------------------------------- editing
    private void OnEditorChanged()
    {
        if (_suppressEditorEvents || _active is null)
        {
            return;
        }

        _active.Text = _editor.Text;
        if (!_active.Dirty)
        {
            _active.Dirty = true;
            UpdateTitle();
            UpdateTabs();
        }

        UpdateStatus();
        _statsTimer.Stop();
        _statsTimer.Start();

        if (_mode == ViewMode.Editor && _previewVisible)
        {
            _previewTimer.Stop();
            _previewTimer.Start();
        }
    }

    /// <summary>Stores a pasted image next to the document and inserts its Markdown link.</summary>
    private void SaveEditorImage(Image image)
    {
        try
        {
            string? dir = _active?.Path is { Length: > 0 } path && !DocumentSource.IsWebUrl(path)
                ? Path.GetDirectoryName(path)
                : null;
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            {
                Toast(L.T("editor.noFolder"));
                return;
            }

            string baseName = SanitizeFileName(Path.GetFileNameWithoutExtension(_active!.Path ?? "image"));
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture);
            string name = $"{baseName}-image-{stamp}.png";
            string full = Path.Combine(dir, name);
            int suffix = 2;
            while (File.Exists(full))
            {
                name = $"{baseName}-image-{stamp}-{suffix++}.png";
                full = Path.Combine(dir, name);
            }

            image.Save(full, System.Drawing.Imaging.ImageFormat.Png);
            _editor.InsertText($"![]({name})");
            Toast(string.Format(L.T("editor.imageSaved"), name));
        }
        catch (Exception ex)
        {
            Toast(ex.Message);
        }
        finally
        {
            image.Dispose();
        }
    }

    /// <summary>Inserts links to files dropped onto the editor, relative to the document.</summary>
    private void InsertEditorFiles(string[] files)
    {
        if (files.Length == 0)
        {
            return;
        }

        string? dir = _active?.Path is { Length: > 0 } path && !DocumentSource.IsWebUrl(path)
            ? Path.GetDirectoryName(path)
            : null;
        var sb = new StringBuilder();
        foreach (string file in files)
        {
            string reference = file;
            if (!string.IsNullOrEmpty(dir))
            {
                try
                {
                    reference = Path.GetRelativePath(dir, file);
                }
                catch
                {
                    reference = file;
                }
            }

            reference = reference.Replace('\\', '/');
            string extension = Path.GetExtension(file).ToLowerInvariant();
            bool image = extension is ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" or ".bmp";
            string label = Path.GetFileNameWithoutExtension(file);
            if (sb.Length > 0)
            {
                sb.Append('\n');
            }

            sb.Append(image ? $"![{label}]({reference})" : $"[{label}]({reference})");
        }

        _editor.InsertText(sb.ToString());
    }

    private void ShowSymbolPalette()
    {
        if (_active is null || _mode != ViewMode.Editor)
        {
            return;
        }

        int caret = _editor.CaretIndex;
        using var dialog = new SymbolPaletteDialog(_theme);
        if (dialog.ShowDialog(this) == DialogResult.OK && dialog.InsertedText is { Length: > 0 } text)
        {
            _editor.Focus();
            _editor.GoToOffset(caret);
            _editor.InsertText(text);
        }
    }

    private void ShowTableEditor()
    {
        if (_active is null || _mode != ViewMode.Editor)
        {
            return;
        }

        var span = _editor.TableAtCaret();
        MarkdownTableModel model = span?.Model ?? MarkdownTableModel.Create(3, 2);
        using var dialog = new TableEditorDialog(_theme, model);
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        _editor.Focus();
        if (span is { } existing)
        {
            _editor.ReplaceRange(existing.Start, existing.Length, dialog.Result.ToMarkdown());
        }
        else
        {
            _editor.InsertText("\n" + dialog.Result.ToMarkdown() + "\n");
        }
    }

    /// <summary>Opens the structured editor for a link, image or badge double-clicked in the source.</summary>
    private void ShowComplexObjectEditor(InlineObject obj)
    {
        if (_active is null)
        {
            return;
        }

        string before = _editor.Text;
        if (obj.Start < 0 || obj.Length < 0 || obj.Start + obj.Length > before.Length)
        {
            return;
        }

        string original = before.Substring(obj.Start, obj.Length);

        using var dialog = new ComplexObjectDialog(_theme, obj, _active.Path, ParseOptions());
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        string replacement = obj.ApplyContinuationPrefixes(dialog.ResultMarkdown);
        string current = _editor.Text;
        if (obj.Start < 0 || obj.Length < 0 || obj.Start + obj.Length > current.Length
            || !string.Equals(original, current.Substring(obj.Start, obj.Length), StringComparison.Ordinal))
        {
            Toast(L.T("object.stale"));
            return;
        }

        if (string.Equals(original, replacement, StringComparison.Ordinal))
        {
            return;
        }

        _editor.Focus();
        _editor.ReplaceObject(obj.Start, obj.Length, replacement);
    }

    private void StartBackgroundPreview(Session session)
    {
        CancelQuietly(_layoutCts);
        var cts = new CancellationTokenSource();
        _layoutCts = cts;
        int sessionId = session.Id;
        SynchronizationContext? uiContext = SynchronizationContext.Current;
        int revision = ++_layoutRevision;
        string text = session.Text;
        string? path = session.Path;
        MarkdownOptions options = ParseOptions();
        Theme theme = _theme;
        RenderSettings settings = _renderer.Settings;
        float dpi = _renderer.Fonts.DpiScale;
        float width = MathF.Max(120f, _view.MeasuredContentWidth);
        bool allowRemote = session.AllowExternalImages;
        session.LiveStatistics = null;

        Task.Run(
            () =>
            {
                try
                {
                    if (cts.IsCancellationRequested)
                    {
                        return;
                    }

                    MarkdownDocument document = new MarkdownParser().Parse(text, options, path);
                    BackgroundLayoutResult result = BackgroundLayout.Compute(document, theme, settings, width, dpi, allowRemote, cts.Token);
                    if (cts.IsCancellationRequested)
                    {
                        result.Dispose();
                        return;
                    }

                    bool posted = false;
                    try
                    {
                        BeginInvoke(() =>
                        {
                            if (IsDisposed || revision != _layoutRevision || _active is null || _active.Id != sessionId)
                            {
                                result.Dispose();
                                return;
                            }

                            _active.Document = result.Document;
                            UpdateStatistics(_active);
                            _renderer.Images.AllowRemoteImages = _active.AllowExternalImages;
                            _renderer.AdoptLayout(result.Document, result.Layout, width);
                            MarkdownRenderer? previousBackground = _backgroundRenderer;
                            _backgroundRenderer = result.Renderer;
                            _view.RebindLayout();
                            if (!ReferenceEquals(previousBackground, _backgroundRenderer))
                            {
                                previousBackground?.Dispose();
                            }

                            _outline.SetDocument(_active.Document);
                            _outline.SetHeader(_active.Title, Stats(_active));
                            SyncGlossary();
                            UpdateStatus();
                        });
                        posted = true;
                    }
                    finally
                    {
                        if (!posted)
                        {
                            result.Dispose();
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                }
                catch (Exception ex)
                {
                    if (!IsDisposed)
                    {
                        BeginInvoke(() => Toast(ex.Message));
                    }
                }
                finally
                {
                    DisposeCts(cts, uiContext);
                }
            },
            cts.Token);
    }

    private void RefreshPreview()
    {
        if (_active is null)
        {
            return;
        }

        if (_active.Text.Length > BackgroundLayoutThreshold)
        {
            Toast(L.T("toast.layouting"));
            StartBackgroundPreview(_active);
            return;
        }

        CancelQuietly(_layoutCts);
        _layoutRevision++;
        float scroll = _view.ScrollY;
        _active.Document = Parse(_active.Text, _active.Path);
        UpdateStatistics(_active);
        _renderer.Images.AllowRemoteImages = _active.AllowExternalImages;
        _renderer.SetDocument(_active.Document);
        UpdateExternalImagesBar();
        _view.RebindLayout();
        if (_mode == ViewMode.Editor && _previewVisible)
        {
            SyncPreviewToEditor();
        }
        else
        {
            _view.ScrollTo(scroll, animate: false);
        }

        _outline.SetDocument(_active.Document);
        _outline.SetHeader(_active.Title, Stats(_active));
        SyncGlossary();
        UpdateStatus();
    }

    private void SyncPreviewToEditor() => SyncPreviewToEditor(force: false);

    private void SyncPreviewToEditor(bool force)
    {
        if (_syncingFromView || (!force && _navigatingHistory) || !SplitPreviewActive || _renderer.Layout is not { } layout)
        {
            return;
        }

        float y = SourceLineMap.TopForLine(layout, _editor.CaretLine, _editor.LineCount);
        _view.ScrollTo(MathF.Max(0f, y - (_view.ClientSize.Height * 0.2f)), animate: false);
    }

    private void SyncPreviewViewport()
    {
        if (_syncingFromView || _navigatingHistory || !SplitPreviewActive || _renderer.Layout is not { } layout)
        {
            return;
        }

        float y = SourceLineMap.TopForLine(layout, _editor.FirstVisibleLine, _editor.LineCount);
        _view.ScrollTo(MathF.Max(0f, y - 24f), animate: false);
    }

    private void OnViewPositionClicked(float contentY)
    {
        if (_syncingFromView || !SplitPreviewActive || _renderer.Layout is not { } layout)
        {
            return;
        }

        int line = SourceLineMap.LineForY(layout, contentY, _editor.LineCount);
        _syncingFromView = true;
        try
        {
            _editor.ScrollToLine(line);
        }
        finally
        {
            _syncingFromView = false;
        }
    }

    private bool SaveActive(bool saveAs)
    {
        if (_active is null)
        {
            return false;
        }

        string? path = _active.Path;
        if (saveAs || path is null || DocumentSource.IsWebUrl(path) || InputFormats.IsConvertedFormat(path))
        {
            using var dialog = new SaveFileDialog
            {
                Title = L.T("dialog.saveAs"),
                Filter = "Markdown (*.md)|*.md|" + L.T("dialog.allFiles") + " (*.*)|*.*",
                FileName = path is null ? "untitled.md" : DocumentSource.DisplayName(path),
                DefaultExt = "md",
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return false;
            }

            path = dialog.FileName;
        }

        try
        {
            TextFile.Save(path, _editor.Text, _active.Encoding, _active.EncodingName);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, string.Format(L.T("error.save"), path, ex.Message), L.T("app.title"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        _active.Path = path;
        _active.Text = _editor.Text;
        _active.Dirty = false;
        _active.Document = Parse(_active.Text, path);
        UpdateStatistics(_active);
        _renderer.SetDocument(_active.Document);
        _view.RebindLayout();
        _settings.AddRecent(path);
        _editor.Dirty = false;
        UpdateTitle();
        UpdateTabs();
        UpdateStatus();
        _outline.SetDocument(_active.Document);
        _outline.SetHeader(_active.Title, Stats(_active));
        WatchFile();
        Toast(string.Format(System.Globalization.CultureInfo.CurrentCulture, L.T("export.done"), Path.GetFileName(path)));
        return true;
    }

    private void CloseSession(int index)
    {
        if (index < 0 || index >= _sessions.Count)
        {
            return;
        }

        Session session = _sessions[index];
        if (session.Dirty)
        {
            DialogResult result = MessageBox.Show(
                this,
                string.Format(L.T("dialog.unsaved"), session.Title),
                L.T("app.title"),
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);

            if (result == DialogResult.Cancel)
            {
                return;
            }

            if (result == DialogResult.Yes && !SaveActive(false))
            {
                return;
            }
        }

        _sessions.RemoveAt(index);

        if (_sessions.Count == 0)
        {
            _active = null;
            _renderer.Images.AllowRemoteImages = false;
            _externalImages.Visible = false;
            _renderer.SetDocument(null);
            _view.RebindLayout();
            _outline.SetDocument(null);
            _editor.Text = string.Empty;
            UpdateTitle();
            UpdateTabs();
            LayoutChrome();
            UpdateStatus();
            return;
        }

        ActivateSession(Math.Min(index, _sessions.Count - 1));
        UpdateTabs();
    }

    private void RemoveSessionQuietly(Session session)
    {
        int index = _sessions.IndexOf(session);
        if (index < 0)
        {
            return;
        }

        _sessions.RemoveAt(index);
        if (_sessions.Count == 0)
        {
            _active = null;
            _renderer.Images.AllowRemoteImages = false;
            _externalImages.Visible = false;
            _renderer.SetDocument(null);
            _view.RebindLayout();
            _outline.SetDocument(null);
            _editor.Text = string.Empty;
            UpdateTitle();
            UpdateTabs();
            LayoutChrome();
            UpdateStatus();
            return;
        }

        ActivateSession(Math.Min(index, _sessions.Count - 1));
        UpdateTabs();
    }

    private bool SaveSession(Session session)
    {
        int previous = _active is null ? -1 : _sessions.IndexOf(_active);
        ActivateSession(_sessions.IndexOf(session));
        bool saved = SaveActive(false);
        if (previous >= 0)
        {
            ActivateSession(previous);
        }

        return saved;
    }

    private bool DetachToNewWindow(Session session, Point screenPoint)
    {
        if (session.Path is null)
        {
            return false;
        }

        (string host, string? assembly) = SelfLauncher();
        if (host.Length == 0)
        {
            return false;
        }

        try
        {
            Process.Start(BuildStartInfo(host, assembly, session.Path, screenPoint));
            return true;
        }
        catch (Exception ex)
        {
            Toast(ex.Message);
            return false;
        }
    }

    /// <summary>The host that can start another window: the shipped exe, or dotnet + our dll.</summary>
    public static (string Host, string? Assembly) SelfLauncher()
    {
        string? path = Environment.ProcessPath;
        if (string.IsNullOrEmpty(path))
        {
            return (string.Empty, null);
        }

        bool isDotnet = string.Equals(Path.GetFileNameWithoutExtension(path), "dotnet", StringComparison.OrdinalIgnoreCase);
        if (!isDotnet)
        {
            return (path, null);
        }

        // Only the development host needs the assembly path; the shipped exe is single-file
        // and its location is deliberately empty (IL3000 is expected here).
#pragma warning disable IL3000
        return (path, typeof(MainForm).Assembly.Location);
#pragma warning restore IL3000
    }

    public static ProcessStartInfo BuildStartInfo(string host, string? assembly, string path, Point position)
    {
        var start = new ProcessStartInfo(host) { UseShellExecute = true };
        if (!string.IsNullOrEmpty(assembly))
        {
            start.ArgumentList.Add(assembly);
        }

        start.ArgumentList.Add(path);
        start.ArgumentList.Add("--position");
        start.ArgumentList.Add($"{position.X},{position.Y}");
        if (AppSettings.Portable)
        {
            start.ArgumentList.Add("--portable");
        }

        return start;
    }

    // ----------------------------------------------------------------- modes
    public void SetMode(ViewMode mode, bool persist = true)
    {
        if (_mode == mode)
        {
            return;
        }

        if (_active is not null)
        {
            _active.ScrollY = _view.ScrollY;
            _active.Caret = _editor.CaretIndex;
        }

        _mode = mode;
        if (persist)
        {
            _settings.Mode = mode.ToString().ToLowerInvariant();
        }

        if (mode == ViewMode.Rendered && _active is not null)
        {
            _active.Document = Parse(_active.Text, _active.Path);
            UpdateStatistics(_active);
            _renderer.SetDocument(_active.Document);
            _view.RebindLayout();
            _outline.SetDocument(_active.Document);
            SyncGlossary();
        }

        _suppressEditorEvents = true;
        _editor.Text = _active?.Text ?? string.Empty;
        _suppressEditorEvents = false;

        UpdateModeVisibility();
        UpdateStatus();
        HideFind();
    }

    /// <summary>
    /// Width switch next to the magnifier: 100 % of the free pane → 75 % → 50 % → 100 %.
    /// 100 % is measured after the outline sidebar, so a 2560-pixel screen really is used.
    /// </summary>
    public void CycleWidth() => SetWidthMode(NextWidthMode(_widthMode), persist: true);

    /// <summary>
    ///
    /// </summary>
    /// <param name="persist">True for the toolbar gesture and the settings dialog.</param>
    public void SetWidthMode(string mode, bool persist)
    {
        _widthMode = NormalizeWidthMode(mode);
        if (persist)
        {
            _settings.WidthMode = _widthMode;
        }

        _view.WidthFraction = WidthFraction(_widthMode);
        _view.RebindLayout();
        UpdateWidthButton();
        LayoutToolbar(DeviceDpi / 96f);
        UpdateStatus();
    }

    private void UpdateWidthButton()
    {
        _btnWidth.Label = WidthLabel(_widthMode);
        _btnWidth.ToolTipText = L.T("menu.width.tip");
        _btnWidth.Active = _widthMode != "full";
        _btnWidth.Invalidate();
    }

    public string CurrentWidthMode => _widthMode;

    public bool ExternalImagesPromptVisible => ShouldShowExternalImagesBar();

    public bool ActiveAllowsExternalImages => _active?.AllowExternalImages ?? false;

    public bool ActiveUsesExternalImages =>
        _active?.Document is { } document && DocumentImages.HasExternalImages(document, _active.Path);

    public bool CanGoBack => _history.CanGoBack && _active is not null;

    public bool CanGoForward => _history.CanGoForward && _active is not null;

    public ThemeMode CurrentThemeMode => _themeMode;

    /// <summary>The palette currently painted (what the user sees, not the stored mode).</summary>
    public Theme Theme => _theme;

    public ViewMode CurrentMode => _mode;

    /// <summary>Test hook: the File-menu button's rectangle in client pixels.</summary>
    public Rectangle MenuButtonBounds => _btnMore.Bounds;

    /// <summary>Start info for the "open in a new window" preference (also used by tests).</summary>
    public static ProcessStartInfo NewWindowStart(string exe, string path)
    {
        var start = new ProcessStartInfo(exe) { UseShellExecute = true };
        start.ArgumentList.Add(path);
        if (AppSettings.Portable)
        {
            start.ArgumentList.Add("--portable");
        }

        return start;
    }

    /// <summary>
    /// Flips the actual appearance instead of walking Auto → Light → Dark. With Windows in dark
    /// mode "Auto" looks exactly like "Dark", so a three-step cycle made the first click look dead.
    /// "Follow Windows" stays one click away in the View menu.
    /// </summary>
    public void ToggleTheme()
    {
        _themeMode = _theme.IsDark ? ThemeMode.Light : ThemeMode.Dark;
        ApplyTheme(persist: true);
    }

    /// <summary>Explicit consent: load external images in the active document until it is closed.</summary>
    public void AllowExternalImagesForActiveDocument()
    {
        if (_active is null)
        {
            return;
        }

        _active.AllowExternalImages = true;
        _renderer.Images.AllowRemoteImages = true;
        _renderer.Invalidate();
        UpdateExternalImagesBar();
        _view.RebindLayout();
        UpdateStatus();
    }

    /// <summary>
    /// Where the File menu is anchored, in <b>screen</b> coordinates. A dropdown is placed
    /// from its own coordinates, so a client-relative point sends it to the wrong monitor
    /// on a multi-display desktop.
    /// </summary>
    public Point MenuAnchor() => _btnMore.PointToScreen(new Point(0, _btnMore.Height));

    /// <summary>Development: opens the File menu, reports both rectangles in screen coordinates.</summary>
    public (Rectangle Button, Rectangle Menu) ShowMenuAndDescribe()
    {
        ContextMenuStrip menu = ShowFileMenu();
        Rectangle bounds = menu.Bounds;
        menu.Close();
        return (_btnMore.RectangleToScreen(_btnMore.ClientRectangle), bounds);
    }

    /// <summary>F8: cached numbers; edited text is parsed once when the dialog opens.</summary>
    public DocumentStatistics CurrentStatistics()
    {
        if (_active is null)
        {
            return DocumentStatistics.FromText(string.Empty);
        }

        if (_active.LiveStatistics is null)
        {
            if (_active.Statistics is not null)
            {
                return _active.Statistics;
            }

            if (_active.Document is not null)
            {
                _active.Statistics = DocumentStatistics.FromDocument(_active.Document);
                return _active.Statistics;
            }
        }

        MarkdownDocument parsed = Parse(_active.Text, _active.Path);
        DocumentStatistics stats = DocumentStatistics.FromDocument(parsed);
        _active.Statistics = stats;
        _active.LiveStatistics = null;
        return stats;
    }

    public bool GoBack()
    {
        if (_active is null)
        {
            return false;
        }

        _history.UpdateCurrent(CurrentEntry());
        while (_history.TryBack(out NavEntry? entry))
        {
            if (entry is not null && ApplyHistoryEntry(entry))
            {
                return true;
            }
        }

        return false;
    }

    public bool GoForward()
    {
        if (_active is null)
        {
            return false;
        }

        _history.UpdateCurrent(CurrentEntry());
        while (_history.TryForward(out NavEntry? entry))
        {
            if (entry is not null && ApplyHistoryEntry(entry))
            {
                return true;
            }
        }

        return false;
    }

    public void Export(string format)
    {
        if (_active is null)
        {
            return;
        }

        if (_active.Document is null)
        {
            _active.Document = Parse(_active.Text, _active.Path);
        }

        if (format is "html" or "text")
        {
            bool html = format == "html";
            using var dialog = new SaveFileDialog
            {
                Title = html ? L.T("dialog.exportHtml") : L.T("dialog.exportText"),
                Filter = html ? "HTML (*.html)|*.html" : "Text (*.txt)|*.txt",
                FileName = Path.GetFileNameWithoutExtension(_active.Title) + (html ? ".html" : ".txt"),
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                if (html)
                {
                    File.WriteAllText(dialog.FileName, RenderedHtmlExporter.ToHtml(_active.Document, null, RenderedHtmlExporter.DefaultWidth, RenderedHtmlExporter.DefaultScale, _active.AllowExternalImages));
                }
                else
                {
                    File.WriteAllText(dialog.FileName, PlainTextExporter.ToText(_active.Document));
                }

                Toast(string.Format(L.T("export.done"), Path.GetFileName(dialog.FileName)));
            }
            catch (Exception ex)
            {
                Toast(string.Format(L.T("export.failed"), ex.Message));
            }

            return;
        }

        if (format == "png")
        {
            using var dialog = new SaveFileDialog
            {
                Title = L.T("dialog.exportPng"),
                Filter = "PNG (*.png)|*.png",
                FileName = Path.GetFileNameWithoutExtension(_active.Title) + ".png",
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                ExportPng(dialog.FileName);
                Toast(string.Format(L.T("export.done"), Path.GetFileName(dialog.FileName)));
            }
            catch (Exception ex)
            {
                Toast(string.Format(L.T("export.failed"), ex.Message));
            }

            return;
        }

        if (format == "pdf")
        {
            bool allowRemoteImages = AllowExternalImagesForOutput();
            using var dialog = new SaveFileDialog
            {
                Title = L.T("dialog.exportPdf"),
                Filter = "PDF (*.pdf)|*.pdf",
                FileName = Path.GetFileNameWithoutExtension(_active.Title) + ".pdf",
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                File.WriteAllBytes(dialog.FileName, PdfExporter.ToPdf(_active.Document, allowRemoteImages));
                Toast(string.Format(L.T("export.done"), Path.GetFileName(dialog.FileName)));
            }
            catch (Exception ex)
            {
                Toast(string.Format(L.T("export.failed"), ex.Message));
            }

            return;
        }

        if (format is "epub" or "svg")
        {
            bool epub = format == "epub";
            bool allowRemoteImages = AllowExternalImagesForOutput();
            using var dialog = new SaveFileDialog
            {
                Title = epub ? L.T("dialog.exportEpub") : L.T("dialog.exportSvg"),
                Filter = epub ? "EPUB (*.epub)|*.epub" : "SVG (*.svg)|*.svg",
                FileName = Path.GetFileNameWithoutExtension(_active.Title) + (epub ? ".epub" : ".svg"),
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                if (epub)
                {
                    File.WriteAllBytes(dialog.FileName, EpubExporter.ToEpub(_active.Document, allowRemoteImages));
                }
                else
                {
                    File.WriteAllText(dialog.FileName, SvgExporter.ToSvg(_active.Document, 900f, 1f, allowRemoteImages));
                }

                Toast(string.Format(L.T("export.done"), Path.GetFileName(dialog.FileName)));
            }
            catch (Exception ex)
            {
                Toast(string.Format(L.T("export.failed"), ex.Message));
            }
        }
    }

    /// <summary>
    /// Consent gate for print and GUI PDF export (MDV-010): the output renderer
    /// follows the per-document <see cref="Session.AllowExternalImages"/> flag and,
    /// when external images are blocked, surfaces the consent bar and a notice.
    /// </summary>
    public bool AllowExternalImagesForOutput()
    {
        if (_active is null)
        {
            return false;
        }

        if (!_active.AllowExternalImages
            && _active.Document is { } document
            && DocumentImages.HasExternalImages(document, _active.Path))
        {
            UpdateExternalImagesBar();
            Toast(L.T("externalImages.outputBlocked"));
            return false;
        }

        return _active.AllowExternalImages;
    }

    /// <summary>Headless PNG export used by <c>--export png</c> and the menu.</summary>
    public void ExportPng(string path, float? width = null)
    {
        if (_active?.Document is null)
        {
            return;
        }

        float pixelWidth = width ?? 1000f * DeviceDpi / 96f;
        using Bitmap bitmap = _renderer.RenderToBitmap(pixelWidth);
        bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
    }

    public void SetThemeMode(ThemeMode mode)
    {
        _themeMode = mode;
        ApplyTheme(persist: false);
    }

    public void SetOutlineVisible(bool visible)
    {
        if (_outlineVisible != visible)
        {
            ToggleOutline();
        }
    }

    public void SetPreviewVisible(bool visible)
    {
        if (_previewVisible != visible)
        {
            TogglePreview();
        }
    }

    /// <summary>Development hook: positions the rendered view for a screenshot.</summary>
    public void ScrollContent(float y) => _view.ScrollTo(y, animate: false);

    public void SetReadingWidth(float width)
    {
        _view.ReadingWidthOverride = Math.Clamp(width, 380f, 1600f);
        _view.RebindLayout();
    }

    /// <summary>Pins the reading column to a width in dip; 0 restores the automatic width mode.</summary>
    public void SetColumnWidth(float width, bool persist = false)
    {
        if (width <= 0f)
        {
            _view.ReadingWidthOverride = null;
            if (persist)
            {
                _settings.ColumnWidth = 0f;
                _settings.Save();
            }
        }
        else
        {
            _view.ReadingWidthOverride = Math.Clamp(width, 380f, 1600f);
            if (persist)
            {
                _settings.ColumnWidth = _view.ReadingWidthOverride.Value;
                _settings.Save();
            }
        }

        _view.RebindLayout();
    }

    /// <summary>Body text size in dip (12…28).</summary>
    public void SetReadingFontSize(float size, bool persist = false)
    {
        _readingFontSize = Math.Clamp(size, 12f, 28f);
        if (persist)
        {
            _settings.ReadingFontSize = _readingFontSize;
            _settings.Save();
        }

        ApplyTheme();
    }

    /// <summary>Line-height multiplier (1.2…2.4).</summary>
    public void SetReadingLineHeight(float height, bool persist = false)
    {
        _readingLineHeight = Math.Clamp(height, 1.2f, 2.4f);
        if (persist)
        {
            _settings.ReadingLineHeight = _readingLineHeight;
            _settings.Save();
        }

        ApplyTheme();
    }

    /// <summary>Body font family; empty restores the theme default.</summary>
    public void SetReadingFont(string? family, bool persist = false)
    {
        _readingFont = family?.Trim() ?? string.Empty;
        if (persist)
        {
            _settings.ReadingFont = _readingFont;
            _settings.Save();
        }

        _renderer.SetReadingFont(_readingFont);
        _view.RebindLayout();
    }

    /// <summary>User palette JSON overrides applied on top of the active theme.</summary>
    public void SetPaletteJson(string? json, bool persist = false)
    {
        _paletteJson = json ?? string.Empty;
        if (persist)
        {
            _settings.PaletteJson = _paletteJson;
            _settings.Save();
        }

        ApplyTheme();
    }

    /// <summary>Focus mode: dims blocks outside the viewport centre.</summary>
    public void SetFocusMode(bool enabled, bool persist = false)
    {
        _focusMode = enabled;
        if (persist)
        {
            _settings.FocusMode = enabled;
            _settings.Save();
        }

        _view.FocusMode = enabled;
        _view.Invalidate();
    }

    public void FocusFind() => ShowFind();

    public void PrintCurrentDocument() => PrintDocument();

    /// <summary>Development / tests: toolbar control rectangles and the title span in client pixels.</summary>
    public (Rectangle[] Controls, RectangleF Title) DescribeToolbar()
    {
        var controls = new List<Rectangle>();
        foreach (Control control in _toolbar.Controls)
        {
            if (control is ToolButton || ReferenceEquals(control, _modes))
            {
                controls.Add(control.Bounds);
            }
        }

        return (controls.ToArray(), new RectangleF(_toolbarTitleLeft, 0f, Math.Max(0f, _toolbarTitleRight - _toolbarTitleLeft), _toolbar.Height));
    }

    public string DescribeLayout()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"form        : {Width}x{Height} client {ClientSize.Width}x{ClientSize.Height} dpi {DeviceDpi}");
        sb.AppendLine($"view        : {_view.Bounds} visible={_view.Visible}");
        sb.AppendLine($"outline     : {_outline.Bounds} visible={_outline.Visible}");
        sb.AppendLine($"sheet       : {_view.SheetRect} content={_view.MeasuredContentWidth:0.0} left={_view.MeasuredSheetLeft:0.0}");
        sb.AppendLine($"layout      : {(this._renderer.Layout is null ? "null" : $"{_renderer.Layout.Blocks.Count} blocks, height {_renderer.Layout.Height:0.0}")}");
        sb.AppendLine($"theme       : {_theme.Id} scale={_theme.Scale} dark={_theme.IsDark}");
        sb.AppendLine($"mode        : {_mode}  sessions={_sessions.Count}");
        sb.AppendLine("tabs        : " + _tabs.Bounds + " visible=" + _tabs.Visible + " "
            + string.Join(" ", _tabs.ScreenPills().Select(p => $"[{p.X},{p.Y} {p.Width}x{p.Height}]")));
        if (_renderer.Layout is { } layout)
        {
            foreach (BlockLayout block in layout.Blocks.Take(6))
            {
                sb.AppendLine($"  block {block.Source.GetType().Name,-18} top={block.Top,7:0.0} h={block.Height,7:0.0} left={block.Left,6:0.0} w={block.Width,6:0.0}");
            }
        }

        return sb.ToString();
    }

    // ------------------------------------------------------------------ input
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_keyMap.Resolve(keyData, out string mappedCommand) && ExecuteCommand(mappedCommand))
        {
            return true;
        }

        switch (keyData)
        {
            case Keys.Control | Keys.O:
                OpenFileDialog();
                return true;
            case Keys.Control | Keys.L:
                OpenUrlDialog();
                return true;
            case Keys.Control | Keys.S:
                SaveActive(false);
                return true;
            case Keys.Control | Keys.Shift | Keys.S:
                SaveActive(true);
                return true;
            case Keys.Control | Keys.W:
                if (_active is not null)
                {
                    CloseSession(_sessions.IndexOf(_active));
                }

                return true;
            case Keys.Control | Keys.T:
                OpenUntitled();
                return true;
            case Keys.Control | Keys.Tab:
                if (_sessions.Count > 1 && _active is not null)
                {
                    ActivateSession((_sessions.IndexOf(_active) + 1) % _sessions.Count);
                }

                return true;
            case Keys.Control | Keys.Shift | Keys.F:
                ShowFindInFiles();
                return true;
            case Keys.Control | Keys.F:
                ShowFind();
                return true;
            case Keys.Control | Keys.H:
                ShowReplace();
                return true;
            case Keys.Control | Keys.R:
                SetMode(ViewMode.Rendered);
                return true;
            case Keys.Control | Keys.U:
                SetMode(ViewMode.Source);
                return true;
            case Keys.Control | Keys.E:
                SetMode(ViewMode.Editor);
                return true;
            case Keys.Control | Keys.Shift | Keys.M:
                SetMode((ViewMode)(((int)_mode + 1) % 3));
                return true;
            case Keys.Control | Keys.Shift | Keys.L:
                ToggleTheme();
                return true;
            case Keys.Control | Keys.Shift | Keys.C:
                CopyAsMarkdown();
                return true;
            case Keys.Control | Keys.Shift | Keys.H:
                CopyHtml();
                return true;
            case Keys.Control | Keys.K:
                ShowCommandPalette();
                return true;
            case Keys.Shift | Keys.F5:
                ReloadAllTabs();
                return true;
            case Keys.Alt | Keys.Left:
                GoBack();
                return true;
            case Keys.Alt | Keys.Right:
                GoForward();
                return true;
            case Keys.Control | Keys.Oemplus:
            case Keys.Control | Keys.Add:
                SetZoom(_theme.Scale + 0.1f);
                return true;
            case Keys.Control | Keys.OemMinus:
            case Keys.Control | Keys.Subtract:
                SetZoom(_theme.Scale - 0.1f);
                return true;
            case Keys.Control | Keys.D0:
                SetZoom(1f);
                return true;
            case Keys.Control | Keys.OemBackslash:
                ToggleOutline();
                return true;
            case Keys.Control | Keys.P:
                PrintDocument();
                return true;
            case Keys.F1:
                ShowShortcuts();
                return true;
            case Keys.F5:
                ReloadActive();
                return true;
            case Keys.Escape when _find.Visible:
                HideFind();
                return true;
            case Keys.F3:
                ShowFind();
                return true;
            case Keys.Control | Keys.Shift | Keys.P:
                TogglePreview();
                return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        LayoutChrome();
        WindowChrome.Apply(Handle, _theme.IsDark, _theme.Colors.Surface, _theme.Colors.Text);
        _view.Focus();
    }

    /// <summary>
    /// "Auto" follows the Windows app mode; Windows broadcasts WM_SETTINGCHANGE when the
    /// user flips it, and the window must repaint without a restart.
    /// </summary>
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);

        const int WmSettingChange = 0x001A;
        const int WmThemeChanged = 0x031A;
        if ((m.Msg == WmSettingChange || m.Msg == WmThemeChanged) && _themeMode == ThemeMode.Auto && _uiReady)
        {
            BeginInvoke(FollowWindowsTheme);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            CancelNavigationParse();
            CancelQuietly(_layoutCts);
            _layoutCts = null;
            _watcher?.Dispose();
            _watcher = null;
            StopAndDispose(_autosaveTimer);
            StopAndDispose(_previewTimer);
            StopAndDispose(_toastTimer);
            StopAndDispose(_statsTimer);
            StopAndDispose(_watchTimer);
            _replaceDialog?.Dispose();
            _replaceDialog = null;
            _view.Renderer = null;
            _renderer.Dispose();
            _backgroundRenderer?.Dispose();
            _backgroundRenderer = null;
        }

        base.Dispose(disposing);
    }

    private static string NormalizeWidthMode(string? mode) => WidthModes.Normalize(mode);

    private static float WidthFraction(string mode) => mode switch
    {
        "75" => 0.75f,
        "50" => 0.5f,
        _ => 1f,
    };

    private static string NextWidthMode(string mode) => mode switch
    {
        "full" => "75",
        "75" => "50",
        _ => "full",
    };

    private static string WidthLabel(string mode) => mode switch
    {
        "75" => "75%",
        "50" => "50%",
        _ => "100%",
    };

    private static void DisposeCts(CancellationTokenSource cts, SynchronizationContext? uiContext)
    {
        if (uiContext is not null)
        {
            try
            {
                uiContext.Post(_ => cts.Dispose(), null);
                return;
            }
            catch (InvalidOperationException)
            {
                // The UI context is gone; the worker owns the last reference.
            }
        }

        cts.Dispose();
    }

    private static void CancelQuietly(CancellationTokenSource? cts)
    {
        if (cts is null)
        {
            return;
        }

        try
        {
            cts.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // The background task that owned the source already completed and disposed it.
        }
    }

    private static string UriPath(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) ? uri.AbsolutePath : url;

    private static bool LaunchInNewWindow(string path)
    {
        string? exe = Environment.ProcessPath;
        if (string.IsNullOrEmpty(exe))
        {
            return false;
        }

        try
        {
            Process.Start(NewWindowStart(exe, path));
            return true;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("new window failed: " + ex.Message);
            return false;
        }
    }

    /// <summary>
    /// Chooses the opening direction of every submenu so it fits the button's monitor and
    /// adds an Opened guard that pulls a mis-placed dropdown back onto that monitor.
    /// </summary>
    private static void KeepSubmenusOnScreen(ToolStripDropDown owner, Screen screen)
    {
        foreach (ToolStripItem item in owner.Items)
        {
            if (item is not ToolStripMenuItem { DropDownItems.Count: > 0 } parent)
            {
                continue;
            }

            int needed = parent.DropDownItems.Cast<ToolStripItem>()
                .Select(i => i.GetPreferredSize(Size.Empty).Width)
                .DefaultIfEmpty(0)
                .Max() + 32;
            int rightEdge = owner is ToolStripDropDown drop ? drop.Bounds.Right : screen.WorkingArea.Left;
            bool roomRight = rightEdge + needed <= screen.WorkingArea.Right;
            parent.DropDownDirection = roomRight
                ? ToolStripDropDownDirection.Right
                : ToolStripDropDownDirection.Left;

            ToolStripDropDown submenu = parent.DropDown;
            submenu.Opened += (_, _) => KeepSubmenuOnScreen(parent, screen);
            KeepSubmenusOnScreen(submenu, screen);
        }
    }

    private static void KeepSubmenuOnScreen(ToolStripDropDownItem parent, Screen screen)
    {
        ToolStripDropDown drop = parent.DropDown;
        if (parent.Owner is null || !parent.Owner.IsHandleCreated)
        {
            return;
        }

        if (Screen.FromRectangle(drop.Bounds).Equals(screen))
        {
            return;
        }

        Rectangle parentRect = parent.Owner.RectangleToScreen(parent.Bounds);
        drop.Location = TabDrag.FitSubmenu(parentRect, drop.Bounds.Size, screen.WorkingArea).Location;
    }

    private static bool TryGetDroppedUrl(IDataObject? data, out string url)
    {
        url = string.Empty;
        if (data is null || !data.GetDataPresent(DataFormats.UnicodeText))
        {
            return false;
        }

        try
        {
            if (data.GetData(DataFormats.UnicodeText) is string text)
            {
                string trimmed = text.Trim();
                if (DocumentSource.IsWebUrl(trimmed))
                {
                    url = trimmed;
                    return true;
                }
            }
        }
        catch
        {
            // foreign drag payloads may fail to materialise
        }

        return false;
    }

    private static ThemeMode ParseTheme(string value) => value.ToLowerInvariant() switch
    {
        "light" => ThemeMode.Light,
        "dark" => ThemeMode.Dark,
        _ => ThemeMode.Auto,
    };

    private static ViewMode ParseMode(string value) => value.ToLowerInvariant() switch
    {
        "source" => ViewMode.Source,
        "editor" => ViewMode.Editor,
        _ => ViewMode.Rendered,
    };

    private static void StopAndDispose(System.Windows.Forms.Timer? timer)
    {
        if (timer is null)
        {
            return;
        }

        try
        {
            timer.Stop();
            timer.Dispose();
        }
        catch (ObjectDisposedException)
        {
            // Already disposed by a previous cleanup path.
        }
    }

    private void SetZoom(float zoom, bool fromWheel = false, bool persist = true)
    {
        float clamped = Math.Clamp(MathF.Round(zoom * 20f) / 20f, 0.6f, 2.6f);
        if (MathF.Abs(clamped - _theme.Scale) < 0.001f)
        {
            return;
        }

        float anchorRatio = 0.5f;
        if (_view.Visible && _view.ContentHeight > 0)
        {
            anchorRatio = _view.ScrollY / MathF.Max(1f, _view.ContentHeight);
        }

        _theme = _theme.WithScale(clamped);
        if (persist)
        {
            _settings.Zoom = clamped;
        }

        _renderer.SetTheme(_theme);
        ApplyTheme();

        if (_view.Visible)
        {
            _view.RebindLayout();
            _view.ScrollTo(anchorRatio * _view.ContentHeight, animate: false);
        }

        UpdateStatus();
        _ = fromWheel;
    }

    /// <summary>Resolves the theme and applies reader typography and the user palette JSON.</summary>
    private Theme BuildTheme(ThemeMode mode, float zoom, bool serif)
    {
        Theme resolved = ThemeCatalog.Resolve(mode.ToString().ToLowerInvariant());
        resolved = resolved.WithScale(zoom).WithSerif(serif).WithReading(_readingFontSize, _readingLineHeight);
        return ThemeCatalog.ApplyPaletteJson(resolved, _paletteJson);
    }

    private void ApplyTheme(bool persist = false)
    {
        _theme = BuildTheme(_themeMode, _theme.Scale, _serif);
        if (persist)
        {
            _settings.Theme = _themeMode.ToString().ToLowerInvariant();
        }

        _renderer.SetTheme(_theme);
        _renderer.SetReadingFont(_readingFont);

        // The icon shows what you see, not which of the three modes is stored.
        _btnTheme.Icon = _theme.IsDark ? IconKind.Moon : IconKind.Sun;
        _btnTheme.Active = _themeMode == ThemeMode.Auto;

        BackColor = _theme.Colors.Canvas;
        _toolbar.BackColor = _theme.Colors.Surface;
        _toolbar.Invalidate();
        _status.ApplyTheme(_theme, _renderer.Fonts);
        _tabs.ApplyTheme(_theme, _renderer.Fonts);
        _outline.ApplyTheme(_theme, _renderer.Fonts);
        _find.ApplyTheme(_theme, _renderer.Fonts);
        _externalImages.SetTexts(L.T("externalImages.blocked"), L.T("externalImages.allow"));
        _externalImages.ApplyTheme(_theme, _renderer.Fonts);
        _modes.ApplyTheme(_theme, _renderer.Fonts);

        foreach (ToolButton button in new[] { _btnOutline, _btnOpen, _btnSave, _btnCopyMd, _btnCopyHtml, _btnSearch, _btnWidth, _btnZoomIn, _btnZoomOut, _btnTheme, _btnMore })
        {
            button.ApplyTheme(_theme, _renderer.Fonts);
        }

        _view.RefreshTheme();
        _view.RebindLayout();

        _editor.ApplyTheme(_theme, _renderer.Fonts);
        _suppressEditorEvents = true;
        _editor.Text = _active?.Text ?? string.Empty;
        _suppressEditorEvents = false;
        _editor.GoToOffset(_active?.Caret ?? 0);

        WindowChrome.Apply(Handle, _theme.IsDark, _theme.Colors.Surface, _theme.Colors.Text);
        UpdateStatus();
    }

    /// <summary>True when the active document references external images that are not yet allowed.</summary>
    private bool ShouldShowExternalImagesBar() =>
        _active is { AllowExternalImages: false, Document: { } document }
        && DocumentImages.HasExternalImages(document, _active.Path);

    private void UpdateExternalImagesBar()
    {
        bool show = ShouldShowExternalImagesBar();
        if (show)
        {
            _externalImages.SetTexts(L.T("externalImages.blocked"), L.T("externalImages.allow"));
        }

        if (_externalImages.Visible != show)
        {
            _externalImages.Visible = show;
            LayoutChrome();
        }
        else if (show)
        {
            _externalImages.Invalidate();
        }
    }

    private void ToggleOutline()
    {
        _outlineVisible = !_outlineVisible;
        _settings.Outline = _outlineVisible;
        _outline.Visible = _outlineVisible;
        _btnOutline.Active = _outlineVisible;
        LayoutChrome();
        _view.RebindLayout();
    }

    private void TogglePreview()
    {
        _previewVisible = !_previewVisible;
        _settings.EditorPreview = _previewVisible;

        if (_mode != ViewMode.Editor)
        {
            SetMode(ViewMode.Editor);
        }
        else
        {
            UpdateModeVisibility();
        }
    }

    // -------------------------------------------------------------- navigation
    private void NavigateToAnchor(string id, bool record = true)
    {
        if (id.Length == 0 || _active is null)
        {
            return;
        }

        if (_mode == ViewMode.Rendered)
        {
            _view.ScrollToAnchor(id);
            _outline.SetActive(id);
            if (record)
            {
                RecordNavigation(new NavEntry(_active.Id, Anchor: id));
            }

            return;
        }

        // Editor and Source edit text that may have changed since the last render,
        // so resolve the heading against the live editor text first. Reuse the
        // parsed document while the text still matches it: outline clicks must
        // not rebuild the full AST on the UI thread for large documents.
        string liveText = _mode is ViewMode.Editor or ViewMode.Source ? _editor.Text : _active.Text;
        MarkdownDocument? document = _active.Document;
        bool liveMatches = document is not null
            && (string.Equals(document.Source.Text, liveText, StringComparison.Ordinal)
                || SourceText.MatchesNormalized(liveText, document.Source.Text));
        if (!liveMatches)
        {
            if (liveText.Length > NavigationBackgroundThreshold)
            {
                ParseNavigationInBackground(id, liveText, record);
                return;
            }

            document = Parse(liveText, _active.Path);
        }

        CancelNavigationParse();

        HeadingInfo? heading = document!.Outline.FirstOrDefault(h => string.Equals(h.Id, id, StringComparison.Ordinal));
        if (heading is null)
        {
            heading = _active.Document?.Outline.FirstOrDefault(h => string.Equals(h.Id, id, StringComparison.Ordinal));
        }

        if (heading is null)
        {
            return;
        }

        NavigateToHeading(heading, record, syncView: liveMatches);
    }

    /// <summary>Resolves a heading out of live editor text off the UI thread for large documents.</summary>
    private void ParseNavigationInBackground(string id, string text, bool record)
    {
        if (_active is null)
        {
            return;
        }

        int sessionId = _active.Id;
        int caretAtStart = _editor.CaretIndex;
        string? path = _active.Path;
        MarkdownOptions options = ParseOptions();
        CancelNavigationParse();
        var cts = new CancellationTokenSource();
        _navigationCts = cts;
        SynchronizationContext? uiContext = SynchronizationContext.Current;
        CancellationToken token = cts.Token;
        int revision = _navigationParseRevision;
        Task.Run(
            () =>
            {
                try
                {
                    if (token.IsCancellationRequested)
                    {
                        return;
                    }

                    MarkdownDocument parsed;
                    try
                    {
                        parsed = new MarkdownParser().Parse(text, options, path);
                    }
                    catch (Exception ex)
                    {
                        if (token.IsCancellationRequested)
                        {
                            return;
                        }

                        try
                        {
                            if (!IsDisposed)
                            {
                                BeginInvoke(() => Toast(ex.Message));
                            }
                        }
                        catch (InvalidOperationException)
                        {
                            // The window closed while the error was being reported.
                        }

                        return;
                    }

                    if (token.IsCancellationRequested || IsDisposed || !IsHandleCreated)
                    {
                        return;
                    }

                    try
                    {
                        BeginInvoke(() =>
                        {
                            if (revision != _navigationParseRevision || IsDisposed || _active is null
                                || _active.Id != sessionId || _mode is not (ViewMode.Editor or ViewMode.Source)
                                || _editor.CaretIndex != caretAtStart)
                            {
                                return;
                            }

                            string live = _editor.Text;
                            if (!string.Equals(live, text, StringComparison.Ordinal))
                            {
                                return;
                            }

                            HeadingInfo? heading = parsed.Outline.FirstOrDefault(h => string.Equals(h.Id, id, StringComparison.Ordinal));
                            if (heading is not null)
                            {
                                NavigateToHeading(heading, record, syncView: false);
                            }
                        });
                    }
                    catch (InvalidOperationException)
                    {
                        // The window closed while the background parse was running.
                    }
                }
                finally
                {
                    DisposeCts(cts, uiContext);
                }
            },
            token);
    }

    private void CancelNavigationParse()
    {
        _navigationParseRevision++;
        if (_navigationCts is { } cts)
        {
            _navigationCts = null;
            CancelQuietly(cts);
        }
    }

    private void NavigateToHeading(HeadingInfo heading, bool record = true, bool syncView = true, bool focusEditor = true)
    {
        if (_active is null)
        {
            return;
        }

        bool split = _mode == ViewMode.Editor && _previewVisible;
        if (_mode == ViewMode.Rendered)
        {
            _view.ScrollToAnchor(heading.Id);
            _outline.SetActive(heading.Id);
            if (record)
            {
                RecordNavigation(new NavEntry(_active.Id, Anchor: heading.Id));
            }

            return;
        }

        _editor.ScrollToLine(heading.Line);
        if (split && syncView)
        {
            _view.ScrollToAnchor(heading.Id);
        }

        if (focusEditor)
        {
            _editor.Focus();
        }

        _outline.SetActive(heading.Id);
        if (record)
        {
            RecordNavigation(split
                ? new NavEntry(_active.Id, Anchor: heading.Id, Line: heading.Line, Caret: _editor.CaretIndex)
                : new NavEntry(_active.Id, Line: heading.Line, Caret: _editor.CaretIndex));
        }
    }

    private void GoToLine(int line, bool record = true)
    {
        if (_active is null)
        {
            return;
        }

        if (_mode == ViewMode.Rendered && _active.Document is { } document)
        {
            HeadingInfo? heading = document.Outline.FirstOrDefault(h => h.Line >= line);
            if (heading is not null)
            {
                _view.ScrollToAnchor(heading.Id);
                if (record)
                {
                    RecordNavigation(new NavEntry(_active.Id, Line: line));
                }

                return;
            }
        }

        if (_mode != ViewMode.Rendered)
        {
            _editor.ScrollToLine(line);
            _editor.Focus();
            if (record)
            {
                RecordNavigation(new NavEntry(_active.Id, Line: line, Caret: _editor.CaretIndex));
            }
        }
    }

    private void HandleLink(string url)
    {
        if (url.StartsWith('#'))
        {
            string id = url[1..];
            _view.ScrollToAnchor(id);
            return;
        }

        if (_active?.Path is { } activePath && DocumentSource.IsWebUrl(activePath))
        {
            HandleWebLink(activePath, url);
            return;
        }

        if (LinkPolicy.IsAllowedWebUrl(url))
        {
            OpenExternal(url);
            return;
        }

        if (_active?.Path is null)
        {
            return;
        }

        string documentPath = _active.Path;
        string baseDirectory = DocumentSource.BaseDirectoryOrUrl(documentPath);
        if (!LinkPolicy.TryResolveLocal(url, baseDirectory, out string candidate, out string? blocked, out bool isNetwork))
        {
            if (blocked is not null)
            {
                Toast(string.Format(L.T("toast.blockedLink"), blocked));
            }

            return;
        }

        if (isNetwork)
        {
            // A UNC target must be checked before any file-system call: File.Exists on a
            // network path opens an SMB session and sends NTLM before the user sees a prompt.
            if (!LinkPolicy.IsNetworkLinkAllowed(documentPath, candidate, out string? networkReason))
            {
                Toast(string.Format(L.T("toast.blockedLink"), networkReason ?? "network link"));
                return;
            }

            DialogResult network = MessageBox.Show(
                this,
                string.Format(L.T("dialog.openNetwork"), candidate),
                L.T("app.title"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
            if (network != DialogResult.Yes)
            {
                return;
            }

            if (!File.Exists(candidate))
            {
                Toast(string.Format(L.T("toast.missing"), Path.GetFileName(candidate)));
                return;
            }

            OpenLocalLinkTarget(candidate, baseDirectory, networkConfirmed: true);
            return;
        }

        if (!File.Exists(candidate))
        {
            Toast(string.Format(L.T("toast.missing"), Path.GetFileName(candidate)));
            return;
        }

        OpenLocalLinkTarget(candidate, baseDirectory, networkConfirmed: false);
    }

    /// <summary>
    /// Applies the local-link policy after resolution (and, for network targets, after the
    /// explicit confirmation and existence check). Only documents, images and PDF can be
    /// opened; every other file type is merely revealed in Explorer and never ShellExecute'd.
    /// </summary>
    private void OpenLocalLinkTarget(string candidate, string baseDirectory, bool networkConfirmed)
    {
        if (LinkPolicy.IsExecutableExtension(candidate))
        {
            // Never launch an executable (or a script/installer/handler file) from a document.
            DialogResult reveal = MessageBox.Show(
                this,
                string.Format(L.T("dialog.openExecutable"), Path.GetFileName(candidate)),
                L.T("app.title"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);
            if (reveal == DialogResult.Yes)
            {
                RevealInExplorer(candidate);
            }

            return;
        }

        bool document = LinkPolicy.IsDocumentExtension(candidate);
        bool shellOpen = LinkPolicy.IsShellOpenAllowed(candidate);
        if (!document && !shellOpen)
        {
            // Allowlist, not a block list: .search-ms, .settingcontent-ms, .msixbundle,
            // .html and every other unknown type never reach ShellExecute.
            DialogResult reveal = MessageBox.Show(
                this,
                string.Format(L.T("dialog.openUnsupported"), Path.GetFileName(candidate)),
                L.T("app.title"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);
            if (reveal == DialogResult.Yes)
            {
                RevealInExplorer(candidate);
            }

            return;
        }

        if (!networkConfirmed && !LinkPolicy.IsInsideDirectory(candidate, baseDirectory))
        {
            DialogResult answer = MessageBox.Show(
                this,
                string.Format(L.T("dialog.openLocal"), candidate),
                L.T("app.title"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (answer != DialogResult.Yes)
            {
                return;
            }
        }

        if (document)
        {
            OpenFromShell(candidate);
        }
        else
        {
            OpenExternal(candidate);
        }
    }

    /// <summary>Links in a document opened from a URL resolve against that URL.</summary>
    private void HandleWebLink(string documentUrl, string url)
    {
        if (LinkPolicy.IsAllowedWebUrl(url) && (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
        {
            if (LinkPolicy.IsDocumentExtension(UriPath(url)))
            {
                OpenFromShell(url);
            }
            else
            {
                OpenExternal(url);
            }

            return;
        }

        if (DocumentSource.TryResolveWebReference(documentUrl, url, out string target))
        {
            if (LinkPolicy.IsDocumentExtension(UriPath(target)))
            {
                OpenFromShell(target);
            }
            else
            {
                OpenExternal(target);
            }

            return;
        }

        if (LinkPolicy.IsAllowedWebUrl(url))
        {
            OpenExternal(url);
            return;
        }

        Toast(string.Format(L.T("toast.blockedLink"), "unsupported link"));
    }

    private void RevealInExplorer(string path)
    {
        try
        {
            string explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            var start = new ProcessStartInfo(explorer) { UseShellExecute = false };
            start.ArgumentList.Add("/select,");
            start.ArgumentList.Add(path);
            Process.Start(start);
        }
        catch (Exception ex)
        {
            Toast(ex.Message);
        }
    }

    private void OpenExternal(string target)
    {
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Toast(ex.Message);
        }
    }

    // ------------------------------------------------------------------ find
    private void ShowFind()
    {
        _find.Visible = true;
        _find.BringToFront();
        string? selection = _editor.Visible ? _editor.SelectedText : null;
        _find.FocusInput(selection is { Length: > 0 } ? selection : null);
        LayoutChrome();
    }

    private void HideFind()
    {
        _find.Visible = false;
        _find.Clear();
        _view.ClearSearch();
        _editor.ClearSearch();
    }

    private void RunSearch(string query)
    {
        if (query.Length == 0)
        {
            _view.ClearSearch();
            _editor.ClearSearch();
            _renderedHits = [];
            _renderedHitIndex = 0;
            _find.SetCount(0, 0);
            return;
        }

        if (_view.Visible)
        {
            _renderedHits = CollectRenderedHits(query, _searchOptions);
            _renderedHitIndex = 0;
            _view.SetSearchHits(_renderedHits, _renderedHits.Count > 0 ? 0 : -1);
            _find.SetCount(0, _renderedHits.Count);
            if (_renderedHits.Count > 0 && _active is not null)
            {
                float target = MathF.Max(0f, _renderedHits[0].Top - (_view.ClientSize.Height * 0.4f));
                RecordNavigation(new NavEntry(_active.Id, ScrollY: target));
            }

            return;
        }

        _editor.SetSearch(query, selectFirst: true, _searchOptions);
        _find.SetCount(_editor.CurrentHit, _editor.HitCount);
        if (_editor.HitCount > 0 && _active is not null)
        {
            RecordNavigation(new NavEntry(_active.Id, Caret: _editor.CaretIndex));
        }
    }

    private void NavigateSearch(int direction)
    {
        if (_view.Visible)
        {
            if (_renderedHits.Count == 0)
            {
                return;
            }

            _renderedHitIndex = (((_renderedHitIndex + direction) % _renderedHits.Count) + _renderedHits.Count) % _renderedHits.Count;
            _view.SetSearchHits(_renderedHits, _renderedHitIndex);
            _find.SetCount(_renderedHitIndex, _renderedHits.Count);
            return;
        }

        if (_editor.HitCount == 0)
        {
            return;
        }

        _editor.SelectHit(_editor.CurrentHit + direction);
        _find.SetCount(_editor.CurrentHit, _editor.HitCount);
        if (_active is not null)
        {
            RecordNavigation(new NavEntry(_active.Id, Caret: _editor.CaretIndex));
        }
    }

    private List<RectangleF> CollectRenderedHits(string query, SearchOptions options)
    {
        var hits = new List<RectangleF>();
        TextSelectionMap? map = _view.SelectionMap;
        if (map is null)
        {
            return hits;
        }

        foreach (SearchMatch match in SearchMatcher.FindAll(map.Text, query, options))
        {
            hits.AddRange(_view.RectanglesForRange(match.Start, match.End));
        }

        return hits;
    }

    // --------------------------------------------------------- find & replace

    /// <summary>W15: executes a key-map command by id; unknown ids are ignored.</summary>
    private void ShowReplace()
    {
        bool canReplace = _mode != ViewMode.Rendered && _active is not null;
        string initialFind = _editor.Visible && _editor.SelectedText.Length > 0
            ? _editor.SelectedText
            : _find.Visible ? _find.Query : string.Empty;

        _replaceDialog?.Dispose();
        var dialog = new ReplaceDialog(_theme, initialFind, string.Empty, _searchOptions, canReplace);
        dialog.FindNextRequested += (_, _) => DoReplaceFind(dialog, forward: true);
        dialog.ReplaceRequested += (_, _) => DoReplaceOne(dialog);
        dialog.ReplaceAllRequested += (_, _) => DoReplaceAll(dialog);
        dialog.FormClosed += (_, _) => _replaceDialog = null;
        _replaceDialog = dialog;
        dialog.Show(this);
    }

    private void DoReplaceFind(ReplaceDialog dialog, bool forward)
    {
        string query = dialog.Query;
        if (query.Length == 0)
        {
            return;
        }

        _searchOptions = dialog.Options;
        if (_mode == ViewMode.Rendered || !_editor.Visible)
        {
            _renderedHits = CollectRenderedHits(query, _searchOptions);
            _renderedHitIndex = 0;
            _view.SetSearchHits(_renderedHits, _renderedHits.Count > 0 ? 0 : -1);
            dialog.SetStatus(_renderedHits.Count == 0
                ? L.T("find.none")
                : string.Format(System.Globalization.CultureInfo.CurrentCulture, L.T("find.count"), 1, _renderedHits.Count));
            return;
        }

        bool found = _editor.FindNext(query, _searchOptions, forward);
        if (found)
        {
            (int line, int column) = _editor.CaretPosition;
            dialog.SetStatus(string.Format(System.Globalization.CultureInfo.CurrentCulture, L.T("replace.found"), line, column));
        }
        else
        {
            dialog.SetStatus(L.T("find.none"));
        }
    }

    private void DoReplaceOne(ReplaceDialog dialog)
    {
        if (_mode == ViewMode.Rendered || !_editor.Visible)
        {
            return;
        }

        string query = dialog.Query;
        if (query.Length == 0)
        {
            return;
        }

        _searchOptions = dialog.Options;
        if (_editor.SelectionMatches(query, _searchOptions))
        {
            _editor.ReplaceSelection(dialog.Replacement);
            _editor.FindNext(query, _searchOptions, forward: true);
            dialog.SetStatus(L.T("replace.done"));
        }
        else
        {
            DoReplaceFind(dialog, forward: true);
        }
    }

    private void DoReplaceAll(ReplaceDialog dialog)
    {
        if (_mode == ViewMode.Rendered || !_editor.Visible)
        {
            return;
        }

        string query = dialog.Query;
        if (query.Length == 0)
        {
            return;
        }

        _searchOptions = dialog.Options;
        int count = _editor.ReplaceAll(query, dialog.Replacement, _searchOptions);
        dialog.SetStatus(count == 0
            ? L.T("find.none")
            : string.Format(System.Globalization.CultureInfo.CurrentCulture, L.T("replace.replacedCount"), count));
    }

    // ----------------------------------------------------------------- status
    private void OnViewScrolled()
    {
        if (_active is not null)
        {
            _active.ScrollY = _view.ScrollY;
        }

        string? anchor = _renderer.Layout?.AnchorAt(_view.ScrollY + 60f);
        _outline.SetActive(anchor);
        UpdateStatus();
    }

    private void UpdateStatus()
    {
        if (_active is null)
        {
            _status.Set(L.T("empty.title"), string.Empty, string.Empty, $"{Math.Round(_theme.Scale * 100)}%");
            _status.LeftClickable = false;
            UpdateCommandState();
            return;
        }

        string left = _toast ?? ((_active.Dirty ? L.T("status.modified") : L.T("status.saved")) + "  ·  " + (_active.Path ?? _active.Title));
        string middle = Stats(_active);
        string right;
        if (_view.Visible)
        {
            int percent = (int)Math.Round(_view.ContentHeight <= 0 ? 0 : Math.Clamp(_view.ScrollY / MathF.Max(1f, _view.ContentHeight), 0f, 1f) * 100);
            right = $"{percent}%  ·  {_active.EncodingLabel}";
        }
        else
        {
            (int line, int column) = _editor.CaretPosition;
            right = string.Format(System.Globalization.CultureInfo.CurrentCulture, L.T("status.line"), line, column) + "  ·  " + _active.EncodingLabel;
        }

        _status.Set(left, middle, right, $"{Math.Round(_theme.Scale * 100)}%");
        _status.LeftClickable = _active.Path is not null;
        _status.Invalidate();
        UpdateCommandState();
    }

    private void UpdateCommandState()
    {
        bool hasDocument = _active?.Document is not null;
        if (_btnCopyMd.Available != hasDocument)
        {
            _btnCopyMd.Available = hasDocument;
            _btnCopyMd.Invalidate();
            _btnCopyHtml.Available = hasDocument;
            _btnCopyHtml.Invalidate();
        }
    }

    private void Toast(string message)
    {
        _toast = message;
        UpdateStatus();
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    // ---------------------------------------------------------------- dialogs
    private void OpenFileDialog()
    {
        using var dialog = new OpenFileDialog
        {
            Title = L.T("dialog.open"),
            Filter = "Markdown (*.md;*.markdown)|*.md;*.markdown|" + L.T("dialog.allFiles") + " (*.*)|*.*",
            Multiselect = true,
            CheckFileExists = true,
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        foreach (string file in dialog.FileNames)
        {
            OpenFromShell(file);
        }
    }

    private void OpenUrlDialog()
    {
        string initial = string.Empty;
        try
        {
            if (Clipboard.ContainsText() && DocumentSource.IsWebUrl(Clipboard.GetText().Trim()))
            {
                initial = Clipboard.GetText().Trim();
            }
        }
        catch
        {
            // clipboard access can fail while another process holds it
        }

        using var dialog = new UrlPromptDialog(L.T("dialog.openUrl"), L.T("dialog.openUrl.hint"), L.T("dialog.openUrl.invalid"), initial, _theme);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            OpenFromShell(dialog.Url);
        }
    }

    /// <summary>Opening from the UI honours the tabs / new-window preference; start-up never does.</summary>
    private void OpenFromShell(string path)
    {
        if (_settings.OpenInNewWindow && LaunchInNewWindow(path))
        {
            return;
        }

        OpenFile(path);
    }

    private void ShowPreferences()
    {
        using var dialog = new SettingsDialog(_settings, _widthMode, _theme);
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        string previousLanguage = _settings.Language;
        string previousProfile = _settings.MarkdownProfile;
        _settings.OpenInNewWindow = dialog.OpenInNewWindow;
        _settings.RememberMode = dialog.RememberLastMode;
        _settings.Language = L.NormalizeLanguage(dialog.Language);
        _settings.MarkdownProfile = dialog.MarkdownProfile;
        _settings.Save();

        if (!string.Equals(previousProfile, _settings.MarkdownProfile, StringComparison.OrdinalIgnoreCase))
        {
            foreach (Session session in _sessions)
            {
                session.Document = Parse(session.Text, session.Path);
            }

            if (_active?.Document is not null)
            {
                _renderer.SetDocument(_active.Document);
                _view.RebindLayout();
            }
        }

        if (dialog.ShowOutline != _outlineVisible)
        {
            ToggleOutline();
        }

        SetWidthMode(dialog.WidthMode, persist: true);
        _settings.Save();

        if (!string.Equals(previousLanguage, _settings.Language, StringComparison.OrdinalIgnoreCase))
        {
            L.Use(_settings.Language);
            ApplyLanguage();
        }
    }

    private void ApplyLanguage()
    {
        void Tip(ToolButton button, string key)
        {
            string text = L.T(key);
            button.ToolTipText = text;
            if (_buttonTips.TryGetValue(button, out ToolTip? tip))
            {
                tip.SetToolTip(button, text);
            }
        }

        Tip(_btnOutline, "menu.outline");
        Tip(_btnOpen, "menu.open");
        Tip(_btnSave, "menu.save");
        Tip(_btnCopyMd, "menu.copyMarkdown.tip");
        Tip(_btnCopyHtml, "menu.copyHtml.tip");
        Tip(_btnSearch, "find.placeholder");
        Tip(_btnZoomOut, "menu.zoomOut");
        Tip(_btnZoomIn, "menu.zoomIn");
        Tip(_btnWidth, "menu.width.tip");
        Tip(_btnTheme, "menu.theme.tip");
        Tip(_btnMore, "menu.file");

        _modes.Items = [L.T("mode.render"), L.T("mode.source"), L.T("mode.editor")];
        _modes.SelectedIndex = (int)_mode;
        _modes.Invalidate();
        UpdateTitle();
        UpdateTabs();
        if (_active is not null)
        {
            _outline.SetHeader(_active.Title, Stats(_active));
        }

        _outline.Invalidate();
        UpdateStatus();
        _toolbar.Invalidate();
        _view.Invalidate();
        _editor.Invalidate();
        _find.Invalidate();
    }

    private void ShowMenu()
    {
        _ = ShowFileMenu();
    }

    /// <summary>
    /// Opens the File menu under its button and guarantees it belongs to the same monitor:
    /// whatever the placement code did (mixed DPI, a window straddling two screens), the
    /// menu is pulled back into the button's screen; submenus are kept on that monitor too.
    /// </summary>
    private ContextMenuStrip ShowFileMenu()
    {
        ContextMenuStrip menu = BuildMenu();
        Point anchor = MenuAnchor();
        Screen screen = Screen.FromPoint(anchor);
        menu.Show(anchor);

        Rectangle anchorRect = new(anchor.X, anchor.Y, 1, 1);
        if (!Screen.FromRectangle(menu.Bounds).Equals(screen))
        {
            menu.Location = TabDrag.FitMenu(anchorRect, menu.Bounds.Size, screen.WorkingArea).Location;
        }

        KeepSubmenusOnScreen(menu, screen);
        return menu;
    }

    private void ShowStatistics()
    {
        if (_active is null)
        {
            Toast(L.T("toast.noDocument"));
            return;
        }

        DocumentStatistics stats = CurrentStatistics();
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        string body = string.Join(
            Environment.NewLine,
            string.Format(culture, L.T("stats.words"), stats.Words),
            string.Format(culture, L.T("stats.chars"), stats.Characters),
            string.Format(culture, L.T("stats.charsNoSpaces"), stats.CharactersNoSpaces),
            string.Format(culture, L.T("stats.lines"), stats.Lines),
            string.Format(culture, L.T("stats.headings"), stats.Headings),
            string.Format(culture, L.T("stats.code"), stats.CodeBlocks),
            string.Format(culture, L.T("stats.images"), stats.Images),
            string.Format(culture, L.T("stats.reading"), stats.ReadingMinutes));
        using var dialog = new InfoDialog(L.T("stats.title"), body, _theme);
        dialog.ShowDialog(this);
    }

    // ------------------------------------------------------------ navigation
    private void RecordNavigation(NavEntry entry)
    {
        if (_navigatingHistory || _active is null)
        {
            return;
        }

        _history.Push(entry);
    }

    private NavEntry CurrentEntry()
    {
        // Updating the current entry with live scroll/caret must not erase an
        // anchor target recorded for it, otherwise Back → Forward in split view
        // would lose the heading and leave the preview where Back put it.
        NavEntry? current = _history.Current;
        bool sameSession = _active is not null && current is not null && current.SessionId == _active.Id;
        bool anchored = sameSession && SplitPreviewActive && current!.Anchor is { Length: > 0 };
        return new NavEntry(
            _active?.Id ?? 0,
            Anchor: anchored ? current!.Anchor : null,
            Line: anchored ? current!.Line : null,
            ScrollY: _view.Visible ? _view.ScrollY : 0f,
            Caret: _editor.CaretIndex);
    }

    private bool ApplyHistoryEntry(NavEntry entry)
    {
        Session? session = _sessions.FirstOrDefault(s => s.Id == entry.SessionId);
        if (session is null)
        {
            return false;
        }

        _navigatingHistory = true;
        try
        {
            if (!ReferenceEquals(session, _active))
            {
                ActivateSession(_sessions.IndexOf(session));
            }

            if (entry.Anchor is { Length: > 0 } anchor && (_mode == ViewMode.Rendered || SplitPreviewActive))
            {
                // Restore the editor position before scrolling the preview, and only
                // apply a caret that really belongs to the recorded heading line:
                // older entries carry Caret=0, which would jump the editor to line 1.
                if (_mode != ViewMode.Rendered && entry.Line is int anchorLine)
                {
                    if (_editor.LineForOffset(entry.Caret) == anchorLine)
                    {
                        _editor.GoToOffset(entry.Caret);
                    }
                    else
                    {
                        _editor.ScrollToLine(anchorLine);
                    }
                }

                _view.ScrollToAnchor(anchor, animate: false);
            }
            else if (entry.Line is int line)
            {
                GoToLine(line, record: false);
                SyncPreviewToEditor(force: true);
            }
            else if (_mode == ViewMode.Rendered)
            {
                _view.ScrollTo(entry.ScrollY, animate: false);
            }
            else
            {
                _editor.GoToOffset(entry.Caret);
                _editor.Focus();
                SyncPreviewToEditor(force: true);
            }

            UpdateStatus();
            return true;
        }
        finally
        {
            _navigatingHistory = false;
        }
    }

    private void PrintDocument()
    {
        if (_active?.Document is null)
        {
            return;
        }

        bool allowRemoteImages = AllowExternalImagesForOutput();
        using var preview = new PrintPreviewWindow(_active.Title, _active.Document, _theme, allowRemoteImages);
        if (preview.ShowDialog(this) == DialogResult.OK && preview.Printed)
        {
            Toast(string.Format(System.Globalization.CultureInfo.CurrentCulture, L.T("print.sent"), preview.PrintedTo));
        }
    }

    // ------------------------------------------------------------------ watch
    private void WatchFile()
    {
        _watcher?.Dispose();
        _watcher = null;

        if (!_settings.Watch || _active?.Path is null || DocumentSource.IsWebUrl(_active.Path))
        {
            return;
        }

        try
        {
            string directory = Path.GetDirectoryName(_active.Path) ?? ".";
            _watcher = new FileSystemWatcher(directory, Path.GetFileName(_active.Path))
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName,
                EnableRaisingEvents = true,
            };

            _watcher.Changed += OnFileChanged;
            _watcher.Renamed += OnFileChanged;
        }
        catch
        {
            _watcher = null;
        }
    }

    private void OnFileChanged(object sender, FileSystemEventArgs e)
    {
        if (IsDisposed)
        {
            return;
        }

        // Capture the session now: a tab switch before the UI callback must not
        // reload a different document than the one the watcher belongs to.
        Session? target = _active;
        if (target?.Path is null)
        {
            return;
        }

        try
        {
            BeginInvoke(() =>
            {
                if (IsDisposed || target.Path is null || !_sessions.Contains(target))
                {
                    return;
                }

                if (target.Dirty)
                {
                    if (ReferenceEquals(target, _active))
                    {
                        Toast(L.T("dialog.reload"));
                    }

                    return;
                }

                _pendingReload = target;
                _watchTimer.Stop();
                _watchTimer.Start();
            });
        }
        catch (InvalidOperationException)
        {
            // the window handle is gone while the watcher fires
        }
    }

    // ------------------------------------------------------------- window state
    private void RestoreWindow()
    {
        Rectangle bounds = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 800);
        int width = Math.Min(_settings.WindowWidth, bounds.Width);
        int height = Math.Min(_settings.WindowHeight, bounds.Height);

        if (_settings.WindowX != int.MinValue && _settings.WindowY != int.MinValue)
        {
            var candidate = new Rectangle(_settings.WindowX, _settings.WindowY, width, height);
            if (candidate.Right > 0 && candidate.Bottom > 0 && candidate.Left < bounds.Right && candidate.Top < bounds.Bottom)
            {
                Bounds = candidate;
            }
            else
            {
                Bounds = new Rectangle(bounds.Left + ((bounds.Width - width) / 2), bounds.Top + ((bounds.Height - height) / 2), width, height);
            }
        }
        else
        {
            Bounds = new Rectangle(bounds.Left + ((bounds.Width - width) / 2), bounds.Top + ((bounds.Height - height) / 2), width, height);
        }

        if (_settings.Maximized)
        {
            WindowState = FormWindowState.Maximized;
        }
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        bool anyDirty = _sessions.Any(s => s.Dirty);
        if (anyDirty)
        {
            DialogResult result = MessageBox.Show(
                this,
                L.T("dialog.unsaved").Replace("{0}", L.T("app.title")),
                L.T("app.title"),
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);

            if (result == DialogResult.Cancel)
            {
                e.Cancel = true;
                return;
            }
        }

        SaveWindowState();
    }

    private void SaveWindowState()
    {
        _settings.Maximized = WindowState == FormWindowState.Maximized;
        if (WindowState == FormWindowState.Normal)
        {
            _settings.WindowX = Bounds.X;
            _settings.WindowY = Bounds.Y;
            _settings.WindowWidth = Bounds.Width;
            _settings.WindowHeight = Bounds.Height;
        }

        _settings.EditorPreview = _previewVisible;
        _settings.Session = _sessions.Where(s => s.Path is not null).Select(s => s.Path!).ToList();
        _settings.Save();
    }

    private void OnDragEnter(object? sender, DragEventArgs e)
    {
        if (e.Data is not null && TabDrag.TryRead(e.Data, out _, out long sourceHandle))
        {
            e.Effect = TabDrag.IsOwnWindow(sourceHandle) ? DragDropEffects.Move : DragDropEffects.None;
            return;
        }

        if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true || TryGetDroppedUrl(e.Data, out _))
        {
            e.Effect = DragDropEffects.Copy;
        }
    }

    private void OnDragDrop(object? sender, DragEventArgs e)
    {
        // A tab dragged from another window (or from this one) becomes a tab here.
        try
        {
            if (TabDrag.TryRead(e.Data, out string draggedPath, out long sourceHandle))
            {
                e.Effect = HandleTabDrop(draggedPath, sourceHandle);
                return;
            }

            if (TryGetDroppedUrl(e.Data, out string droppedUrl))
            {
                OpenFromShell(droppedUrl);
                return;
            }

            if (e.Data?.GetData(DataFormats.FileDrop) is not string[] files)
            {
                return;
            }

            foreach (string file in files)
            {
                if (file.EndsWith(".md", StringComparison.OrdinalIgnoreCase)
                    || file.EndsWith(".markdown", StringComparison.OrdinalIgnoreCase)
                    || file.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)
                    || file.EndsWith(".mdown", StringComparison.OrdinalIgnoreCase))
                {
                    OpenFromShell(file);
                }
            }
        }
        catch (Exception)
        {
            // malformed OLE payloads from a foreign process must not crash the window
        }
    }

    private void FollowWindowsTheme()
    {
        Theme resolved = ThemeCatalog.Resolve("auto");
        if (string.Equals(resolved.Id, _theme.Id, StringComparison.Ordinal))
        {
            return;
        }

        ApplyTheme(persist: false);
    }
}
