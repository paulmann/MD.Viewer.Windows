using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MdViewer.Render.Rendering;
using MdViewer.Render.Text;
using MdViewer.Render.Theming;

namespace MdViewer.App;

/// <summary>
/// Preferences: new files in tabs or in a separate window, and the rendered width.
/// Drawn by hand like the rest of the chrome (the app carries no control theming),
/// with a small keyboard model so it stays usable without a mouse.
/// </summary>
public sealed class SettingsDialog : Form
{
    private const float WindowWidth = 520f;

    private const float WindowHeight = 710f;
    private const float ChoiceRowHeight = 30f;
    private const float OptionHeight = 26f;
    private static readonly string[] ThemeOptionCodes = ["auto", "light", "dark"];
    private readonly Theme _theme;
    private readonly FontBook _fonts;

    private KeyMap? _keyMap;
    private readonly List<Row> _rows = [];
    private readonly int _baseClientHeight;
    private int _focus = -1;
    private int _hover = -1;
    private bool _languageOpen;
    private int _languageHover = -1;
    private bool _profileOpen;
    private int _profileHover = -1;
    private bool _themeOpen;
    private int _themeHover = -1;

    public SettingsDialog(AppSettings settings, string widthMode, Theme theme, KeyMap? keyMap = null)
    {
        _theme = theme;
        _keyMap = keyMap is null ? null : KeyMap.FromJson(keyMap.ToJson());
        _fonts = new FontBook(DeviceDpi / 96f);

        OpenInNewWindow = settings.OpenInNewWindow;
        RememberLastMode = settings.RememberMode;
        ShowOutline = settings.Outline;
        Language = L.NormalizeLanguage(settings.Language);
        MarkdownProfile = MdViewer.Core.Markdown.MarkdownProfiles.Normalize(settings.MarkdownProfile);
        ThemeMode = NormalizeTheme(settings.Theme);
        WidthMode = Normalize(widthMode);

        Text = L.T("prefs.title");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = theme.Colors.Surface;
        ForeColor = theme.Colors.Text;
        ClientSize = new Size((int)S(WindowWidth), (int)S(WindowHeight));
        _baseClientHeight = ClientSize.Height;
        KeyPreview = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Icon = AppIcon.Create();

        BuildRows();
    }

    private enum RowKind
    {
        Radio,
        Check,
        Button,
        Choice,
    }

    /// <summary>The language codes offered by the dropdown, in display order.</summary>
    public IReadOnlyList<string> LanguageOptions => L.LanguageCodes;

    /// <summary>True while the language dropdown list is open.</summary>
    public bool LanguageListOpen => _languageOpen;

    /// <summary>True while the Markdown compatibility dropdown list is open.</summary>
    public bool ProfileListOpen => _profileOpen;

    /// <summary>True while the theme dropdown list is open.</summary>
    public bool ThemeListOpen => _themeOpen;

    public IReadOnlyList<string> ThemeOptions => ThemeOptionCodes;

    public string ThemeMode { get; private set; }

    public KeyMap? KeyMapResult => _keyMap;

    public bool OpenInNewWindow { get; private set; }

    public bool RememberLastMode { get; private set; }

    public bool ShowOutline { get; private set; }

    public string WidthMode { get; private set; }

    public string Language { get; private set; }

    public string MarkdownProfile { get; private set; }

    public IReadOnlyList<string> ProfileOptions => MdViewer.Core.Markdown.MarkdownProfiles.Names;

    private float Dpi => DeviceDpi / 96f;

    private Palette Colors => _theme.Colors;

    /// <summary>Test hook: picks a language the same way the dropdown list does.</summary>
    public void ChooseLanguage(string code)
    {
        string normalized = L.NormalizeLanguage(code);
        if (!L.LanguageCodes.Contains(normalized))
        {
            normalized = "auto";
        }

        Language = normalized;
        _rows.First(r => r.Id == "language").Text = L.LanguageName(Language);
        if (_languageOpen)
        {
            SetLanguageOpen(false);
        }

        Invalidate();
    }

    /// <summary>Test hook: opens the language dropdown list.</summary>
    public void OpenLanguageList() => SetLanguageOpen(true);

    /// <summary>Test hook: opens the Markdown compatibility dropdown list.</summary>
    public void OpenProfileList() => SetProfileOpen(true);

    /// <summary>Test hook: opens the theme dropdown list.</summary>
    public void OpenThemeList() => SetThemeOpen(true);

    /// <summary>Test hook: picks a theme from the dropdown list.</summary>
    public void ChooseTheme(string mode)
    {
        ThemeMode = NormalizeTheme(mode);
        Row? row = _rows.FirstOrDefault(r => r.Id == "theme");
        if (row is not null)
        {
            row.Text = ThemeText();
        }

        if (_themeOpen)
        {
            SetThemeOpen(false);
        }

        Invalidate();
    }

    /// <summary>Test hook: picks a Markdown profile from the dropdown list.</summary>
    public void ChooseProfile(string code)
    {
        MarkdownProfile = MdViewer.Core.Markdown.MarkdownProfiles.Normalize(code);
        Row? row = _rows.FirstOrDefault(r => r.Id == "profile");
        if (row is not null)
        {
            row.Text = ProfileText();
        }

        if (_profileOpen)
        {
            SetProfileOpen(false);
        }

        Invalidate();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        WindowChrome.Apply(Handle, _theme.IsDark, Colors.Surface, Colors.Text);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(Colors.Surface);

        float margin = S(24f);
        float y = margin;

        y = DrawCard(g, margin, y, L.T("prefs.files"), ["tabs", "window"], S(96f));
        y = DrawHint(g, margin, y, L.T("prefs.filesHint"));
        y += S(10f);
        y = DrawCard(g, margin, y, L.T("prefs.width"), ["w-full", "w-75", "w-50"], S(112f));
        y = DrawCard(g, margin, y, L.T("prefs.view"), ["remember", "outline"], S(80f));
        y = DrawCard(g, margin, y, L.T("prefs.theme"), ["theme"], S(66f));
        y = DrawCard(g, margin, y, L.T("prefs.profile"), ["profile"], S(66f));
        y = DrawCard(g, margin, y, L.T("prefs.language"), ["language"], S(66f));

        LayoutButtons(g, margin);
        DrawThemeList(g);
        DrawProfileList(g);
        DrawLanguageList(g);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_themeOpen)
        {
            int option = ThemeOptionAt(e.Location);
            if (option != _themeHover)
            {
                _themeHover = option;
                Invalidate();
            }

            Cursor = option >= 0 || RowAt(e.Location)?.Id == "theme" ? Cursors.Hand : Cursors.Default;
            base.OnMouseMove(e);
            return;
        }

        if (_profileOpen)
        {
            int option = ProfileOptionAt(e.Location);
            if (option != _profileHover)
            {
                _profileHover = option;
                Invalidate();
            }

            Cursor = option >= 0 || RowAt(e.Location)?.Id == "profile" ? Cursors.Hand : Cursors.Default;
            base.OnMouseMove(e);
            return;
        }

        if (_languageOpen)
        {
            int option = LanguageOptionAt(e.Location);
            if (option != _languageHover)
            {
                _languageHover = option;
                Invalidate();
            }

            Cursor = option >= 0 || RowAt(e.Location)?.Id == "language" ? Cursors.Hand : Cursors.Default;
            base.OnMouseMove(e);
            return;
        }

        Row? row = RowAt(e.Location);
        int index = row is null ? -1 : _rows.IndexOf(row);
        if (index != _hover)
        {
            _hover = index;
            Cursor = row is not null ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = -1;
        _languageHover = -1;
        _profileHover = -1;
        _themeHover = -1;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (_themeOpen)
        {
            int option = ThemeOptionAt(e.Location);
            if (option >= 0)
            {
                ChooseTheme(ThemeOptionCodes[option]);
                return;
            }

            SetThemeOpen(false);
            return;
        }

        if (_profileOpen)
        {
            int option = ProfileOptionAt(e.Location);
            if (option >= 0)
            {
                ChooseProfile(ProfileOptions[option]);
                return;
            }

            // Any click outside the list closes it, as a real dropdown does; the click is
            // consumed so it cannot toggle an item hidden behind the open list.
            SetProfileOpen(false);
            return;
        }

        if (_languageOpen)
        {
            int option = LanguageOptionAt(e.Location);
            if (option >= 0)
            {
                ChooseLanguage(L.LanguageCodes[option]);
                return;
            }

            // Any click outside the list closes it, as a real dropdown does; the click is
            // consumed so it cannot toggle an item hidden behind the open list.
            SetLanguageOpen(false);
            return;
        }

        Row? row = RowAt(e.Location);
        if (row is not null)
        {
            _focus = _rows.IndexOf(row);
            Activate(row);
            return;
        }

        base.OnMouseDown(e);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_themeOpen)
        {
            switch (keyData)
            {
                case Keys.Escape:
                    SetThemeOpen(false);
                    return true;

                case Keys.Up:
                    MoveThemeHover(-1);
                    return true;

                case Keys.Down:
                    MoveThemeHover(1);
                    return true;

                case Keys.Enter or Keys.Space:
                    if (_themeHover >= 0 && _themeHover < ThemeOptionCodes.Length)
                    {
                        ChooseTheme(ThemeOptionCodes[_themeHover]);
                    }
                    else
                    {
                        SetThemeOpen(false);
                    }

                    return true;

                case Keys.Tab or Keys.Shift | Keys.Tab:
                    SetThemeOpen(false);
                    MoveFocus(keyData == (Keys.Shift | Keys.Tab) ? -1 : 1);
                    return true;
            }

            return true;
        }

        if (_profileOpen)
        {
            switch (keyData)
            {
                case Keys.Escape:
                    SetProfileOpen(false);
                    return true;

                case Keys.Up:
                    MoveProfileHover(-1);
                    return true;

                case Keys.Down:
                    MoveProfileHover(1);
                    return true;

                case Keys.Enter or Keys.Space:
                    if (_profileHover >= 0 && _profileHover < ProfileOptions.Count)
                    {
                        ChooseProfile(ProfileOptions[_profileHover]);
                    }
                    else
                    {
                        SetProfileOpen(false);
                    }

                    return true;

                case Keys.Tab or Keys.Shift | Keys.Tab:
                    SetProfileOpen(false);
                    MoveFocus(keyData == (Keys.Shift | Keys.Tab) ? -1 : 1);
                    return true;
            }

            return true;
        }

        if (_languageOpen)
        {
            switch (keyData)
            {
                case Keys.Escape:
                    SetLanguageOpen(false);
                    return true;

                case Keys.Up:
                    MoveLanguageHover(-1);
                    return true;

                case Keys.Down:
                    MoveLanguageHover(1);
                    return true;

                case Keys.Enter or Keys.Space:
                    if (_languageHover >= 0 && _languageHover < L.LanguageCodes.Length)
                    {
                        ChooseLanguage(L.LanguageCodes[_languageHover]);
                    }
                    else
                    {
                        SetLanguageOpen(false);
                    }

                    return true;

                case Keys.Tab or Keys.Shift | Keys.Tab:
                    SetLanguageOpen(false);
                    MoveFocus(keyData == (Keys.Shift | Keys.Tab) ? -1 : 1);
                    return true;
            }

            return true;
        }

        switch (keyData)
        {
            case Keys.Escape:
                DialogResult = DialogResult.Cancel;
                Close();
                return true;

            case Keys.Enter:
                if (_focus >= 0 && _rows[_focus].Kind == RowKind.Choice)
                {
                    OpenChoice(_rows[_focus]);
                    return true;
                }

                Activate(_rows.First(r => r.Id == (_focus >= 0 && _rows[_focus].Id is "cancel" ? "cancel" : "ok")));
                return true;

            case Keys.Down or Keys.Tab:
                if (keyData == Keys.Down && _focus >= 0 && _rows[_focus].Kind == RowKind.Choice)
                {
                    OpenChoice(_rows[_focus]);
                    return true;
                }

                MoveFocus(1);
                return true;

            case Keys.Up or Keys.Shift | Keys.Tab:
                MoveFocus(-1);
                return true;

            case Keys.Space:
                if (_focus >= 0)
                {
                    if (_rows[_focus].Kind == RowKind.Choice)
                    {
                        OpenChoice(_rows[_focus]);
                    }
                    else
                    {
                        Activate(_rows[_focus]);
                    }
                }

                return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    private static string Normalize(string? mode) => mode switch
    {
        "75" => "75",
        "50" => "50",
        _ => "full",
    };

    private void OpenChoice(Row row)
    {
        if (row.Id == "theme")
        {
            SetThemeOpen(true);
        }
        else if (row.Id == "profile")
        {
            SetProfileOpen(true);
        }
        else if (row.Id == "language")
        {
            SetLanguageOpen(true);
        }
    }

    private static string NormalizeTheme(string? mode) => mode?.Trim().ToLowerInvariant() switch
    {
        "light" => "light",
        "dark" => "dark",
        _ => "auto",
    };

    private static string ThemeLabel(string code) => L.T("menu.theme." + code);

    private string ThemeText() => ThemeLabel(ThemeMode);

    private string ProfileText() => L.T("profile." + MarkdownProfile);

    private float S(float value) => value * _theme.Scale * Dpi;

    private Font Ui(float size, FontStyle style = FontStyle.Regular) => _fonts.UiFont(size * _theme.Scale, style);

    private string LanguageText() => L.LanguageName(Language);

    private void BuildRows()
    {
        _rows.Clear();
        _rows.Add(new Row { Id = "tabs", Kind = RowKind.Radio, Text = L.T("prefs.tabs"), Checked = !OpenInNewWindow });
        _rows.Add(new Row { Id = "window", Kind = RowKind.Radio, Text = L.T("prefs.newWindow"), Checked = OpenInNewWindow });
        _rows.Add(new Row { Id = "w-full", Kind = RowKind.Radio, Text = L.T("width.full"), Checked = WidthMode == "full" });
        _rows.Add(new Row { Id = "w-75", Kind = RowKind.Radio, Text = L.T("width.75"), Checked = WidthMode == "75" });
        _rows.Add(new Row { Id = "w-50", Kind = RowKind.Radio, Text = L.T("width.50"), Checked = WidthMode == "50" });
        _rows.Add(new Row { Id = "remember", Kind = RowKind.Check, Text = L.T("prefs.rememberMode"), Checked = RememberLastMode });
        _rows.Add(new Row { Id = "outline", Kind = RowKind.Check, Text = L.T("prefs.outline"), Checked = ShowOutline });
        _rows.Add(new Row { Id = "theme", Kind = RowKind.Choice, Text = ThemeText() });
        _rows.Add(new Row { Id = "profile", Kind = RowKind.Choice, Text = ProfileText() });
        _rows.Add(new Row { Id = "language", Kind = RowKind.Choice, Text = LanguageText() });
        _rows.Add(new Row { Id = "bindings", Kind = RowKind.Button, Text = L.T("menu.keyBindings") });
        _rows.Add(new Row { Id = "ok", Kind = RowKind.Button, Text = L.T("prefs.ok"), IsPrimary = true });
        _rows.Add(new Row { Id = "cancel", Kind = RowKind.Button, Text = L.T("prefs.cancel") });
    }

    private float DrawCard(Graphics g, float margin, float top, string title, string[] ids, float height)
    {
        var card = new RectangleF(margin, top, ClientSize.Width - (margin * 2f), height);
        using (var path = PaintContext.RoundedPath(card, S(10f)))
        using (var fill = new SolidBrush(Colors.Canvas))
        using (var border = new Pen(Colors.Border, MathF.Max(1f, S(1f))))
        {
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }

        g.DrawString(title, Ui(11.2f, FontStyle.Bold), new SolidBrush(Colors.TextFaint), card.Left + S(14f), card.Top + S(10f));

        float rowTop = card.Top + S(32f);
        foreach (string id in ids)
        {
            Row row = _rows.First(r => r.Id == id);
            float rowHeight = row.Kind == RowKind.Choice ? S(ChoiceRowHeight) : S(24f);
            row.Bounds = new RectangleF(card.Left + S(14f), rowTop, card.Width - S(28f), rowHeight);
            if (row.Kind == RowKind.Choice)
            {
                DrawChoice(g, row);
            }
            else
            {
                DrawMarker(g, row);
                g.DrawString(row.Text, Ui(12.4f), new SolidBrush(Colors.Text), row.Bounds.Left + S(24f), rowTop + S(3f));
            }

            rowTop += rowHeight + S(2f);
        }

        return card.Bottom + S(8f);
    }

    private void DrawChoice(Graphics g, Row row)
    {
        bool focused = _focus >= 0 && ReferenceEquals(_rows[_focus], row);
        bool hover = _hover >= 0 && ReferenceEquals(_rows[_hover], row);
        bool open = row.Id switch
        {
            "theme" => _themeOpen,
            "profile" => _profileOpen,
            _ => _languageOpen,
        };
        using (var path = PaintContext.RoundedPath(row.Bounds, S(7f)))
        using (var fill = new SolidBrush(_theme.IsDark ? Colors.Elevated : Colors.Surface))
        using (var border = new Pen(
                   open || focused ? Colors.Accent : hover ? Colors.BorderStrong : Colors.Border,
                   MathF.Max(1f, S(1.2f))))
        {
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }

        Font font = Ui(12.2f);
        string choiceText = row.Id switch
        {
            "theme" => ThemeText(),
            "profile" => ProfileText(),
            _ => L.LanguageName(Language),
        };
        string label = FitText(choiceText, font, row.Bounds.Width - S(44f));
        float y = row.Bounds.Top + ((row.Bounds.Height - _fonts.Metrics(font).LineSpacing) / 2f);
        using (var textBrush = new SolidBrush(Colors.Text))
        {
            g.DrawString(label, font, textBrush, row.Bounds.Left + S(10f), y);
        }

        float cx = row.Bounds.Right - S(18f);
        float cy = row.Bounds.Top + (row.Bounds.Height / 2f);
        using var chevron = new Pen(open ? Colors.Accent : Colors.TextMuted, MathF.Max(1.2f, S(1.6f)))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };
        g.DrawLines(
            chevron,
            [
            new PointF(cx - S(4.5f), cy - S(2.2f)),
            new PointF(cx, cy + S(2.5f)),
            new PointF(cx + S(4.5f), cy - S(2.2f)),
            ]);
    }

    private RectangleF ThemeListBounds()
    {
        Row row = _rows.First(r => r.Id == "theme");
        float height = (S(OptionHeight) * ThemeOptionCodes.Length) + S(6f);
        return new RectangleF(row.Bounds.Left, row.Bounds.Bottom + S(4f), row.Bounds.Width, height);
    }

    private RectangleF ThemeOptionBounds(int index)
    {
        Row row = _rows.First(r => r.Id == "theme");
        float top = row.Bounds.Bottom + S(4f) + S(3f) + (index * S(OptionHeight));
        return new RectangleF(row.Bounds.Left + S(3f), top, row.Bounds.Width - S(6f), S(OptionHeight));
    }

    private int ThemeOptionAt(Point point)
    {
        if (!_themeOpen)
        {
            return -1;
        }

        for (int i = 0; i < ThemeOptionCodes.Length; i++)
        {
            if (ThemeOptionBounds(i).Contains(point))
            {
                return i;
            }
        }

        return -1;
    }

    private void DrawThemeList(Graphics g)
    {
        if (!_themeOpen)
        {
            return;
        }

        RectangleF list = ThemeListBounds();
        using (var path = PaintContext.RoundedPath(list, S(8f)))
        using (var fill = new SolidBrush(_theme.IsDark ? Colors.Elevated : Colors.Surface))
        using (var border = new Pen(Colors.BorderStrong, MathF.Max(1f, S(1.2f))))
        {
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }

        Font font = Ui(12.2f);
        for (int i = 0; i < ThemeOptionCodes.Length; i++)
        {
            string code = ThemeOptionCodes[i];
            RectangleF item = ThemeOptionBounds(i);
            bool selected = code == ThemeMode;
            bool hovered = i == _themeHover;
            if (selected || hovered)
            {
                using var path = PaintContext.RoundedPath(item, S(6f));
                using var fill = new SolidBrush(selected ? Colors.AccentSoft : Colors.Hover);
                g.FillPath(fill, path);
            }

            Color color = selected ? Colors.Accent : Colors.Text;
            string label = FitText(ThemeLabel(code), font, item.Width - S(36f));
            float y = item.Top + ((item.Height - _fonts.Metrics(font).LineSpacing) / 2f);
            using (var textBrush = new SolidBrush(color))
            {
                g.DrawString(label, font, textBrush, item.Left + S(10f), y);
            }

            if (selected)
            {
                using var tick = new Pen(Colors.Accent, MathF.Max(1.4f, S(1.8f))) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                float tx = item.Right - S(20f);
                float ty = item.Top + (item.Height / 2f);
                g.DrawLines(
                    tick,
                    [
                    new PointF(tx, ty),
                    new PointF(tx + S(4f), ty + S(4.5f)),
                    new PointF(tx + S(11f), ty - S(4.5f)),
                    ]);
            }
        }
    }

    private RectangleF ProfileListBounds()
    {
        Row row = _rows.First(r => r.Id == "profile");
        float height = (S(OptionHeight) * ProfileOptions.Count) + S(6f);
        return new RectangleF(row.Bounds.Left, row.Bounds.Bottom + S(4f), row.Bounds.Width, height);
    }

    private RectangleF ProfileOptionBounds(int index)
    {
        Row row = _rows.First(r => r.Id == "profile");
        float top = row.Bounds.Bottom + S(4f) + S(3f) + (index * S(OptionHeight));
        return new RectangleF(row.Bounds.Left + S(3f), top, row.Bounds.Width - S(6f), S(OptionHeight));
    }

    private int ProfileOptionAt(Point point)
    {
        if (!_profileOpen)
        {
            return -1;
        }

        for (int i = 0; i < ProfileOptions.Count; i++)
        {
            if (ProfileOptionBounds(i).Contains(point))
            {
                return i;
            }
        }

        return -1;
    }

    private void DrawProfileList(Graphics g)
    {
        if (!_profileOpen)
        {
            return;
        }

        RectangleF list = ProfileListBounds();
        using (var path = PaintContext.RoundedPath(list, S(8f)))
        using (var fill = new SolidBrush(_theme.IsDark ? Colors.Elevated : Colors.Surface))
        using (var border = new Pen(Colors.BorderStrong, MathF.Max(1f, S(1.2f))))
        {
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }

        Font font = Ui(12.2f);
        for (int i = 0; i < ProfileOptions.Count; i++)
        {
            string code = ProfileOptions[i];
            RectangleF item = ProfileOptionBounds(i);
            bool selected = code == MarkdownProfile;
            bool hovered = i == _profileHover;
            if (selected || hovered)
            {
                using var path = PaintContext.RoundedPath(item, S(6f));
                using var fill = new SolidBrush(selected ? Colors.AccentSoft : Colors.Hover);
                g.FillPath(fill, path);
            }

            Color color = selected ? Colors.Accent : Colors.Text;
            string label = FitText(L.T("profile." + code), font, item.Width - S(36f));
            float y = item.Top + ((item.Height - _fonts.Metrics(font).LineSpacing) / 2f);
            using (var textBrush = new SolidBrush(color))
            {
                g.DrawString(label, font, textBrush, item.Left + S(10f), y);
            }

            if (selected)
            {
                using var tick = new Pen(Colors.Accent, MathF.Max(1.4f, S(1.8f))) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                float tx = item.Right - S(20f);
                float ty = item.Top + (item.Height / 2f);
                g.DrawLines(
                    tick,
                    [
                    new PointF(tx, ty),
                    new PointF(tx + S(4f), ty + S(4.5f)),
                    new PointF(tx + S(11f), ty - S(4.5f)),
                    ]);
            }
        }
    }

    private RectangleF LanguageListBounds()
    {
        Row row = _rows.First(r => r.Id == "language");
        float height = (S(OptionHeight) * L.LanguageCodes.Length) + S(6f);
        return new RectangleF(row.Bounds.Left, row.Bounds.Bottom + S(4f), row.Bounds.Width, height);
    }

    private RectangleF LanguageOptionBounds(int index)
    {
        Row row = _rows.First(r => r.Id == "language");
        float top = row.Bounds.Bottom + S(4f) + S(3f) + (index * S(OptionHeight));
        return new RectangleF(row.Bounds.Left + S(3f), top, row.Bounds.Width - S(6f), S(OptionHeight));
    }

    private int LanguageOptionAt(Point point)
    {
        if (!_languageOpen)
        {
            return -1;
        }

        for (int i = 0; i < L.LanguageCodes.Length; i++)
        {
            if (LanguageOptionBounds(i).Contains(point))
            {
                return i;
            }
        }

        return -1;
    }

    private void DrawLanguageList(Graphics g)
    {
        if (!_languageOpen)
        {
            return;
        }

        RectangleF list = LanguageListBounds();
        using (var path = PaintContext.RoundedPath(list, S(8f)))
        using (var fill = new SolidBrush(_theme.IsDark ? Colors.Elevated : Colors.Surface))
        using (var border = new Pen(Colors.BorderStrong, MathF.Max(1f, S(1.2f))))
        {
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }

        Font font = Ui(12.2f);
        for (int i = 0; i < L.LanguageCodes.Length; i++)
        {
            string code = L.LanguageCodes[i];
            RectangleF item = LanguageOptionBounds(i);
            bool selected = code == Language;
            bool hovered = i == _languageHover;
            if (selected || hovered)
            {
                using var path = PaintContext.RoundedPath(item, S(6f));
                using var fill = new SolidBrush(selected ? Colors.AccentSoft : Colors.Hover);
                g.FillPath(fill, path);
            }

            Color color = selected ? Colors.Accent : Colors.Text;
            string label = FitText(L.LanguageName(code), font, item.Width - S(36f));
            float y = item.Top + ((item.Height - _fonts.Metrics(font).LineSpacing) / 2f);
            using (var textBrush = new SolidBrush(color))
            {
                g.DrawString(label, font, textBrush, item.Left + S(10f), y);
            }

            if (selected)
            {
                using var tick = new Pen(Colors.Accent, MathF.Max(1.4f, S(1.8f))) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                float tx = item.Right - S(20f);
                float ty = item.Top + (item.Height / 2f);
                g.DrawLines(
                    tick,
                    [
                    new PointF(tx, ty),
                    new PointF(tx + S(4f), ty + S(4.5f)),
                    new PointF(tx + S(11f), ty - S(4.5f)),
                    ]);
            }
        }
    }

    private string FitText(string text, Font font, float maxWidth)
    {
        if (string.IsNullOrEmpty(text) || maxWidth <= 0f)
        {
            return string.Empty;
        }

        if (_fonts.Measure(text, font) <= maxWidth)
        {
            return text;
        }

        string trimmed = text;
        while (trimmed.Length > 1 && _fonts.Measure(trimmed + "…", font) > maxWidth)
        {
            trimmed = trimmed[..^1];
        }

        return trimmed + "…";
    }

    private void SetLanguageOpen(bool open)
    {
        if (_languageOpen == open)
        {
            return;
        }

        if (open)
        {
            SetProfileOpen(false);
            SetThemeOpen(false);
        }

        _languageOpen = open;
        _languageHover = open ? Math.Max(0, Array.IndexOf(L.LanguageCodes, Language)) : -1;
        int extra = open
            ? (int)Math.Ceiling((S(OptionHeight) * L.LanguageCodes.Length) + S(14f))
            : 0;
        int targetHeight = _baseClientHeight + extra;
        if (open && IsHandleCreated)
        {
            Screen screen = Screen.FromControl(this);
            int chrome = Height - ClientSize.Height;
            int bottom = Top + targetHeight + chrome;
            if (bottom > screen.WorkingArea.Bottom)
            {
                Top = Math.Max(screen.WorkingArea.Top, screen.WorkingArea.Bottom - targetHeight - chrome);
            }
        }

        ClientSize = new Size(ClientSize.Width, targetHeight);
        Invalidate();
    }

    private void SetProfileOpen(bool open)
    {
        if (_profileOpen == open)
        {
            return;
        }

        if (open)
        {
            SetLanguageOpen(false);
            SetThemeOpen(false);
        }

        _profileOpen = open;
        int selected = 0;
        for (int i = 0; i < ProfileOptions.Count; i++)
        {
            if (ProfileOptions[i] == MarkdownProfile)
            {
                selected = i;
                break;
            }
        }

        _profileHover = open ? selected : -1;
        Invalidate();
    }

    private void SetThemeOpen(bool open)
    {
        if (_themeOpen == open)
        {
            return;
        }

        if (open)
        {
            SetLanguageOpen(false);
            SetProfileOpen(false);
        }

        _themeOpen = open;
        _themeHover = open ? Math.Max(0, Array.IndexOf(ThemeOptionCodes, ThemeMode)) : -1;
        Invalidate();
    }

    private void MoveThemeHover(int delta)
    {
        int count = ThemeOptionCodes.Length;
        if (_themeHover < 0)
        {
            _themeHover = Math.Max(0, Array.IndexOf(ThemeOptionCodes, ThemeMode));
        }
        else
        {
            _themeHover = (_themeHover + delta + count) % count;
        }

        Invalidate();
    }

    private void MoveProfileHover(int delta)
    {
        int count = ProfileOptions.Count;
        if (count == 0)
        {
            return;
        }

        if (_profileHover < 0)
        {
            _profileHover = 0;
        }
        else
        {
            _profileHover = (_profileHover + delta + count) % count;
        }

        Invalidate();
    }

    private void MoveLanguageHover(int delta)
    {
        int count = L.LanguageCodes.Length;
        if (_languageHover < 0)
        {
            _languageHover = Math.Max(0, Array.IndexOf(L.LanguageCodes, Language));
        }
        else
        {
            _languageHover = (_languageHover + delta + count) % count;
        }

        Invalidate();
    }

    private float DrawHint(Graphics g, float margin, float top, string text)
    {
        float width = ClientSize.Width - (margin * 2f) - S(28f);
        using var format = new StringFormat { FormatFlags = StringFormatFlags.LineLimit };
        SizeF size = g.MeasureString(text, Ui(11f), new SizeF(width, S(400f)), format);
        using var brush = new SolidBrush(Colors.TextMuted);
        var box = new RectangleF(margin + S(14f), top + S(2f), width, size.Height + S(4f));
        g.DrawString(text, Ui(11f), brush, box, format);
        return top + size.Height + S(6f);
    }

    private void LayoutButtons(Graphics g, float margin)
    {
        float bottom = ClientSize.Height - margin - S(28f);
        float x = ClientSize.Width - margin - S(92f);
        Row cancel = _rows.First(r => r.Id == "cancel");
        Row ok = _rows.First(r => r.Id == "ok");
        Row bindings = _rows.First(r => r.Id == "bindings");
        cancel.Bounds = new RectangleF(x, bottom, S(92f), S(28f));
        ok.Bounds = new RectangleF(x - S(100f), bottom, S(92f), S(28f));
        bindings.Bounds = new RectangleF(margin, bottom, S(250f), S(28f));
        DrawButton(g, bindings);
        DrawButton(g, ok);
        DrawButton(g, cancel);
    }

    private void DrawMarker(Graphics g, Row row)
    {
        float size = S(14f);
        var box = new RectangleF(row.Bounds.Left + S(2f), row.Bounds.Top + ((row.Bounds.Height - size) / 2f), size, size);
        bool focused = _focus >= 0 && ReferenceEquals(_rows[_focus], row);

        if (row.Kind == RowKind.Check)
        {
            using var path = PaintContext.RoundedPath(box, S(3f));
            using var fill = new SolidBrush(row.Checked ? Colors.Accent : Colors.Surface);
            using var pen = new Pen(focused ? Colors.Accent : Colors.Border, MathF.Max(1f, S(1.2f)));
            g.FillPath(fill, path);
            g.DrawPath(pen, path);
            if (row.Checked)
            {
                using var tick = new Pen(Colors.Surface, MathF.Max(1.4f, S(1.8f))) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawLines(
                    tick,
                    [
                    new PointF(box.Left + (size * 0.24f), box.Top + (size * 0.52f)),
                    new PointF(box.Left + (size * 0.44f), box.Top + (size * 0.72f)),
                    new PointF(box.Left + (size * 0.78f), box.Top + (size * 0.28f)),
                    ]);
            }

            return;
        }

        using var ring = new Pen(focused || row.Checked ? Colors.Accent : Colors.Border, MathF.Max(1.2f, S(1.4f)));
        g.DrawEllipse(ring, box);
        if (row.Checked)
        {
            using var dot = new SolidBrush(Colors.Accent);
            g.FillEllipse(dot, box.Left + (size * 0.28f), box.Top + (size * 0.28f), size * 0.44f, size * 0.44f);
        }
    }

    private void DrawButton(Graphics g, Row row)
    {
        bool primary = row.IsPrimary;
        bool hovered = _hover >= 0 && ReferenceEquals(_rows[_hover], row);
        bool focused = _focus >= 0 && ReferenceEquals(_rows[_focus], row);

        Color fill = primary
            ? (hovered ? ControlPaint.Light(Colors.Accent, 0.22f) : Colors.Accent)
            : (hovered ? Colors.Hover : Colors.Surface);
        Color text = primary ? Colors.AccentText : Colors.Text;
        Color border = focused ? Colors.Accent : Colors.Border;

        using (var path = PaintContext.RoundedPath(row.Bounds, S(8f)))
        using (var brush = new SolidBrush(fill))
        using (var pen = new Pen(border, MathF.Max(1f, S(1f))))
        {
            g.FillPath(brush, path);
            g.DrawPath(pen, path);
        }

        Font font = Ui(12.2f);
        SizeF size = g.MeasureString(row.Text, font);
        g.DrawString(
            row.Text,
            font,
            new SolidBrush(text),
            row.Bounds.Left + ((row.Bounds.Width - size.Width) / 2f),
            row.Bounds.Top + ((row.Bounds.Height - size.Height) / 2f));
    }

    private Row? RowAt(Point point)
    {
        foreach (Row row in _rows)
        {
            if (row.Bounds.Contains(point))
            {
                return row;
            }
        }

        return null;
    }

    private void Activate(Row row)
    {
        switch (row.Id)
        {
            case "tabs":
                OpenInNewWindow = false;
                break;
            case "window":
                OpenInNewWindow = true;
                break;
            case "w-full":
                WidthMode = "full";
                break;
            case "w-75":
                WidthMode = "75";
                break;
            case "w-50":
                WidthMode = "50";
                break;
            case "remember":
                RememberLastMode = !RememberLastMode;
                break;
            case "outline":
                ShowOutline = !ShowOutline;
                break;
            case "theme":
                SetThemeOpen(true);
                return;
            case "profile":
                SetProfileOpen(true);
                return;
            case "language":
                SetLanguageOpen(true);
                return;
            case "bindings":
                OpenKeyBindings();
                return;
            case "ok":
                DialogResult = DialogResult.OK;
                Close();
                return;
            case "cancel":
                DialogResult = DialogResult.Cancel;
                Close();
                return;
        }

        SyncRows();
        Invalidate();
    }

    private void SyncRows()
    {
        foreach (Row row in _rows)
        {
            row.Checked = row.Id switch
            {
                "tabs" => !OpenInNewWindow,
                "window" => OpenInNewWindow,
                "w-full" => WidthMode == "full",
                "w-75" => WidthMode == "75",
                "w-50" => WidthMode == "50",
                "remember" => RememberLastMode,
                "outline" => ShowOutline,
                "language" => row.Checked,
                _ => row.Checked,
            };
        }
    }

    private void OpenKeyBindings()
    {
        if (_keyMap is null)
        {
            return;
        }

        using var dialog = new KeyBindingsDialog(_keyMap, _theme);
        if (dialog.ShowDialog(this) == DialogResult.OK && dialog.ResultMap is not null)
        {
            _keyMap = KeyMap.FromJson(dialog.ResultMap.ToJson());
            Invalidate();
        }
    }

    private void MoveFocus(int delta)
    {
        _focus = _focus < 0
            ? 0
            : (_focus + delta + _rows.Count) % _rows.Count;
        Invalidate();
    }

    private sealed class Row
    {
        public required string Id { get; init; }
        public required RowKind Kind { get; init; }
        public string Text { get; set; } = string.Empty;
        public bool Checked { get; set; }
        public RectangleF Bounds { get; set; }
        public bool IsPrimary { get; init; }
    }
}
