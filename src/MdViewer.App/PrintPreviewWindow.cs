using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using MdViewer.Core.Markdown;
using MdViewer.Render.Rendering;
using MdViewer.Render.Text;
using MdViewer.Render.Theming;

namespace MdViewer.App;

/// <summary>
/// MD Viewer's own print preview and print settings. The Windows 11 system print
/// dialog shows “This app doesn't support print preview” for classic Win32
/// applications, so the pages are drawn here by the same <see cref="DocumentPrinter"/>
/// that prints them. The left pane carries the settings a system dialog offers:
/// printer choice, printer properties, page setup, orientation, paper size,
/// quality, tray, colour mode, duplex, copies, collation, page range and print to
/// file. The right pane shows the paginated pages.
/// </summary>
public sealed class PrintPreviewWindow : Form
{
    private readonly MarkdownDocument _document;

    private readonly Theme _theme;
    private readonly FontBook _fonts;
    private readonly bool _allowRemoteImages;
    private readonly string _title;
    private readonly PrintDocument _printDocument;
    private readonly DocumentPrinter _printer;
    private readonly List<string> _printers = [];
    private readonly List<PaperSize> _paperSizes = [];
    private readonly List<PaperSource> _paperSources = [];
    private readonly List<PrinterResolution> _resolutions = [];
    private List<Row> _rows = [];
    private PrintPageGeometry _geometry = PrintPageGeometry.Fallback;

    private int _pageIndex;
    private int _pageCount;
    private int _selectedPrinterIndex = -1;
    private int _orientationIndex;
    private int _paperIndex;
    private int _paperSourceIndex;
    private int _resolutionIndex;
    private int _colorMode;
    private int _duplexIndex;
    private bool _canDuplex;
    private bool _collate;
    private bool _printerDefaultColor = true;
    private bool _printToFile;
    private string _printFilePath = string.Empty;
    private ZoomMode _zoomMode = ZoomMode.FitPage;
    private float _scrollY;
    private bool _rangeSome;
    private string _focusField = string.Empty;
    private string _fromText = "1";
    private string _toText = "1";
    private string _copiesText = "1";
    private string _error = string.Empty;
    private string _hover = string.Empty;
    private string _openChoice = string.Empty;
    private int _choiceHover = -1;
    private int _choiceScroll;
    private float _sidebarScroll;
    private float _maxSidebarScroll;
    private Bitmap? _pageBitmap;

    private int _bitmapPage = -1;
    private Size _bitmapSize;
    private RectangleF _sidebarRect;

    private RectangleF _sidebarContentRect;
    private RectangleF _sidebarBottomRect;
    private RectangleF _previewRect;
    private RectangleF _toolbarRect;
    private RectangleF _viewport;
    private RectangleF _fromRect;
    private RectangleF _toRect;
    private RectangleF _copiesRect;
    private RectangleF _printRect;
    private RectangleF _closeRect;
    private RectangleF _prevRect;
    private RectangleF _nextRect;
    private RectangleF _pageLabelRect;
    private RectangleF _fitPageRect;
    private RectangleF _fitWidthRect;
    public PrintPreviewWindow(string? title, MarkdownDocument document, Theme theme, bool allowRemoteImages = false)
    {
        ArgumentNullException.ThrowIfNull(document);
        _document = document;
        _theme = theme;
        _allowRemoteImages = allowRemoteImages;
        _title = string.IsNullOrWhiteSpace(title) ? L.T("print.preview.title") : title.Trim();
        _fonts = new FontBook(DeviceDpi / 96f);
        _printer = new DocumentPrinter(document, theme, allowRemoteImages);
        _printDocument = new PrintDocument { DocumentName = _title };

        Text = L.T("print.preview.title") + " — " + _title;
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = true;
        ShowInTaskbar = false;
        Icon = AppIcon.Create();
        KeyPreview = true;
        BackColor = theme.Colors.Canvas;
        ForeColor = theme.Colors.Text;
        ClientSize = new Size((int)S(1080f), (int)S(760f));
        MinimumSize = new Size((int)S(820f), (int)S(560f));
        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw,
            true);

        LoadPrinters();
        RefreshPrinterCapabilities(resetPageSettings: true);
        UpdateGeometry(resetPage: true);
    }


    private enum ZoomMode
    {
        FitPage,
        FitWidth,
    }

    private enum RowKind
    {
        Section,
        Choice,
        Button,
        Check,
        Radio,
        Range,
        Number,
    }

    /// <summary>True once a print job was sent successfully.</summary>
    public bool Printed { get; private set; }

    /// <summary>Name of the printer the job was sent to.</summary>
    public string PrintedTo { get; private set; } = string.Empty;

    /// <summary>Number of pages in the current layout.</summary>
    public int PageCount => _pageCount;

    /// <summary>Current preview page, 1-based.</summary>
    public int CurrentPage => _pageCount <= 0 ? 0 : _pageIndex + 1;

    /// <summary>Last error shown in the sidebar (empty when there is none).</summary>
    public string PreviewError => _error;

    /// <summary>Installed printers offered by the dialog.</summary>
    public IReadOnlyList<string> Printers => _printers;

    /// <summary>Currently selected printer name.</summary>
    public string SelectedPrinter => SelectedPrinterName();

    /// <summary>Page geometry the preview was paginated with (1/100 inch units).</summary>
    public PrintPageGeometry Geometry => _geometry;

    /// <summary>True when the page is fitted to the pane width and can be scrolled vertically.</summary>
    public bool FitWidthMode
    {
        get
        {
            return _zoomMode == ZoomMode.FitWidth;
        }

        set
        {
            ZoomMode mode = value ? ZoomMode.FitWidth : ZoomMode.FitPage;
            if (_zoomMode == mode)
            {
                return;
            }

            _zoomMode = mode;
            _scrollY = 0f;
            Invalidate();
        }
    }

    /// <summary>True when printing is limited to a page range instead of the whole document.</summary>
    public bool RangeMode
    {
        get
        {
            return _rangeSome;
        }

        set
        {
            _rangeSome = value;
            _error = string.Empty;
            Invalidate();
        }
    }

    /// <summary>Landscape orientation selected in the dialog.</summary>
    public bool Landscape => _orientationIndex == 1;

    /// <summary>Number of paper sizes offered for the current printer.</summary>
    public int PaperSizeCount => _paperSizes.Count;

    /// <summary>Names of the paper sizes offered for the current printer.</summary>
    public IReadOnlyList<string> PaperSizeNames => [.. _paperSizes.Select(size => size.PaperName)];

    /// <summary>Number of resolutions offered for the current printer.</summary>
    public int ResolutionCount => _resolutions.Count;

    /// <summary>Colour mode: 0 auto, 1 colour, 2 black and white.</summary>
    public int ColorMode => _colorMode;

    /// <summary>Whether the selected printer supports duplex printing.</summary>
    public bool CanDuplex => _canDuplex;

    /// <summary>Duplex mode: 0 one-sided, 1 long edge, 2 short edge.</summary>
    public int DuplexMode => _duplexIndex;

    /// <summary>Whether copies are collated.</summary>
    public bool Collate
    {
        get
        {
            return _collate;
        }

        set
        {
            _collate = value;
            ApplyCollate();
            Invalidate();
        }
    }

    /// <summary>Whether the job goes to a file.</summary>
    public bool PrintToFile => _printToFile;

    /// <summary>Path used by print-to-file.</summary>
    public string PrintFilePath => _printFilePath;

    private float Dpi => DeviceDpi / 96f;

    private Palette Colors => _theme.Colors;

    private float SidebarWidth => MathF.Min(S(340f), MathF.Max(S(280f), ClientSize.Width * 0.32f));

    private float SidebarMargin => S(18f);

    /// <summary>Test hook: switches the orientation as the dialog's choice row does.</summary>
    public void SetLandscape(bool landscape)
    {
        ApplyChoice("orientation", landscape ? 1 : 0);
    }

    /// <summary>Test hook: selects a paper size by index as the dialog's choice row does.</summary>
    public void SelectPaperSize(int index)
    {
        if (index >= 0 && index < _paperSizes.Count)
        {
            ApplyChoice("paper", index);
        }
    }

    /// <summary>Test hook: sets the colour mode as the dialog's choice row does.</summary>
    public void SetColorMode(int mode)
    {
        if (mode is >= 0 and <= 2)
        {
            ApplyChoice("color", mode);
        }
    }

    /// <summary>Test hook: sets the duplex mode as the dialog's choice row does.</summary>
    public void SetDuplexMode(int mode)
    {
        if (_canDuplex && mode is >= 0 and <= 2)
        {
            ApplyChoice("duplex", mode);
        }
    }

    /// <summary>Test hook: turns print-to-file on with a path.</summary>
    public void SetPrintToFilePath(string path)
    {
        _printFilePath = path ?? string.Empty;
        _printToFile = true;
        ApplyPrintToFile();
        _error = string.Empty;
        Invalidate();
    }

    /// <summary>Test hook: scrolls the settings pane.</summary>
    public void ScrollSettings(float pixels)
    {
        LayoutChrome();
        _sidebarScroll = Math.Clamp(_sidebarScroll + pixels, 0f, _maxSidebarScroll);
        Invalidate();
    }

    public void NextPage() => GoToPage(CurrentPage + 1);

    public void PreviousPage() => GoToPage(CurrentPage - 1);

    /// <summary>Moves the preview to a 1-based page; values outside the document are clamped.</summary>
    public void GoToPage(int page)
    {
        if (_pageCount <= 0)
        {
            return;
        }

        int index = Math.Clamp(page - 1, 0, _pageCount - 1);
        if (index == _pageIndex)
        {
            return;
        }

        _pageIndex = index;
        _scrollY = 0f;
        Invalidate();
    }

    /// <summary>Test hook: enters a page range as the dialog's number fields would.</summary>
    public void SetPageRange(string from, string to)
    {
        _rangeSome = true;
        _fromText = from ?? string.Empty;
        _toText = to ?? string.Empty;
        _error = string.Empty;
        Invalidate();
    }

    /// <summary>
    /// Validates the range fields; on success returns the 1-based inclusive
    /// range to print (the whole document when “All pages” is selected).
    /// </summary>
    public bool TryValidateRange(out int from, out int to)
    {
        from = 1;
        to = Math.Max(1, _pageCount);
        if (!_rangeSome)
        {
            _error = string.Empty;
            return true;
        }

        bool parsedFrom = int.TryParse(_fromText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int first);
        bool parsedTo = int.TryParse(_toText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int last);
        if (!parsedFrom || !parsedTo || first < 1 || last < first || last > _pageCount)
        {
            _error = string.Format(CultureInfo.CurrentCulture, L.T("print.rangeInvalid"), _pageCount);
            Invalidate();
            return false;
        }

        from = first;
        to = last;
        _error = string.Empty;
        return true;
    }

    /// <summary>Test hook: applies a printer the way Page setup does after OK.</summary>
    public bool AdoptPrinter(string printerName)
    {
        if (string.IsNullOrWhiteSpace(printerName))
        {
            return false;
        }

        try
        {
            // The PrinterName setter stores the string without validating it, so a
            // phantom name would pollute the list and still look adopted.
            bool installed = false;
            foreach (string name in PrinterSettings.InstalledPrinters)
            {
                if (string.Equals(name, printerName, StringComparison.OrdinalIgnoreCase))
                {
                    installed = true;
                    break;
                }
            }

            if (!installed)
            {
                return false;
            }

            _printDocument.PrinterSettings.PrinterName = printerName;

            // DefaultPageSettings caches a PageSettings copy and does not follow a
            // PrinterName change; reset it so the preview matches the adopted device.
            _printDocument.DefaultPageSettings = new PageSettings(_printDocument.PrinterSettings);
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            return false;
        }

        ApplyPageSetupChanges();
        return string.Equals(SelectedPrinter, printerName, StringComparison.OrdinalIgnoreCase);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        WindowChrome.Apply(Handle, _theme.IsDark, _theme.Colors.Surface, _theme.Colors.Text);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        // A 150 % scaled dialog can be taller than a laptop screen; keep it usable.
        Rectangle work = Screen.FromControl(this).WorkingArea;
        int chromeW = Width - ClientSize.Width;
        int chromeH = Height - ClientSize.Height;
        int maxClientW = Math.Max((int)S(620f), work.Width - chromeW - (int)S(24f));
        int maxClientH = Math.Max((int)S(420f), work.Height - chromeH - (int)S(24f));
        if (ClientSize.Width > maxClientW || ClientSize.Height > maxClientH)
        {
            ClientSize = new Size(Math.Min(ClientSize.Width, maxClientW), Math.Min(ClientSize.Height, maxClientH));
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _pageBitmap?.Dispose();
            _pageBitmap = null;
            _printer.Dispose();
            _printDocument.Dispose();
        }

        base.Dispose(disposing);

        if (disposing)
        {
            _fonts.Dispose();
        }
    }

    // ------------------------------------------------------------------ painting
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        LayoutChrome();

        g.Clear(Colors.Canvas);
        DrawPreview(g);
        DrawToolbar(g);
        DrawSidebar(g);
        DrawSidebarBottom(g);
        DrawChoiceList(g);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        LayoutChrome();
        if (_openChoice.Length > 0)
        {
            int option = ChoiceOptionAt(e.Location);
            Row? openRow = OpenChoiceRow();
            bool overField = openRow is not null && (openRow.Field.Contains(e.Location) || openRow.Bounds.Contains(e.Location));
            int hover = option >= 0 ? option : -1;
            if (hover != _choiceHover)
            {
                _choiceHover = hover;
                Invalidate();
            }

            Cursor = option >= 0 || overField ? Cursors.Hand : Cursors.Default;
            base.OnMouseMove(e);
            return;
        }

        string hit = HitAt(e.Location);
        if (hit != _hover)
        {
            _hover = hit;
            Cursor = hit.Length == 0
                ? Cursors.Default
                : hit is "from" or "to" or "copies" ? Cursors.IBeam : Cursors.Hand;
            Invalidate();
        }

        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        bool changed = false;
        if (_hover.Length > 0)
        {
            _hover = string.Empty;
            changed = true;
        }

        if (_openChoice.Length > 0 && _choiceHover >= 0)
        {
            _choiceHover = -1;
            changed = true;
        }

        if (changed)
        {
            Invalidate();
        }

        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        LayoutChrome();
        if (e.Button != MouseButtons.Left)
        {
            base.OnMouseDown(e);
            return;
        }

        if (_openChoice.Length > 0)
        {
            int option = ChoiceOptionAt(e.Location);
            if (option >= 0)
            {
                ChooseChoiceOption(option);
            }
            else
            {
                CloseChoice();
            }

            base.OnMouseDown(e);
            return;
        }

        string hit = HitAt(e.Location);
        if (hit is not "from" and not "to" and not "copies")
        {
            _focusField = string.Empty;
        }

        switch (hit)
        {
            case "print":
                PrintNow();
                break;
            case "close":
                Close();
                break;
            case "prev":
                PreviousPage();
                break;
            case "next":
                NextPage();
                break;
            case "fitpage":
                FitWidthMode = false;
                break;
            case "fitwidth":
                FitWidthMode = true;
                break;
            case "pagesetup":
                ShowPageSetup();
                break;
            case "printerprops":
                ShowPrinterProperties();
                break;
            case "addprinter":
                OpenPrinterSettings();
                break;
            case "filepath":
                BrowseOutputFile();
                break;
            case "collate":
                _collate = !_collate;
                ApplyCollate();
                _error = string.Empty;
                Invalidate();
                break;
            case "printtofile":
                SetPrintToFile(!_printToFile);
                break;
            case "all":
                _rangeSome = false;
                _error = string.Empty;
                Invalidate();
                break;
            case "range":
                _rangeSome = true;
                _error = string.Empty;
                Invalidate();
                break;
            case "from":
                _rangeSome = true;
                _focusField = "from";
                _error = string.Empty;
                Invalidate();
                break;
            case "to":
                _rangeSome = true;
                _focusField = "to";
                _error = string.Empty;
                Invalidate();
                break;
            case "copies":
                _focusField = "copies";
                _error = string.Empty;
                Invalidate();
                break;
            case "printer":
            case "orientation":
            case "paper":
            case "color":
            case "duplex":
            case "source":
            case "resolution":
                OpenChoice(hit);
                break;
            default:
                ClearFocus();
                break;
        }

        base.OnMouseDown(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        LayoutChrome();
        if (_openChoice.Length > 0)
        {
            Row? row = OpenChoiceRow();
            if (row is not null && row.Options.Length > 0)
            {
                ChoiceListBounds(row, out int rows);
                int maxScroll = Math.Max(0, row.Options.Length - rows);
                if (maxScroll > 0)
                {
                    int next = Math.Clamp(_choiceScroll + (e.Delta > 0 ? -1 : 1), 0, maxScroll);
                    if (next != _choiceScroll)
                    {
                        _choiceScroll = next;
                        _choiceHover = Math.Clamp(
                            _choiceHover < 0 ? Math.Max(0, row.Selected) : _choiceHover,
                            _choiceScroll,
                            _choiceScroll + rows - 1);
                        Invalidate();
                    }
                }
            }

            return;
        }

        if (e.X < SidebarWidth)
        {
            ScrollSidebar(-e.Delta * Dpi * 0.5f);
            return;
        }

        if (_zoomMode == ZoomMode.FitWidth && _viewport.Contains(e.Location))
        {
            ScrollBy(-e.Delta * Dpi * 0.5f);
            return;
        }

        base.OnMouseWheel(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        LayoutChrome();
        if (_openChoice.Length > 0)
        {
            switch (e.KeyCode)
            {
                case Keys.Escape:
                    CloseChoice();
                    e.Handled = true;
                    return;
                case Keys.Up:
                    MoveChoiceHover(-1);
                    e.Handled = true;
                    return;
                case Keys.Down:
                    MoveChoiceHover(1);
                    e.Handled = true;
                    return;
                case Keys.Enter:
                    if (_choiceHover >= 0)
                    {
                        ChooseChoiceOption(_choiceHover);
                    }

                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    return;
            }
        }

        if (e.KeyCode == Keys.Escape)
        {
            DialogResult = DialogResult.Cancel;
            Close();
            e.Handled = true;
            return;
        }

        if (e.Control && e.KeyCode == Keys.P)
        {
            PrintNow();
            e.Handled = true;
            e.SuppressKeyPress = true;
            return;
        }

        if (_focusField.Length > 0)
        {
            switch (e.KeyCode)
            {
                case Keys.Left:
                case Keys.Right:
                case Keys.Home:
                case Keys.End:
                case Keys.PageUp:
                case Keys.PageDown:
                    e.Handled = true;
                    return;
                case Keys.Back:
                    RemoveDigit();
                    e.Handled = true;
                    return;
                case Keys.Up:
                    StepField(1);
                    e.Handled = true;
                    return;
                case Keys.Down:
                    StepField(-1);
                    e.Handled = true;
                    return;
                case Keys.Tab:
                    CycleField(e.Shift ? -1 : 1);
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    return;
                case Keys.Enter:
                    _focusField = string.Empty;
                    Invalidate();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    return;
            }
        }

        switch (e.KeyCode)
        {
            case Keys.Left:
            case Keys.PageUp:
                PreviousPage();
                e.Handled = true;
                return;
            case Keys.Right:
            case Keys.PageDown:
                NextPage();
                e.Handled = true;
                return;
            case Keys.Home:
                GoToPage(1);
                e.Handled = true;
                return;
            case Keys.End:
                GoToPage(_pageCount);
                e.Handled = true;
                return;
            case Keys.Enter:
                PrintNow();
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            case Keys.Up when _zoomMode == ZoomMode.FitWidth:
                ScrollBy(-S(48f));
                e.Handled = true;
                return;
            case Keys.Down when _zoomMode == ZoomMode.FitWidth:
                ScrollBy(S(48f));
                e.Handled = true;
                return;
        }

        base.OnKeyDown(e);
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        if (_openChoice.Length == 0 && _focusField.Length > 0 && char.IsDigit(e.KeyChar))
        {
            AppendDigit(e.KeyChar);
            e.Handled = true;
            return;
        }

        base.OnKeyPress(e);
    }

    [DllImport("winspool.drv", EntryPoint = "OpenPrinterW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool OpenPrinter(string printerName, out nint handle, nint defaults);

    [DllImport("winspool.drv", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ClosePrinter(nint handle);

    [DllImport("winspool.drv", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PrinterProperties(nint window, nint handle);

    // A driver can fail in more ways than InvalidPrinterException/Win32Exception: a
    // transient zero resolution surfaces as DivideByZeroException, and some drivers
    // throw ArgumentException/InvalidOperationException for unsupported options.
    private static bool IsPrinterFailure(Exception ex) =>
        ex is InvalidPrinterException
            or Win32Exception
            or ArithmeticException
            or ArgumentException
            or InvalidOperationException
            or NotSupportedException;

    // ------------------------------------------------------------------ rows & layout
    private static string ResolutionLabel(PrinterResolution resolution)
    {
        if (resolution.X > 0 && resolution.Y > 0)
        {
            return $"{resolution.X} × {resolution.Y} dpi";
        }

        return resolution.Kind switch
        {
            PrinterResolutionKind.High => L.T("print.qualityHigh"),
            PrinterResolutionKind.Medium => L.T("print.qualityMedium"),
            PrinterResolutionKind.Low => L.T("print.qualityLow"),
            PrinterResolutionKind.Draft => L.T("print.qualityDraft"),
            _ => L.T("print.qualityDefault"),
        };
    }

    private static string SourceLabel(PaperSource source) =>
        string.IsNullOrWhiteSpace(source.SourceName) ? source.Kind.ToString() : source.SourceName;

    private float S(float value) => value * _theme.Scale * Dpi;

    private Font Ui(float size, FontStyle style = FontStyle.Regular) => _fonts.UiFont(size * _theme.Scale, style);

    // ------------------------------------------------------------------ printer
    private string SelectedPrinterName() =>
        _selectedPrinterIndex >= 0 && _selectedPrinterIndex < _printers.Count
            ? _printers[_selectedPrinterIndex]
            : string.Empty;

    private void LoadPrinters()
    {
        try
        {
            foreach (string name in PrinterSettings.InstalledPrinters)
            {
                if (!string.IsNullOrWhiteSpace(name) && !_printers.Contains(name))
                {
                    _printers.Add(name);
                }
            }
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            // No spooler or no access: the preview still works on the A4 fallback page.
        }

        if (_printers.Count == 0)
        {
            _selectedPrinterIndex = -1;
            return;
        }

        string current = string.Empty;
        try
        {
            current = _printDocument.PrinterSettings.PrinterName;
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            current = string.Empty;
        }

        int index = _printers.FindIndex(name => string.Equals(name, current, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            index = 0;
        }

        _selectedPrinterIndex = index;
        TryApplyPrinter(_printers[index]);
    }

    /// <summary>
    /// Re-reads installed printers. Returns false when the selected printer
    /// disappeared and the fallback device could not be applied (the error stays set).
    /// </summary>
    private bool RefreshPrinters()
    {
        string current = SelectedPrinterName();
        var fresh = new List<string>();
        try
        {
            foreach (string name in PrinterSettings.InstalledPrinters)
            {
                if (!string.IsNullOrWhiteSpace(name) && !fresh.Contains(name))
                {
                    fresh.Add(name);
                }
            }
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            return true;
        }

        if (fresh.Count == 0)
        {
            return true;
        }

        _printers.Clear();
        _printers.AddRange(fresh);
        int index = _printers.FindIndex(name => string.Equals(name, current, StringComparison.OrdinalIgnoreCase));
        if (index >= 0)
        {
            _selectedPrinterIndex = index;
            return true;
        }

        // The previously selected printer is gone: apply the device now at that
        // position so the pane, the preview geometry and the print target stay in step.
        int fallback = Math.Clamp(_selectedPrinterIndex, 0, _printers.Count - 1);
        if (TryApplyPrinter(_printers[fallback]))
        {
            _selectedPrinterIndex = fallback;
            _error = string.Empty;
            RefreshPrinterCapabilities(resetPageSettings: true);
            UpdateGeometry(resetPage: false);
            return true;
        }

        // Do not show a device that could not be applied: no selection makes Print
        // refuse with "no printer" until the user picks one from the refreshed list.
        _selectedPrinterIndex = -1;
        SetError(string.Format(CultureInfo.CurrentCulture, L.T("print.printerUnavailable"), _printers[fallback]));
        return false;
    }

    private bool TryApplyPrinter(string name)
    {
        try
        {
            _printDocument.PrinterSettings.PrinterName = name;
            return true;
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            return false;
        }
    }

    private void RefreshPrinterCapabilities(bool resetPageSettings)
    {
        PrinterSettings settings = _printDocument.PrinterSettings;
        if (resetPageSettings)
        {
            try
            {
                _printDocument.DefaultPageSettings = new PageSettings(settings);
            }
            catch (Exception ex) when (IsPrinterFailure(ex))
            {
                // keep the previous page settings
            }
        }

        _paperSizes.Clear();
        try
        {
            foreach (PaperSize size in settings.PaperSizes)
            {
                _paperSizes.Add(size);
            }
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            // no printer capabilities available
        }

        if (_paperSizes.Count == 0)
        {
            try
            {
                _paperSizes.Add(_printDocument.DefaultPageSettings.PaperSize);
            }
            catch (Exception ex) when (IsPrinterFailure(ex))
            {
                // the A4 fallback geometry is used for preview
            }
        }

        _paperSources.Clear();
        try
        {
            foreach (PaperSource source in settings.PaperSources)
            {
                _paperSources.Add(source);
            }
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            // tray choice stays hidden
        }

        _resolutions.Clear();
        try
        {
            foreach (PrinterResolution resolution in settings.PrinterResolutions)
            {
                _resolutions.Add(resolution);
            }
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            // quality choice stays hidden
        }

        try
        {
            _canDuplex = settings.CanDuplex;
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            _canDuplex = false;
        }

        try
        {
            _duplexIndex = settings.Duplex switch
            {
                Duplex.Vertical => 1,
                Duplex.Horizontal => 2,
                _ => 0,
            };
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            _duplexIndex = 0;
        }

        try
        {
            _collate = settings.Collate;
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            _collate = false;
        }

        try
        {
            _printerDefaultColor = new PageSettings(settings).Color;
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            _printerDefaultColor = true;
        }

        _colorMode = 0;
        try
        {
            _orientationIndex = _printDocument.DefaultPageSettings.Landscape ? 1 : 0;
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            _orientationIndex = 0;
        }

        _paperIndex = FindPaperIndex();
        _paperSourceIndex = FindPaperSourceIndex();
        _resolutionIndex = FindResolutionIndex();
        _sidebarScroll = Math.Clamp(_sidebarScroll, 0f, Math.Max(0f, _maxSidebarScroll));
    }

    private int FindPaperIndex()
    {
        try
        {
            PaperSize current = _printDocument.DefaultPageSettings.PaperSize;
            for (int i = 0; i < _paperSizes.Count; i++)
            {
                if (_paperSizes[i].RawKind != 0 && _paperSizes[i].RawKind == current.RawKind)
                {
                    return i;
                }
            }

            for (int i = 0; i < _paperSizes.Count; i++)
            {
                if (string.Equals(_paperSizes[i].PaperName, current.PaperName, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            // fall through
        }

        return 0;
    }

    private int FindPaperSourceIndex()
    {
        try
        {
            PaperSource current = _printDocument.DefaultPageSettings.PaperSource;
            for (int i = 0; i < _paperSources.Count; i++)
            {
                if (_paperSources[i].RawKind == current.RawKind)
                {
                    return i;
                }
            }
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            // fall through
        }

        return 0;
    }

    private int FindResolutionIndex()
    {
        try
        {
            PrinterResolution current = _printDocument.DefaultPageSettings.PrinterResolution;
            for (int i = 0; i < _resolutions.Count; i++)
            {
                if (_resolutions[i].Kind == current.Kind
                    && _resolutions[i].X == current.X
                    && _resolutions[i].Y == current.Y)
                {
                    return i;
                }
            }
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            // fall through
        }

        return 0;
    }

    private void UpdateGeometry(bool resetPage)
    {
        _geometry = PrintPageGeometry.Resolve(_printDocument.DefaultPageSettings);
        _pageCount = _printer.Prepare(_geometry.MarginBounds);
        if (resetPage)
        {
            _pageIndex = 0;
        }

        _pageIndex = Math.Clamp(_pageIndex, 0, Math.Max(0, _pageCount - 1));
        _scrollY = 0f;
        ClearPageBitmap();

        if (resetPage)
        {
            _fromText = "1";
            _toText = Math.Max(1, _pageCount).ToString(CultureInfo.InvariantCulture);
        }
        else
        {
            NormalizeRangeTexts();
        }

        Invalidate();
    }

    private void NormalizeRangeTexts()
    {
        int count = Math.Max(1, _pageCount);
        int from = int.TryParse(_fromText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedFrom)
            ? Math.Clamp(parsedFrom, 1, count)
            : 1;
        int to = int.TryParse(_toText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedTo)
            ? Math.Clamp(parsedTo, 1, count)
            : count;
        _fromText = from.ToString(CultureInfo.InvariantCulture);
        _toText = to.ToString(CultureInfo.InvariantCulture);
    }

    private void ClearPageBitmap()
    {
        _pageBitmap?.Dispose();
        _pageBitmap = null;
        _bitmapPage = -1;
        _bitmapSize = Size.Empty;
    }

    // ------------------------------------------------------------------ actions
    private void SetError(string message)
    {
        _error = message;
        Invalidate();
    }

    private bool TryPageChange(Action change)
    {
        try
        {
            change();
            _error = string.Empty;
            return true;
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            _error = ex.Message;
            return false;
        }
    }

    private void ApplyChoice(string id, int index)
    {
        switch (id)
        {
            case "printer":
                ChoosePrinter(index);
                return;
            case "orientation":
                _orientationIndex = index == 1 ? 1 : 0;
                if (TryPageChange(() => _printDocument.DefaultPageSettings.Landscape = _orientationIndex == 1))
                {
                    UpdateGeometry(resetPage: false);
                }
                else
                {
                    Invalidate();
                }

                return;
            case "paper":
                if (index >= 0 && index < _paperSizes.Count)
                {
                    _paperIndex = index;
                    if (TryPageChange(() => _printDocument.DefaultPageSettings.PaperSize = _paperSizes[index]))
                    {
                        UpdateGeometry(resetPage: false);
                        _paperSourceIndex = FindPaperSourceIndex();
                    }
                    else
                    {
                        Invalidate();
                    }
                }

                return;
            case "color":
                _colorMode = index is >= 0 and <= 2 ? index : 0;
                ApplyColorMode();
                _error = string.Empty;
                Invalidate();
                return;
            case "duplex":
                if (_canDuplex && index is >= 0 and <= 2)
                {
                    _duplexIndex = index;
                    ApplyDuplexSettings();
                    Invalidate();
                }

                return;
            case "source":
                if (index >= 0 && index < _paperSources.Count)
                {
                    _paperSourceIndex = index;
                    TryPageChange(() => _printDocument.DefaultPageSettings.PaperSource = _paperSources[index]);
                    Invalidate();
                }

                return;
            case "resolution":
                if (index >= 0 && index < _resolutions.Count)
                {
                    _resolutionIndex = index;
                    TryPageChange(() => _printDocument.DefaultPageSettings.PrinterResolution = _resolutions[index]);
                    Invalidate();
                }

                return;
        }
    }

    private void ChoosePrinter(int index)
    {
        if (index < 0 || index >= _printers.Count)
        {
            return;
        }

        if (index == _selectedPrinterIndex && _error.Length == 0)
        {
            return;
        }

        if (!TryApplyPrinter(_printers[index]))
        {
            SetError(string.Format(CultureInfo.CurrentCulture, L.T("print.printerUnavailable"), _printers[index]));
            return;
        }

        _selectedPrinterIndex = index;
        _error = string.Empty;
        RefreshPrinterCapabilities(resetPageSettings: true);
        UpdateGeometry(resetPage: false);
    }

    private void ApplyColorMode()
    {
        try
        {
            _printDocument.DefaultPageSettings.Color = _colorMode switch
            {
                1 => true,
                2 => false,
                _ => _printerDefaultColor,
            };
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            // the driver may not expose colour; printing still works with its default
        }
    }

    private void ApplyDuplexSettings()
    {
        if (!_canDuplex)
        {
            return;
        }

        try
        {
            _printDocument.PrinterSettings.Duplex = _duplexIndex switch
            {
                1 => Duplex.Vertical,
                2 => Duplex.Horizontal,
                _ => Duplex.Simplex,
            };
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            // ignore a driver that rejects the duplex mode
        }
    }

    private void ApplyCollate()
    {
        try
        {
            _printDocument.PrinterSettings.Collate = _collate;
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            // ignore
        }
    }

    private void ApplyPrintToFile()
    {
        try
        {
            PrinterSettings settings = _printDocument.PrinterSettings;
            settings.PrintToFile = _printToFile;
            if (_printToFile && !string.IsNullOrWhiteSpace(_printFilePath))
            {
                settings.PrintFileName = _printFilePath;
            }
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            _error = ex.Message;
        }
    }

    private void SetPrintToFile(bool value)
    {
        if (value)
        {
            if (string.IsNullOrWhiteSpace(_printFilePath) && !BrowseOutputFile())
            {
                _printToFile = false;
                ApplyPrintToFile();
                Invalidate();
                return;
            }

            _printToFile = true;
            ApplyPrintToFile();
        }
        else
        {
            _printToFile = false;
            ApplyPrintToFile();
        }

        _error = string.Empty;
        Invalidate();
    }

    private string DefaultOutputName()
    {
        string baseName = Path.GetFileNameWithoutExtension(_title);
        if (string.IsNullOrWhiteSpace(baseName))
        {
            baseName = "document";
        }

        foreach (char invalid in Path.GetInvalidFileNameChars())
        {
            baseName = baseName.Replace(invalid, '_');
        }

        if (baseName.Length > 80)
        {
            baseName = baseName[..80];
        }

        return baseName + ".prn";
    }

    private bool BrowseOutputFile()
    {
        using var dialog = new SaveFileDialog
        {
            Title = L.T("print.fileDialog"),
            FileName = DefaultOutputName(),
            Filter = L.T("print.fileFilter"),
            OverwritePrompt = true,
            AddExtension = false,
        };

        if (dialog.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.FileName))
        {
            return false;
        }

        _printFilePath = dialog.FileName;
        if (_printToFile)
        {
            ApplyPrintToFile();
        }

        _error = string.Empty;
        Invalidate();
        return true;
    }

    private void ResyncFromPageSettings()
    {
        try
        {
            _orientationIndex = _printDocument.DefaultPageSettings.Landscape ? 1 : 0;
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            // keep the last known orientation
        }

        _paperIndex = FindPaperIndex();
        _paperSourceIndex = FindPaperSourceIndex();
        _resolutionIndex = FindResolutionIndex();
    }

    private void ShowPageSetup()
    {
        using var dialog = new PageSetupDialog
        {
            Document = _printDocument,
            AllowMargins = true,
            AllowOrientation = true,
            AllowPaper = true,
            AllowPrinter = true,
            EnableMetric = true,
            ShowNetwork = true,
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            ApplyPageSetupChanges();
        }
    }

    /// <summary>
    /// Page setup carries its own printer chooser (AllowPrinter): when it selects a
    /// different device, the sidebar selection and its capabilities must follow it,
    /// otherwise PrintNow would send the job back to the previously selected printer.
    /// </summary>
    private void ApplyPageSetupChanges()
    {
        AdoptPrinterFromSettings();
        ResyncFromPageSettings();
        _error = string.Empty;
        UpdateGeometry(resetPage: false);
    }

    private void AdoptPrinterFromSettings()
    {
        string name;
        try
        {
            name = _printDocument.PrinterSettings.PrinterName;
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        int index = _printers.FindIndex(candidate => string.Equals(candidate, name, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            _printers.Add(name);
            index = _printers.Count - 1;
        }

        if (index == _selectedPrinterIndex)
        {
            return;
        }

        _selectedPrinterIndex = index;
        RefreshPrinterCapabilities(resetPageSettings: false);
    }

    private void ShowPrinterProperties()
    {
        if (_selectedPrinterIndex < 0 || _selectedPrinterIndex >= _printers.Count)
        {
            SetError(L.T("print.noPrinter"));
            return;
        }

        string name = _printers[_selectedPrinterIndex];
        try
        {
            if (!OpenPrinter(name, out nint handle, nint.Zero))
            {
                SetError(L.T("print.propertiesFailed"));
                return;
            }

            try
            {
                Cursor = Cursors.WaitCursor;
                PrinterProperties(Handle, handle);
            }
            finally
            {
                ClosePrinter(handle);
                Cursor = Cursors.Default;
            }

            ResyncFromPageSettings();
            _error = string.Empty;
            UpdateGeometry(resetPage: false);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            SetError(L.T("print.propertiesFailed"));
        }
    }

    private void OpenPrinterSettings()
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:printers") { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or System.IO.FileNotFoundException)
        {
            SetError(ex.Message);
        }
    }

    private void PrintNow()
    {
        LayoutChrome();
        if (_pageCount <= 0)
        {
            return;
        }

        if (_printers.Count == 0 || _selectedPrinterIndex < 0)
        {
            SetError(L.T("print.noPrinter"));
            return;
        }

        if (!TryValidateRange(out int from, out int to))
        {
            return;
        }

        if (_printToFile && string.IsNullOrWhiteSpace(_printFilePath))
        {
            if (!BrowseOutputFile())
            {
                SetError(L.T("print.fileRequired"));
                return;
            }
        }

        int copies = int.TryParse(_copiesText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedCopies)
            ? Math.Clamp(parsedCopies, 1, 999)
            : 1;
        _copiesText = copies.ToString(CultureInfo.InvariantCulture);

        string printerName = _printers[_selectedPrinterIndex];
        try
        {
            PrinterSettings settings = _printDocument.PrinterSettings;
            settings.PrinterName = printerName;
            settings.PrintRange = _rangeSome ? PrintRange.SomePages : PrintRange.AllPages;
            settings.FromPage = from;
            settings.ToPage = to;
            settings.Copies = (short)copies;
            settings.Collate = _collate;
            if (_canDuplex)
            {
                settings.Duplex = _duplexIndex switch
                {
                    1 => Duplex.Vertical,
                    2 => Duplex.Horizontal,
                    _ => Duplex.Simplex,
                };
            }

            settings.PrintToFile = _printToFile;
            if (_printToFile)
            {
                settings.PrintFileName = _printFilePath;
            }

            ApplyColorMode();
        }
        catch (Exception ex) when (IsPrinterFailure(ex))
        {
            SetError(string.Format(CultureInfo.CurrentCulture, L.T("print.failed"), ex.Message));
            return;
        }

        _focusField = string.Empty;
        CloseChoice();

        using var printer = new DocumentPrinter(_document, _theme, _allowRemoteImages) { PageFrom = from, PageTo = to };
        PrintPageEventHandler handler = printer.PrintPage;
        _printDocument.PrintPage += handler;
        try
        {
            Cursor = Cursors.WaitCursor;
            _printDocument.Print();
            _error = string.Empty;
            Printed = true;
            PrintedTo = printerName;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            SetError(string.Format(CultureInfo.CurrentCulture, L.T("print.failed"), ex.Message));
        }
        finally
        {
            _printDocument.PrintPage -= handler;
            Cursor = Cursors.Default;
        }
    }

    private void ClearFocus()
    {
        if (_focusField.Length > 0)
        {
            _focusField = string.Empty;
            Invalidate();
        }
    }

    private void AppendDigit(char digit)
    {
        string current = CurrentFieldText();
        if (current == "0")
        {
            current = string.Empty;
        }

        if (current.Length >= 4)
        {
            return;
        }

        SetFieldText(current + digit);
        _error = string.Empty;
        Invalidate();
    }

    private void RemoveDigit()
    {
        string current = CurrentFieldText();
        if (current.Length > 0)
        {
            SetFieldText(current[..^1]);
        }

        _error = string.Empty;
        Invalidate();
    }

    private string CurrentFieldText() => _focusField switch
    {
        "from" => _fromText,
        "to" => _toText,
        "copies" => _copiesText,
        _ => string.Empty,
    };

    private void SetFieldText(string text)
    {
        switch (_focusField)
        {
            case "from":
                _fromText = text;
                break;
            case "to":
                _toText = text;
                break;
            case "copies":
                _copiesText = text;
                break;
        }
    }

    private void StepField(int delta)
    {
        if (_focusField.Length == 0)
        {
            return;
        }

        int max = _focusField == "copies" ? 999 : Math.Max(1, _pageCount);
        int value = int.TryParse(CurrentFieldText(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
            ? parsed
            : 1;
        value = Math.Clamp(value + delta, 1, max);
        SetFieldText(value.ToString(CultureInfo.InvariantCulture));
        _error = string.Empty;
        Invalidate();
    }

    private void CycleField(int delta)
    {
        string[] order = _rangeSome ? ["from", "to", "copies"] : ["copies"];
        int index = Array.IndexOf(order, _focusField);
        index = index < 0 ? 0 : (index + delta + order.Length) % order.Length;
        _focusField = order[index];
        Invalidate();
    }

    private void ScrollBy(float delta)
    {
        PreviewFrame frame = ComputeFrame();
        _scrollY = Math.Clamp(_scrollY + delta, 0f, frame.MaxScroll);
        Invalidate();
    }

    private void ScrollSidebar(float delta)
    {
        LayoutChrome();
        _sidebarScroll = Math.Clamp(_sidebarScroll + delta, 0f, _maxSidebarScroll);
        Invalidate();
    }

    // ------------------------------------------------------------------ choices
    private Row? OpenChoiceRow() =>
        _openChoice.Length == 0 ? null : _rows.FirstOrDefault(row => row.Kind == RowKind.Choice && row.Id == _openChoice);

    private void OpenChoice(string id)
    {
        bool refreshFailed = false;
        if (id == "printer")
        {
            refreshFailed = !RefreshPrinters();
        }

        LayoutChrome();
        Row? row = _rows.FirstOrDefault(candidate => candidate.Kind == RowKind.Choice && candidate.Id == id);
        if (row is null || !row.Enabled || row.Options.Length == 0)
        {
            if (id == "printer")
            {
                SetError(L.T("print.noPrinter"));
            }

            return;
        }

        _openChoice = id;
        _choiceHover = row.Selected;
        _choiceScroll = 0;
        EnsureChoiceVisible(row, _choiceHover);
        if (!refreshFailed)
        {
            _error = string.Empty;
        }

        Invalidate();
    }

    private void CloseChoice()
    {
        if (_openChoice.Length == 0)
        {
            return;
        }

        _openChoice = string.Empty;
        _choiceHover = -1;
        _choiceScroll = 0;
        Invalidate();
    }

    private void ChooseChoiceOption(int index)
    {
        Row? row = OpenChoiceRow();
        if (row is null)
        {
            return;
        }

        string id = row.Id;
        CloseChoice();
        ApplyChoice(id, index);
    }

    private void MoveChoiceHover(int delta)
    {
        Row? row = OpenChoiceRow();
        if (row is null || row.Options.Length == 0)
        {
            return;
        }

        int count = row.Options.Length;
        int index = _choiceHover < 0 ? Math.Max(0, row.Selected) : _choiceHover;
        index = (index + delta + count) % count;
        _choiceHover = index;
        EnsureChoiceVisible(row, index);
        Invalidate();
    }

    private RectangleF ChoiceListBounds(Row row, out int visibleRows)
    {
        float rowH = S(28f);
        int count = row.Options.Length;
        RectangleF anchor = row.Field.Height > 0f ? row.Field : row.Bounds;
        float spaceBelow = ClientSize.Height - anchor.Bottom - S(10f);
        float spaceAbove = anchor.Top - S(10f);
        bool above = spaceBelow < (rowH * Math.Min(count, 2)) + S(6f) && spaceAbove > spaceBelow;
        float available = Math.Max(S(30f), above ? spaceAbove : spaceBelow);
        visibleRows = Math.Max(1, Math.Min(count, (int)((available - S(6f)) / rowH)));
        float height = (visibleRows * rowH) + S(6f);
        float top = above ? anchor.Top - S(4f) - height : anchor.Bottom + S(4f);
        return new RectangleF(anchor.Left, top, anchor.Width, height);
    }

    private void EnsureChoiceVisible(Row row, int index)
    {
        if (row.Options.Length == 0)
        {
            return;
        }

        RectangleF list = ChoiceListBounds(row, out int rows);
        int maxScroll = Math.Max(0, row.Options.Length - rows);
        if (index < _choiceScroll)
        {
            _choiceScroll = index;
        }
        else if (index >= _choiceScroll + rows)
        {
            _choiceScroll = index - rows + 1;
        }

        _choiceScroll = Math.Clamp(_choiceScroll, 0, maxScroll);
    }

    private int ChoiceOptionAt(Point point)
    {
        Row? row = OpenChoiceRow();
        if (row is null || row.Options.Length == 0)
        {
            return -1;
        }

        RectangleF list = ChoiceListBounds(row, out int rows);
        if (!list.Contains(point))
        {
            return -1;
        }

        float rowH = S(28f);
        int local = (int)((point.Y - (list.Top + S(3f))) / rowH);
        if (local < 0 || local >= rows)
        {
            return -1;
        }

        int index = _choiceScroll + local;
        return index >= 0 && index < row.Options.Length ? index : -1;
    }

    private List<Row> BuildRows()
    {
        var rows = new List<Row>();
        rows.Add(new Row { Kind = RowKind.Section, Id = "secPrinter", Label = L.T("print.sectionPrinter") });

        string printerValue = _selectedPrinterIndex >= 0 && _selectedPrinterIndex < _printers.Count
            ? _printers[_selectedPrinterIndex]
            : L.T("print.noPrinter");
        rows.Add(new Row
        {
            Kind = RowKind.Choice,
            Id = "printer",
            Label = L.T("print.printer"),
            Options = [.. _printers],
            Selected = _selectedPrinterIndex,
            Enabled = _printers.Count > 0,
            Value = printerValue,
        });
        rows.Add(new Row { Kind = RowKind.Button, Id = "pagesetup", Label = L.T("print.pageSetup") });
        rows.Add(new Row { Kind = RowKind.Button, Id = "printerprops", Label = L.T("print.printerProperties"), Enabled = _printers.Count > 0 });
        rows.Add(new Row { Kind = RowKind.Button, Id = "addprinter", Label = L.T("print.addPrinter") });

        rows.Add(new Row { Kind = RowKind.Section, Id = "secPage", Label = L.T("print.sectionPage") });
        rows.Add(new Row
        {
            Kind = RowKind.Choice,
            Id = "orientation",
            Label = L.T("print.orientation"),
            Options = [L.T("print.portrait"), L.T("print.landscape")],
            Selected = _orientationIndex,
        });
        if (_paperSizes.Count > 0)
        {
            rows.Add(new Row
            {
                Kind = RowKind.Choice,
                Id = "paper",
                Label = L.T("print.paperSize"),
                Options = [.. _paperSizes.Select(size => size.PaperName)],
                Selected = _paperIndex,
            });
        }

        if (_resolutions.Count > 1)
        {
            rows.Add(new Row
            {
                Kind = RowKind.Choice,
                Id = "resolution",
                Label = L.T("print.quality"),
                Options = [.. _resolutions.Select(ResolutionLabel)],
                Selected = _resolutionIndex,
            });
        }

        if (_paperSources.Count > 1)
        {
            rows.Add(new Row
            {
                Kind = RowKind.Choice,
                Id = "source",
                Label = L.T("print.paperSource"),
                Options = [.. _paperSources.Select(SourceLabel)],
                Selected = _paperSourceIndex,
            });
        }

        rows.Add(new Row
        {
            Kind = RowKind.Choice,
            Id = "color",
            Label = L.T("print.colorMode"),
            Options = [L.T("print.colorAuto"), L.T("print.colorYes"), L.T("print.colorNo")],
            Selected = _colorMode,
        });
        if (_canDuplex)
        {
            rows.Add(new Row
            {
                Kind = RowKind.Choice,
                Id = "duplex",
                Label = L.T("print.duplex"),
                Options = [L.T("print.duplexSimplex"), L.T("print.duplexVertical"), L.T("print.duplexHorizontal")],
                Selected = _duplexIndex,
            });
        }

        rows.Add(new Row { Kind = RowKind.Section, Id = "secPrint", Label = L.T("print.sectionPrint") });
        rows.Add(new Row { Kind = RowKind.Number, Id = "copies", Label = L.T("print.copies"), Value = _copiesText });
        rows.Add(new Row { Kind = RowKind.Check, Id = "collate", Label = L.T("print.collate"), Checked = _collate });
        rows.Add(new Row { Kind = RowKind.Radio, Id = "all", Label = L.T("print.allPages"), Checked = !_rangeSome });
        rows.Add(new Row { Kind = RowKind.Range, Id = "range", Label = L.T("print.pageRange"), Checked = _rangeSome });
        rows.Add(new Row { Kind = RowKind.Check, Id = "printtofile", Label = L.T("print.printToFile"), Checked = _printToFile });
        if (_printToFile)
        {
            rows.Add(new Row
            {
                Kind = RowKind.Button,
                Id = "filepath",
                Label = string.IsNullOrWhiteSpace(_printFilePath) ? L.T("print.fileChoose") : _printFilePath,
            });
        }

        return rows;
    }

    private void LayoutChrome()
    {
        float sidebarW = SidebarWidth;
        _sidebarRect = new RectangleF(0f, 0f, sidebarW, ClientSize.Height);
        float margin = SidebarMargin;
        float bottomH = S(128f);
        _sidebarBottomRect = new RectangleF(0f, ClientSize.Height - bottomH, sidebarW, bottomH);
        _sidebarContentRect = RectangleF.FromLTRB(margin, S(14f), sidebarW - margin, _sidebarBottomRect.Top - S(6f));
        _previewRect = RectangleF.FromLTRB(sidebarW, 0f, ClientSize.Width, ClientSize.Height);
        float toolbarH = S(54f);
        _toolbarRect = new RectangleF(sidebarW, 0f, ClientSize.Width - sidebarW, toolbarH);
        _viewport = RectangleF.FromLTRB(sidebarW, toolbarH, ClientSize.Width, ClientSize.Height);

        _rows = BuildRows();
        float gap = S(5f);
        float total = 0f;
        foreach (Row row in _rows)
        {
            row.Height = row.Kind switch
            {
                RowKind.Section => S(24f),
                RowKind.Choice => S(50f),
                RowKind.Button => S(30f),
                RowKind.Check => S(28f),
                RowKind.Radio => S(28f),
                RowKind.Range => S(34f),
                RowKind.Number => S(34f),
                _ => S(28f),
            };
            total += row.Height + gap;
        }

        if (total > 0f)
        {
            total -= gap;
        }

        _maxSidebarScroll = Math.Max(0f, total - _sidebarContentRect.Height);
        _sidebarScroll = Math.Clamp(_sidebarScroll, 0f, _maxSidebarScroll);

        float innerW = _sidebarContentRect.Width;
        _fromRect = RectangleF.Empty;
        _toRect = RectangleF.Empty;
        _copiesRect = RectangleF.Empty;
        float y = _sidebarContentRect.Top - _sidebarScroll;
        foreach (Row row in _rows)
        {
            row.Bounds = new RectangleF(_sidebarContentRect.Left, y, innerW, row.Height);
            switch (row.Kind)
            {
                case RowKind.Choice:
                    row.Field = new RectangleF(row.Bounds.Left, row.Bounds.Top + S(16f), row.Bounds.Width, row.Bounds.Height - S(18f));
                    break;
                case RowKind.Range:
                    {
                        float numH = S(28f);
                        float numW = S(46f);
                        float numY = row.Bounds.Top + ((row.Bounds.Height - numH) / 2f);
                        var toRect = new RectangleF(row.Bounds.Right - numW, numY, numW, numH);
                        var fromRect = new RectangleF(toRect.Left - S(22f) - numW, numY, numW, numH);
                        _fromRect = fromRect;
                        _toRect = toRect;
                        row.Field = new RectangleF(row.Bounds.Left, row.Bounds.Top, row.Bounds.Width, row.Bounds.Height);
                        break;
                    }

                case RowKind.Number:
                    {
                        float fieldW = S(72f);
                        float fieldH = S(28f);
                        var field = new RectangleF(
                            row.Bounds.Right - fieldW,
                            row.Bounds.Top + ((row.Bounds.Height - fieldH) / 2f),
                            fieldW,
                            fieldH);
                        row.Field = field;
                        if (row.Id == "copies")
                        {
                            _copiesRect = field;
                        }

                        break;
                    }

                default:
                    row.Field = row.Bounds;
                    break;
            }

            y += row.Height + gap;
        }

        // Preview toolbar: page navigation on the left, zoom mode on the right.
        float rowH = S(32f);
        float top = (_toolbarRect.Height - rowH) / 2f;
        float left = _toolbarRect.Left + S(18f);
        _prevRect = new RectangleF(left, top, S(34f), rowH);
        left = _prevRect.Right + S(6f);
        Font navFont = Ui(11.8f);
        int maxPages = Math.Max(1, _pageCount);
        string widestPageText = string.Format(
            CultureInfo.CurrentCulture,
            L.T("print.pageOf"),
            maxPages,
            maxPages);
        float pageW = MathF.Max(S(150f), _fonts.Measure(widestPageText, navFont) + S(20f));
        _pageLabelRect = new RectangleF(left, top, pageW, rowH);
        left = _pageLabelRect.Right + S(6f);
        _nextRect = new RectangleF(left, top, S(34f), rowH);

        float right = ClientSize.Width - S(18f);
        Font fitFont = Ui(11.2f);
        float fitWidthW = MathF.Max(S(104f), _fonts.Measure(L.T("print.fitWidth"), fitFont) + S(24f));
        float fitPageW = MathF.Max(S(104f), _fonts.Measure(L.T("print.fitPage"), fitFont) + S(24f));
        _fitWidthRect = new RectangleF(right - fitWidthW, top, fitWidthW, rowH);
        _fitPageRect = new RectangleF(_fitWidthRect.Left - S(6f) - fitPageW, top, fitPageW, rowH);

        // Sidebar footer: hint/error above the primary actions.
        float buttonsH = S(34f);
        float bottomY = ClientSize.Height - margin - buttonsH;
        float inner = sidebarW - (margin * 2f);
        float half = (inner - S(8f)) / 2f;
        _printRect = new RectangleF(margin, bottomY, half, buttonsH);
        _closeRect = new RectangleF(margin + half + S(8f), bottomY, half, buttonsH);
    }

    private PreviewFrame ComputeFrame()
    {
        float pad = S(24f);
        float availW = Math.Max(S(80f), _viewport.Width - (pad * 2f));
        float availH = Math.Max(S(60f), _viewport.Height - (pad * 2f));
        float pageW = Math.Max(1f, _geometry.PageBounds.Width);
        float pageH = Math.Max(1f, _geometry.PageBounds.Height);
        float fitWidth = availW / pageW;
        float fitHeight = availH / pageH;
        float scale = _zoomMode == ZoomMode.FitPage ? MathF.Min(fitWidth, fitHeight) : fitWidth;
        scale = MathF.Max(0.02f, scale);
        float paperW = pageW * scale;
        float paperH = pageH * scale;
        float maxScroll = _zoomMode == ZoomMode.FitWidth ? MathF.Max(0f, paperH - availH) : 0f;
        _scrollY = Math.Clamp(_scrollY, 0f, maxScroll);
        float left = _viewport.Left + ((_viewport.Width - paperW) / 2f);
        float top = _zoomMode == ZoomMode.FitPage
            ? _viewport.Top + ((_viewport.Height - paperH) / 2f)
            : _viewport.Top + pad - _scrollY;
        return new PreviewFrame(new RectangleF(left, top, paperW, paperH), scale, maxScroll);
    }

    private void DrawToolbar(Graphics g)
    {
        using (var bg = new SolidBrush(Colors.Surface))
        {
            g.FillRectangle(bg, _toolbarRect);
        }

        using (var border = new Pen(Colors.Border, MathF.Max(1f, S(1f))))
        {
            g.DrawLine(border, _toolbarRect.Left, _toolbarRect.Bottom - 1f, _toolbarRect.Right, _toolbarRect.Bottom - 1f);
        }

        DrawNavButton(g, _prevRect, left: true, enabled: _pageIndex > 0);
        DrawNavButton(g, _nextRect, left: false, enabled: _pageIndex < _pageCount - 1);

        Font navFont = Ui(11.8f);
        string pageText = string.Format(
            CultureInfo.CurrentCulture,
            L.T("print.pageOf"),
            _pageCount <= 0 ? 0 : _pageIndex + 1,
            _pageCount);
        float pageTextW = _fonts.Measure(pageText, navFont);
        float pageTextY = _pageLabelRect.Top + ((_pageLabelRect.Height - _fonts.Metrics(navFont).LineSpacing) / 2f);
        using (var pageBrush = new SolidBrush(Colors.Text))
        {
            g.DrawString(pageText, navFont, pageBrush, _pageLabelRect.Left + ((_pageLabelRect.Width - pageTextW) / 2f), pageTextY);
        }

        DrawButton(g, _fitPageRect, "fitpage", L.T("print.fitPage"), primary: false, active: _zoomMode == ZoomMode.FitPage);
        DrawButton(g, _fitWidthRect, "fitwidth", L.T("print.fitWidth"), primary: false, active: _zoomMode == ZoomMode.FitWidth);
    }

    private void DrawPreview(Graphics g)
    {
        using (var bg = new SolidBrush(Colors.Canvas))
        {
            g.FillRectangle(bg, _viewport);
        }

        PreviewFrame frame = ComputeFrame();
        Bitmap? page = EnsurePageBitmap(frame.Scale);
        if (page is null)
        {
            return;
        }

        GraphicsState state = g.Save();
        g.SetClip(_viewport);
        g.InterpolationMode = InterpolationMode.HighQualityBilinear;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        RectangleF paper = frame.Paper;
        using (var shadow = new SolidBrush(Colors.Shadow))
        {
            g.FillRectangle(shadow, paper.X + S(4f), paper.Y + S(6f), paper.Width, paper.Height);
        }

        g.DrawImage(page, paper);

        using (var border = new Pen(Colors.BorderStrong, MathF.Max(1f, S(1f))))
        {
            g.DrawRectangle(border, paper.X, paper.Y, paper.Width, paper.Height);
        }

        if (frame.MaxScroll > 0f)
        {
            DrawScrollbar(g, frame);
        }

        g.Restore(state);
    }

    private void DrawScrollbar(Graphics g, PreviewFrame frame)
    {
        float trackW = S(6f);
        float trackLeft = _viewport.Right - S(16f);
        float trackTop = _viewport.Top + S(8f);
        float trackH = MathF.Max(1f, _viewport.Height - S(16f));
        using (GraphicsPath trackPath = PaintContext.RoundedPath(new RectangleF(trackLeft, trackTop, trackW, trackH), trackW / 2f))
        using (var trackBrush = new SolidBrush(Colors.Hover))
        {
            g.FillPath(trackBrush, trackPath);
        }

        float visible = MathF.Max(1f, _viewport.Height - S(48f));
        float thumbH = MathF.Max(S(28f), trackH * MathF.Min(1f, visible / MathF.Max(1f, frame.Paper.Height)));
        float travel = MathF.Max(1f, trackH - thumbH);
        float ratio = frame.MaxScroll <= 0.001f ? 0f : _scrollY / frame.MaxScroll;
        float thumbTop = trackTop + (travel * Math.Clamp(ratio, 0f, 1f));
        using GraphicsPath thumbPath = PaintContext.RoundedPath(new RectangleF(trackLeft, thumbTop, trackW, thumbH), trackW / 2f);
        using var thumbBrush = new SolidBrush(Colors.ScrollThumb);
        g.FillPath(thumbBrush, thumbPath);
    }

    private Bitmap? EnsurePageBitmap(float scale)
    {
        if (_pageCount <= 0)
        {
            return null;
        }

        float pageW = Math.Max(1f, _geometry.PageBounds.Width);
        float pageH = Math.Max(1f, _geometry.PageBounds.Height);
        float renderScale = MathF.Min(scale, MathF.Min(16_000f / pageW, 16_000f / pageH));
        renderScale = MathF.Min(renderScale, MathF.Sqrt(64_000_000f / (pageW * pageH)));
        renderScale = MathF.Max(0.01f, renderScale);

        int pixelW = Math.Max(1, (int)MathF.Ceiling(pageW * renderScale));
        int pixelH = Math.Max(1, (int)MathF.Ceiling(pageH * renderScale));
        if (_pageBitmap is not null
            && _bitmapPage == _pageIndex
            && _bitmapSize.Width == pixelW
            && _bitmapSize.Height == pixelH)
        {
            return _pageBitmap;
        }

        ClearPageBitmap();
        var bitmap = new Bitmap(pixelW, pixelH, PixelFormat.Format32bppPArgb);
        using (Graphics pg = Graphics.FromImage(bitmap))
        {
            pg.Clear(Color.White);
            pg.SmoothingMode = SmoothingMode.AntiAlias;
            pg.InterpolationMode = InterpolationMode.HighQualityBicubic;
            pg.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using var transform = new Matrix(
                renderScale,
                0f,
                0f,
                renderScale,
                _geometry.HardMarginX * renderScale,
                _geometry.HardMarginY * renderScale);
            pg.Transform = transform;
            _printer.RenderPage(pg, _geometry.MarginBounds, _pageIndex);
        }

        _pageBitmap = bitmap;
        _bitmapPage = _pageIndex;
        _bitmapSize = new Size(pixelW, pixelH);
        return _pageBitmap;
    }

    private void DrawChoiceList(Graphics g)
    {
        if (_openChoice.Length == 0)
        {
            return;
        }

        Row? row = OpenChoiceRow();
        if (row is null || row.Options.Length == 0)
        {
            _openChoice = string.Empty;
            return;
        }

        RectangleF list = ChoiceListBounds(row, out int rows);
        using (GraphicsPath path = PaintContext.RoundedPath(list, S(8f)))
        using (var fill = new SolidBrush(_theme.IsDark ? Colors.Elevated : Colors.Surface))
        using (var border = new Pen(Colors.BorderStrong, MathF.Max(1f, S(1.2f))))
        {
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }

        float rowH = S(28f);
        Font font = Ui(11.4f);
        for (int local = 0; local < rows; local++)
        {
            int index = _choiceScroll + local;
            if (index >= row.Options.Length)
            {
                break;
            }

            var item = new RectangleF(list.Left + S(3f), list.Top + S(3f) + (local * rowH), list.Width - S(6f), rowH);
            bool selected = index == row.Selected;
            bool hovered = index == _choiceHover;
            if (selected || hovered)
            {
                using GraphicsPath itemPath = PaintContext.RoundedPath(item, S(6f));
                using var itemFill = new SolidBrush(selected ? Colors.AccentSoft : Colors.Hover);
                g.FillPath(itemFill, itemPath);
            }

            string label = FitText(row.Options[index], font, item.Width - S(32f));
            float y = item.Top + ((item.Height - _fonts.Metrics(font).LineSpacing) / 2f);
            using (var textBrush = new SolidBrush(selected ? Colors.Accent : Colors.Text))
            {
                g.DrawString(label, font, textBrush, item.Left + S(10f), y);
            }

            if (selected)
            {
                using var tick = new Pen(Colors.Accent, MathF.Max(1.4f, S(1.8f)))
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round,
                };
                float tx = item.Right - S(18f);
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

        if (row.Options.Length > rows)
        {
            float trackTop = list.Top + S(3f);
            float trackH = list.Height - S(6f);
            float thumbH = MathF.Max(S(18f), trackH * rows / row.Options.Length);
            float travel = trackH - thumbH;
            int maxScroll = row.Options.Length - rows;
            float ratio = maxScroll <= 0 ? 0f : (float)_choiceScroll / maxScroll;
            using var thumb = new SolidBrush(Colors.ScrollThumb);
            g.FillRectangle(thumb, list.Right - S(7f), trackTop + (travel * ratio), S(3f), thumbH);
        }
    }

    private void DrawSidebar(Graphics g)
    {
        using (var bg = new SolidBrush(Colors.Surface))
        {
            g.FillRectangle(bg, _sidebarRect);
        }

        using (var border = new Pen(Colors.Border, MathF.Max(1f, S(1f))))
        {
            g.DrawLine(border, _sidebarRect.Right - 1f, 0f, _sidebarRect.Right - 1f, ClientSize.Height);
        }

        GraphicsState state = g.Save();
        g.SetClip(_sidebarContentRect);
        foreach (Row row in _rows)
        {
            if (row.Bounds.Bottom < _sidebarContentRect.Top - S(4f) || row.Bounds.Top > _sidebarContentRect.Bottom + S(4f))
            {
                continue;
            }

            switch (row.Kind)
            {
                case RowKind.Section:
                    DrawSection(g, row);
                    break;
                case RowKind.Choice:
                    DrawChoiceRow(g, row);
                    break;
                case RowKind.Button:
                    DrawButton(g, row.Bounds, row.Id, FitText(row.Label, Ui(11.4f), row.Bounds.Width - S(20f)), primary: false, enabled: row.Enabled);
                    break;
                case RowKind.Check:
                    DrawMarkerRow(g, row, radio: false);
                    break;
                case RowKind.Radio:
                    DrawMarkerRow(g, row, radio: true);
                    break;
                case RowKind.Range:
                    DrawRangeRow(g, row);
                    break;
                case RowKind.Number:
                    DrawNumberRow(g, row);
                    break;
            }
        }

        g.Restore(state);

        if (_maxSidebarScroll > 0f)
        {
            DrawSidebarScrollbar(g);
        }
    }

    private void DrawSidebarScrollbar(Graphics g)
    {
        float trackW = S(5f);
        float trackLeft = _sidebarRect.Right - S(11f);
        float trackTop = _sidebarContentRect.Top;
        float trackH = MathF.Max(1f, _sidebarContentRect.Height);
        using (GraphicsPath trackPath = PaintContext.RoundedPath(new RectangleF(trackLeft, trackTop, trackW, trackH), trackW / 2f))
        using (var trackBrush = new SolidBrush(Colors.Hover))
        {
            g.FillPath(trackBrush, trackPath);
        }

        float total = _sidebarContentRect.Height + _maxSidebarScroll;
        float ratio = _maxSidebarScroll <= 0.001f ? 0f : _sidebarScroll / _maxSidebarScroll;
        float thumbH = MathF.Max(S(24f), trackH * Math.Clamp(_sidebarContentRect.Height / MathF.Max(1f, total), 0.08f, 1f));
        float travel = MathF.Max(1f, trackH - thumbH);
        float thumbTop = trackTop + (travel * Math.Clamp(ratio, 0f, 1f));
        using GraphicsPath thumbPath = PaintContext.RoundedPath(new RectangleF(trackLeft, thumbTop, trackW, thumbH), trackW / 2f);
        using var thumbBrush = new SolidBrush(Colors.ScrollThumb);
        g.FillPath(thumbBrush, thumbPath);
    }

    private void DrawSidebarBottom(Graphics g)
    {
        using (var bg = new SolidBrush(Colors.Surface))
        {
            g.FillRectangle(bg, _sidebarBottomRect);
        }

        using (var border = new Pen(Colors.Border, MathF.Max(1f, S(1f))))
        {
            g.DrawLine(border, 0f, _sidebarBottomRect.Top + 1f, _sidebarRect.Right - 1f, _sidebarBottomRect.Top + 1f);
        }

        float margin = SidebarMargin;
        float hintTop = _sidebarBottomRect.Top + S(10f);
        float hintBottom = _printRect.Top - S(8f);
        Font hintFont = Ui(10.6f);
        string message = _error.Length > 0 ? _error : L.T("print.hint");
        Color color = _error.Length > 0 ? Colors.CautionBar : Colors.TextFaint;
        float lineH = _fonts.Metrics(hintFont).LineSpacing;
        int maxLines = Math.Max(1, (int)((hintBottom - hintTop) / lineH));
        List<string> lines = WrapText(message, hintFont, _sidebarRect.Width - (margin * 2f), maxLines);
        using (var brush = new SolidBrush(color))
        {
            float y = hintTop;
            foreach (string line in lines)
            {
                g.DrawString(line, hintFont, brush, margin, y);
                y += lineH;
            }
        }

        DrawButton(g, _printRect, "print", L.T("print.print"), primary: true, enabled: _printers.Count > 0);
        DrawButton(g, _closeRect, "close", L.T("print.close"), primary: false);
    }

    private void DrawSection(Graphics g, Row row)
    {
        Font font = Ui(10.4f, FontStyle.Bold);
        using var brush = new SolidBrush(Colors.TextFaint);
        g.DrawString(row.Label, font, brush, row.Bounds.Left, row.Bounds.Top + S(4f));
    }

    private void DrawChoiceRow(Graphics g, Row row)
    {
        Font labelFont = Ui(10.2f);
        using (var labelBrush = new SolidBrush(Colors.TextMuted))
        {
            g.DrawString(row.Label, labelFont, labelBrush, row.Bounds.Left, row.Bounds.Top);
        }

        RectangleF field = row.Field;
        bool open = _openChoice == row.Id;
        bool hovered = row.Enabled && _hover == row.Id;
        using (GraphicsPath path = PaintContext.RoundedPath(field, S(7f)))
        using (var fill = new SolidBrush(row.Enabled ? (_theme.IsDark ? Colors.Elevated : Colors.Canvas) : Colors.Canvas))
        using (var border = new Pen(
                   !row.Enabled ? Colors.Border : open || hovered ? Colors.Accent : Colors.Border,
                   MathF.Max(1f, S(1.2f))))
        {
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }

        string value = row.Options.Length > 0 && row.Selected >= 0 && row.Selected < row.Options.Length
            ? row.Options[row.Selected]
            : row.Value;
        Font font = Ui(11.6f);
        string shown = FitText(value, font, field.Width - S(36f));
        float y = field.Top + ((field.Height - _fonts.Metrics(font).LineSpacing) / 2f);
        using (var textBrush = new SolidBrush(row.Enabled ? Colors.Text : Colors.TextFaint))
        {
            g.DrawString(shown, font, textBrush, field.Left + S(10f), y);
        }

        if (row.Enabled)
        {
            float cx = field.Right - S(18f);
            float cy = field.Top + (field.Height / 2f);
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
    }

    private void DrawMarkerRow(Graphics g, Row row, bool radio)
    {
        RectangleF marker = MarkerRect(row.Bounds);
        bool hovered = row.Enabled && _hover == row.Id;
        DrawMarker(g, marker, row.Checked, radio, hovered);
        Font font = Ui(11.2f);
        using var brush = new SolidBrush(row.Enabled ? Colors.Text : Colors.TextFaint);
        float y = row.Bounds.Top + ((row.Bounds.Height - _fonts.Metrics(font).LineSpacing) / 2f);
        string label = FitText(row.Label, font, row.Bounds.Right - (marker.Right + S(8f)));
        g.DrawString(label, font, brush, marker.Right + S(8f), y);
    }

    private void DrawRangeRow(Graphics g, Row row)
    {
        RectangleF marker = MarkerRect(row.Bounds);
        DrawMarker(g, marker, row.Checked, radio: true, hovered: _hover == "range");
        Font font = Ui(11.2f);
        using (var brush = new SolidBrush(Colors.Text))
        {
            float maxWidth = MathF.Max(S(30f), _fromRect.Left - S(8f) - (marker.Right + S(8f)));
            string label = FitText(row.Label, font, maxWidth);
            float y = row.Bounds.Top + ((row.Bounds.Height - _fonts.Metrics(font).LineSpacing) / 2f);
            g.DrawString(label, font, brush, marker.Right + S(8f), y);
        }

        DrawNumberField(g, _fromRect, _fromText, focused: _focusField == "from", enabled: _rangeSome);
        DrawNumberField(g, _toRect, _toText, focused: _focusField == "to", enabled: _rangeSome);

        string dash = "–";
        float dashW = _fonts.Measure(dash, font);
        float dashX = ((_fromRect.Right + _toRect.Left) / 2f) - (dashW / 2f);
        float dashY = row.Bounds.Top + ((row.Bounds.Height - _fonts.Metrics(font).LineSpacing) / 2f);
        using (var dashBrush = new SolidBrush(_rangeSome ? Colors.TextMuted : Colors.TextFaint))
        {
            g.DrawString(dash, font, dashBrush, dashX, dashY);
        }
    }

    private void DrawNumberRow(Graphics g, Row row)
    {
        Font font = Ui(11.4f);
        float labelY = row.Bounds.Top + ((row.Bounds.Height - _fonts.Metrics(font).LineSpacing) / 2f);
        using (var labelBrush = new SolidBrush(Colors.Text))
        {
            g.DrawString(FitText(row.Label, font, row.Field.Left - S(10f) - row.Bounds.Left), font, labelBrush, row.Bounds.Left, labelY);
        }

        DrawNumberField(g, row.Field, row.Value, focused: _focusField == row.Id, enabled: true);
    }

    private RectangleF MarkerRect(RectangleF row)
    {
        float size = S(15f);
        return new RectangleF(row.Left + S(1f), row.Top + ((row.Height - size) / 2f), size, size);
    }

    private void DrawMarker(Graphics g, RectangleF box, bool selected, bool radio, bool hovered)
    {
        if (!radio)
        {
            using GraphicsPath path = PaintContext.RoundedPath(box, S(3f));
            using var fill = new SolidBrush(selected ? Colors.Accent : Colors.Surface);
            using var pen = new Pen(hovered || selected ? Colors.Accent : Colors.BorderStrong, MathF.Max(1f, S(1.2f)));
            g.FillPath(fill, path);
            g.DrawPath(pen, path);
            if (selected)
            {
                using var tick = new Pen(Colors.AccentText, MathF.Max(1.4f, S(1.8f)))
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round,
                };
                g.DrawLines(
                    tick,
                [
                    new PointF(box.Left + (box.Width * 0.24f), box.Top + (box.Height * 0.52f)),
                    new PointF(box.Left + (box.Width * 0.44f), box.Top + (box.Height * 0.72f)),
                    new PointF(box.Left + (box.Width * 0.78f), box.Top + (box.Height * 0.28f)),
                ]);
            }

            return;
        }

        using (var ring = new Pen(selected || hovered ? Colors.Accent : Colors.BorderStrong, MathF.Max(1.2f, S(1.4f))))
        {
            g.DrawEllipse(ring, box);
        }

        if (selected)
        {
            using var dot = new SolidBrush(Colors.Accent);
            float d = box.Width * 0.44f;
            g.FillEllipse(dot, box.Left + ((box.Width - d) / 2f), box.Top + ((box.Height - d) / 2f), d, d);
        }
    }

    private void DrawNumberField(Graphics g, RectangleF rect, string text, bool focused, bool enabled)
    {
        if (rect.Width <= 0f || rect.Height <= 0f)
        {
            return;
        }

        using (GraphicsPath path = PaintContext.RoundedPath(rect, S(6f)))
        using (var fill = new SolidBrush(enabled ? (_theme.IsDark ? Colors.Elevated : Colors.Surface) : Colors.Canvas))
        using (var border = new Pen(
                   focused ? Colors.Accent : enabled ? Colors.BorderStrong : Colors.Border,
                   MathF.Max(1f, S(focused ? 1.6f : 1.1f))))
        {
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }

        Font font = Ui(11.4f);
        float y = rect.Top + ((rect.Height - _fonts.Metrics(font).LineSpacing) / 2f);
        using (var textBrush = new SolidBrush(enabled ? Colors.Text : Colors.TextFaint))
        {
            g.DrawString(text, font, textBrush, rect.Left + S(8f), y);
        }

        if (focused)
        {
            float w = _fonts.Measure(text, font);
            float cx = rect.Left + S(8f) + w + S(1f);
            using var caret = new Pen(Colors.Text, MathF.Max(1f, S(1f)));
            g.DrawLine(caret, cx, rect.Top + S(6f), cx, rect.Bottom - S(6f));
        }
    }

    private void DrawNavButton(Graphics g, RectangleF rect, bool left, bool enabled)
    {
        string id = left ? "prev" : "next";
        bool hovered = enabled && _hover == id;
        using (GraphicsPath path = PaintContext.RoundedPath(rect, S(8f)))
        using (var fill = new SolidBrush(hovered ? Colors.Hover : (_theme.IsDark ? Colors.Elevated : Colors.Surface)))
        using (var border = new Pen(hovered ? Colors.BorderStrong : Colors.Border, MathF.Max(1f, S(1f))))
        {
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }

        float cx = rect.Left + (rect.Width / 2f);
        float cy = rect.Top + (rect.Height / 2f);
        float d = S(4.5f);
        using var chevron = new Pen(enabled ? Colors.Text : Colors.TextFaint, MathF.Max(1.4f, S(1.8f)))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };
        if (left)
        {
            g.DrawLines(
                chevron,
            [
                new PointF(cx + (d * 0.6f), cy - d),
                new PointF(cx - (d * 0.6f), cy),
                new PointF(cx + (d * 0.6f), cy + d),
            ]);
        }
        else
        {
            g.DrawLines(
                chevron,
            [
                new PointF(cx - (d * 0.6f), cy - d),
                new PointF(cx + (d * 0.6f), cy),
                new PointF(cx - (d * 0.6f), cy + d),
            ]);
        }
    }

    private void DrawButton(
        Graphics g,
        RectangleF rect,
        string id,
        string text,
        bool primary,
        bool active = false,
        bool enabled = true)
    {
        bool hovered = enabled && _hover == id;
        Color fill;
        Color textColor;
        Color borderColor;
        if (primary)
        {
            fill = !enabled ? Colors.Border : hovered ? ControlPaint.Light(Colors.Accent, 0.22f) : Colors.Accent;
            textColor = enabled ? Colors.AccentText : Colors.TextFaint;
            borderColor = enabled ? Colors.Accent : Colors.Border;
        }
        else
        {
            fill = active ? Colors.AccentSoft : hovered ? Colors.Hover : (_theme.IsDark ? Colors.Elevated : Colors.Surface);
            textColor = !enabled ? Colors.TextFaint : active ? Colors.Accent : Colors.Text;
            borderColor = active ? Colors.Accent : hovered ? Colors.BorderStrong : Colors.Border;
        }

        using (GraphicsPath path = PaintContext.RoundedPath(rect, S(8f)))
        using (var brush = new SolidBrush(fill))
        using (var pen = new Pen(borderColor, MathF.Max(1f, S(1f))))
        {
            g.FillPath(brush, path);
            g.DrawPath(pen, path);
        }

        Font font = primary ? Ui(11.8f, FontStyle.Bold) : Ui(11.4f);
        float textW = _fonts.Measure(text, font);
        float y = rect.Top + ((rect.Height - _fonts.Metrics(font).LineSpacing) / 2f);
        using var textBrush = new SolidBrush(textColor);
        g.DrawString(text, font, textBrush, rect.Left + ((rect.Width - textW) / 2f), y);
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

    private List<string> WrapText(string text, Font font, float maxWidth, int maxLines)
    {
        var lines = new List<string>();
        if (string.IsNullOrWhiteSpace(text) || maxWidth <= 0f || maxLines <= 0)
        {
            return lines;
        }

        string[] words = text.Replace('\r', ' ').Replace('\n', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int index = 0;
        while (index < words.Length && lines.Count < maxLines)
        {
            string line = string.Empty;
            while (index < words.Length)
            {
                string word = words[index];
                string candidate = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && _fonts.Measure(candidate, font) > maxWidth)
                {
                    break;
                }

                if (line.Length == 0 && _fonts.Measure(word, font) > maxWidth)
                {
                    line = FitText(word, font, maxWidth);
                    index++;
                    break;
                }

                line = candidate;
                index++;
            }

            lines.Add(line);
        }

        if (index < words.Length && lines.Count == maxLines)
        {
            string last = lines[^1];
            while (last.Length > 1 && _fonts.Measure(last + "…", font) > maxWidth)
            {
                last = last[..^1];
            }

            lines[^1] = last.TrimEnd() + "…";
        }

        return lines;
    }

    // ------------------------------------------------------------------ input
    private Row? RowAt(Point point)
    {
        if (!_sidebarContentRect.Contains(point))
        {
            return null;
        }

        foreach (Row row in _rows)
        {
            if (row.Kind != RowKind.Section && row.Bounds.Contains(point))
            {
                return row;
            }
        }

        return null;
    }

    private string HitAt(Point point)
    {
        if (_fromRect.Contains(point))
        {
            return "from";
        }

        if (_toRect.Contains(point))
        {
            return "to";
        }

        Row? row = RowAt(point);
        if (row is not null)
        {
            return row.Kind switch
            {
                RowKind.Range => "range",
                RowKind.Choice => row.Enabled ? row.Id : string.Empty,
                RowKind.Button => row.Enabled ? row.Id : string.Empty,
                RowKind.Check => row.Id,
                RowKind.Radio => row.Id,
                RowKind.Number => row.Id,
                _ => string.Empty,
            };
        }

        if (_printRect.Contains(point))
        {
            return "print";
        }

        if (_closeRect.Contains(point))
        {
            return "close";
        }

        if (_prevRect.Contains(point))
        {
            return _pageIndex > 0 ? "prev" : string.Empty;
        }

        if (_nextRect.Contains(point))
        {
            return _pageIndex < _pageCount - 1 ? "next" : string.Empty;
        }

        if (_fitPageRect.Contains(point))
        {
            return "fitpage";
        }

        if (_fitWidthRect.Contains(point))
        {
            return "fitwidth";
        }

        return string.Empty;
    }

    private readonly record struct PreviewFrame(RectangleF Paper, float Scale, float MaxScroll);

    private sealed class Row
    {
        public required RowKind Kind { get; init; }
        public required string Id { get; init; }
        public string Label { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public bool Checked { get; set; }
        public bool Enabled { get; set; } = true;
        public float Height { get; set; }
        public RectangleF Bounds { get; set; }
        public RectangleF Field { get; set; }
        public string[] Options { get; set; } = [];
        public int Selected { get; set; }
    }
}
