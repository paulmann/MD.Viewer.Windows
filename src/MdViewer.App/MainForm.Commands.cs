using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Printing;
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

/// <summary>W16: command dispatch, find-in-files, completion context and key-binding entry points.</summary>
public sealed partial class MainForm
{
    public bool ExecuteCommand(string commandId)
    {
        switch (commandId)
        {
            case "open":
                OpenFileDialog();
                return true;
            case "openUrl":
                OpenUrlDialog();
                return true;
            case "save":
                SaveActive(false);
                return true;
            case "saveAs":
                SaveActive(true);
                return true;
            case "closeTab":
                if (_active is not null)
                {
                    CloseSession(_sessions.IndexOf(_active));
                }

                return true;
            case "newTab":
                OpenUntitled();
                return true;
            case "nextTab":
                if (_sessions.Count > 1 && _active is not null)
                {
                    ActivateSession((_sessions.IndexOf(_active) + 1) % _sessions.Count);
                }

                return true;
            case "reload":
                ReloadActive();
                return true;
            case "reloadAll":
                ReloadAllTabs();
                return true;
            case "back":
                GoBack();
                return true;
            case "forward":
                GoForward();
                return true;
            case "find":
                ShowFind();
                return true;
            case "findAgain":
                ShowFind();
                return true;
            case "replace":
                ShowReplace();
                return true;
            case "findInFiles":
                ShowFindInFiles();
                return true;
            case "commandPalette":
                ShowCommandPalette();
                return true;
            case "print":
                PrintDocument();
                return true;
            case "modeRendered":
                SetMode(ViewMode.Rendered);
                return true;
            case "modeSource":
                SetMode(ViewMode.Source);
                return true;
            case "modeEditor":
                SetMode(ViewMode.Editor);
                return true;
            case "cycleMode":
                SetMode((ViewMode)(((int)_mode + 1) % 3));
                return true;
            case "toggleTheme":
                ToggleTheme();
                return true;
            case "copyMarkdown":
                CopyAsMarkdown();
                return true;
            case "copyHtml":
                CopyHtml();
                return true;
            case "zoomIn":
                SetZoom(_theme.Scale + 0.1f);
                return true;
            case "zoomOut":
                SetZoom(_theme.Scale - 0.1f);
                return true;
            case "zoomReset":
                SetZoom(1f);
                return true;
            case "toggleOutline":
                ToggleOutline();
                return true;
            case "togglePreview":
                TogglePreview();
                return true;
            case "shortcuts":
                ShowShortcuts();
                return true;
            case "preferences":
                ShowPreferences();
                return true;
            default:
                return false;
        }
    }

    /// <summary>Development: opens the File menu and reports each submenu's rectangle and monitor.</summary>
    public List<(string Name, Rectangle Bounds, bool SameScreen)> DescribeSubmenus()
    {
        var result = new List<(string Name, Rectangle Bounds, bool SameScreen)>();
        ContextMenuStrip menu = ShowFileMenu();
        Screen screen = Screen.FromRectangle(menu.Bounds);
        foreach (ToolStripItem item in menu.Items)
        {
            if (item is not ToolStripMenuItem { DropDownItems.Count: > 0 } parent)
            {
                continue;
            }

            parent.ShowDropDown();
            Rectangle bounds = parent.DropDown.Bounds;
            result.Add((parent.Text ?? string.Empty, bounds, Screen.FromRectangle(bounds).Equals(screen)));
            parent.HideDropDown();
        }

        menu.Close();
        return result;
    }

    /// <summary>Ctrl+K contents: commands, the open document's headings and recent files.</summary>
    public List<PaletteItem> BuildPaletteItems()
    {
        var items = new List<PaletteItem>();
        bool hasDoc = _active?.Document is not null;
        bool hasPath = _active?.Path is not null;

        items.Add(new PaletteItem(L.T("menu.open"), "Ctrl+O", OpenFileDialog));
        items.Add(new PaletteItem(L.T("menu.openUrl"), "Ctrl+L", OpenUrlDialog));
        if (hasDoc)
        {
            string path = _active!.Path ?? string.Empty;
            items.Add(new PaletteItem(L.T("menu.save"), path, () => SaveActive(false)));
            items.Add(new PaletteItem(L.T("menu.saveAs"), string.Empty, () => SaveActive(true)));
            items.Add(new PaletteItem(L.T("menu.reload"), path, ReloadActive));
            items.Add(new PaletteItem(L.T("menu.copyMarkdown"), "Ctrl+Shift+C", () => CopyAsMarkdown()));
            items.Add(new PaletteItem(L.T("menu.copyHtml"), "Ctrl+Shift+H", () => CopyHtml()));
            items.Add(new PaletteItem(L.T("menu.copyHtmlFragment"), string.Empty, () => CopyHtmlFragment()));
            items.Add(new PaletteItem(L.T("menu.stats"), string.Empty, ShowStatistics));
            items.Add(new PaletteItem(L.T("menu.exportHtml"), string.Empty, () => Export("html")));
            items.Add(new PaletteItem(L.T("menu.exportPdf"), string.Empty, () => Export("pdf")));
            items.Add(new PaletteItem(L.T("menu.close"), "Ctrl+W", () =>
            {
                if (_active is not null)
                {
                    CloseSession(_sessions.IndexOf(_active));
                }
            }));

            if (_active.Document is { } document)
            {
                foreach (HeadingInfo heading in document.Outline)
                {
                    HeadingInfo captured = heading;
                    items.Add(new PaletteItem(
                        heading.Text.Length == 0 ? "(untitled)" : heading.Text,
                        $"H{heading.Level} · {heading.Line}",
                        () => GoToHeading(captured)));
                }
            }
        }

        if (hasDoc && ShouldShowExternalImagesBar())
        {
            items.Add(new PaletteItem(L.T("externalImages.allow"), L.T("externalImages.blocked"), AllowExternalImagesForActiveDocument));
        }

        if (hasPath)
        {
            string path = _active!.Path!;
            items.Add(new PaletteItem(L.T("menu.copyPath"), path, () => CopyFilePath()));
            items.Add(new PaletteItem(L.T("menu.copyName"), DocumentSource.DisplayName(path), () => CopyFileName()));
            items.Add(new PaletteItem(L.T("menu.openExternal"), path, OpenInExternalEditor));
        }

        items.Add(new PaletteItem(L.T("menu.reloadAll"), "Shift+F5", () => ReloadAllTabs()));
        items.Add(new PaletteItem(L.T("mode.render"), "Ctrl+R", () => SetMode(ViewMode.Rendered)));
        items.Add(new PaletteItem(L.T("mode.source"), "Ctrl+U", () => SetMode(ViewMode.Source)));
        items.Add(new PaletteItem(L.T("mode.editor"), "Ctrl+E", () => SetMode(ViewMode.Editor)));
        items.Add(new PaletteItem(L.T("menu.theme"), "Ctrl+Shift+L", ToggleTheme));
        items.Add(new PaletteItem(L.T("menu.preferences"), "Ctrl+,", ShowPreferences));

        foreach (string recent in RecentFiles.Visible(_settings.Recent))
        {
            string captured = recent;
            items.Add(new PaletteItem(DocumentSource.DisplayName(captured), captured, () => OpenFromShell(captured)));
        }

        return items;
    }

    /// <summary>Shift+F5: reloads every clean tab from disk; unsaved edits stay untouched.</summary>
    public int ReloadAllTabs()
    {
        int reloaded = 0;
        foreach (Session session in _sessions.ToList())
        {
            if (session.Path is null || session.Dirty)
            {
                continue;
            }

            if (ReloadSession(session, forced: null, showToast: false))
            {
                reloaded++;
            }
        }

        if (!ReferenceEquals(_active, null))
        {
            _renderer.Images.AllowRemoteImages = _active.AllowExternalImages;
            _renderer.SetDocument(_active.Document);
            UpdateExternalImagesBar();
            _view.RebindLayout();
            _outline.SetDocument(_active.Document);
            _outline.SetHeader(_active.Title, Stats(_active));
            SyncGlossary();
            _suppressEditorEvents = true;
            _editor.Text = _active.Text;
            _suppressEditorEvents = false;
            _editor.Dirty = _active.Dirty;
            UpdateStatus();
        }

        Toast(string.Format(System.Globalization.CultureInfo.CurrentCulture, L.T("toast.reloadedAll"), reloaded));
        return reloaded;
    }

    /// <summary>F1: the open document's Markdown source, unchanged, as UnicodeText.</summary>
    public bool CopyAsMarkdown()
    {
        if (!RequireDocument())
        {
            return false;
        }

        try
        {
            ClipboardSupport.SetTextWithRetry(_active!.Text);
            Toast(L.T("toast.copiedMarkdown"));
            return true;
        }
        catch (Exception ex)
        {
            Toast(ex.Message);
            return false;
        }
    }

    /// <summary>F1/F2: the standalone HTML export as CF_HTML (+ UnicodeText).</summary>
    public bool CopyHtml()
    {
        if (!RequireDocument())
        {
            return false;
        }

        MarkdownDocument document = _active!.Document!;
        if (document.Source.Text.Length > 200_000)
        {
            MarkdownDocument snapshot = document;
            _ = Task.Run(() => RenderedHtmlExporter.ToHtml(snapshot), CancellationToken.None).ContinueWith(
                task =>
                {
                    if (IsDisposed)
                    {
                        return;
                    }

                    try
                    {
                        BeginInvoke(() =>
                        {
                            try
                            {
                                if (task.IsFaulted)
                                {
                                    Toast(task.Exception?.GetBaseException().Message ?? L.T("toast.noDocument"));
                                    return;
                                }

                                ClipboardSupport.SetDocumentHtml(task.Result);
                                Toast(L.T("toast.copiedHtml"));
                            }
                            catch (Exception ex)
                            {
                                Toast(ex.Message);
                            }
                        });
                    }
                    catch (InvalidOperationException)
                    {
                        // the window closed while the export was running
                    }
                },
                CancellationToken.None);
            return true;
        }

        try
        {
            ClipboardSupport.SetDocumentHtml(RenderedHtmlExporter.ToHtml(document));
            Toast(L.T("toast.copiedHtml"));
            return true;
        }
        catch (Exception ex)
        {
            Toast(ex.Message);
            return false;
        }
    }

    /// <summary>F5: body-only HTML fragment for pasting into an existing page or e-mail.</summary>
    public bool CopyHtmlFragment()
    {
        if (!RequireDocument())
        {
            return false;
        }

        try
        {
            ClipboardSupport.SetFragmentHtml(RenderedHtmlExporter.ToHtmlFragment(_active!.Document!));
            Toast(L.T("toast.copiedHtml"));
            return true;
        }
        catch (Exception ex)
        {
            Toast(ex.Message);
            return false;
        }
    }

    public bool CopyFilePath()
    {
        if (_active?.Path is not { Length: > 0 } path)
        {
            Toast(L.T("toast.noFile"));
            return false;
        }

        try
        {
            Clipboard.SetText(path, TextDataFormat.UnicodeText);
            Toast(L.T("toast.copiedPath"));
            return true;
        }
        catch (Exception ex)
        {
            Toast(ex.Message);
            return false;
        }
    }

    private static void AddViewItem(ToolStripMenuItem parent, string text, bool isChecked, Action action)
    {
        var item = new ToolStripMenuItem(text) { Checked = isChecked, CheckOnClick = false };
        item.Click += (_, _) => action();
        parent.DropDownItems.Add(item);
    }

    private static string ShortcutText(Keys keys)
    {
        if (keys == Keys.None)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        if (keys.HasFlag(Keys.Control))
        {
            sb.Append("Ctrl+");
        }

        if (keys.HasFlag(Keys.Shift))
        {
            sb.Append("Shift+");
        }

        if (keys.HasFlag(Keys.Alt))
        {
            sb.Append("Alt+");
        }

        sb.Append(keys & Keys.KeyCode);
        return sb.ToString();
    }

    private void UpdateCompletionContext()
    {
        if (_active is null)
        {
            _editor.CompletionContext = CompletionContext.Empty;
            return;
        }

        var anchors = new List<string>();
        if (_active.Document is not null)
        {
            foreach (HeadingInfo heading in _active.Document.Outline)
            {
                anchors.Add(heading.Id);
            }
        }

        var files = new List<string>();
        if (_active.Path is { Length: > 0 } path && !MdViewer.Core.Text.DocumentSource.IsWebUrl(path))
        {
            try
            {
                string? folder = Path.GetDirectoryName(path);
                if (folder is not null)
                {
                    foreach (string file in Directory.EnumerateFiles(folder).Take(200))
                    {
                        files.Add(Path.GetFileName(file));
                    }
                }
            }
            catch
            {
                // completion files are best effort
            }
        }

        _editor.CompletionContext = new CompletionContext { Anchors = anchors, Files = files };
    }

    private void ShowKeyBindings()
    {
        using var dialog = new KeyBindingsDialog(_keyMap, _theme);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.ResultMap is null)
        {
            return;
        }

        _keyMap = dialog.ResultMap;
        _settings.KeyBindingsJson = _keyMap.ToJson();
        _settings.Save();
        Toast(L.T("keys.saved"));
    }

    private void ShowFindInFiles()
    {
        string? folder = _active?.Path is { Length: > 0 } path && !MdViewer.Core.Text.DocumentSource.IsWebUrl(path)
            ? Path.GetDirectoryName(path)
            : null;
        using var dialog = new FindInFilesDialog(folder);
        dialog.ShowDialog(this);
    }

    private ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip { ShowImageMargin = false, Renderer = new ToolStripProfessionalRenderer() };
        bool hasDoc = _active?.Document is not null;
        bool hasPath = _active?.Path is not null;

        string MenuChord(string? commandId, Keys fallback)
        {
            if (!string.IsNullOrEmpty(commandId))
            {
                string current = _keyMap.ChordFor(commandId);
                if (current.Length > 0)
                {
                    return current;
                }
            }

            return ShortcutText(fallback);
        }

        void Add(string text, Action action, Keys shortcut = Keys.None, bool enabled = true, string? commandId = null)
        {
            var item = new ToolStripMenuItem(text)
            {
                ShortcutKeyDisplayString = MenuChord(commandId, shortcut),
                Enabled = enabled,
            };
            item.Click += (_, _) => action();
            menu.Items.Add(item);
        }

        void AddTo(ToolStripMenuItem parent, string text, Action action, Keys shortcut = Keys.None, bool enabled = true, string? commandId = null)
        {
            var item = new ToolStripMenuItem(text)
            {
                ShortcutKeyDisplayString = MenuChord(commandId, shortcut),
                Enabled = enabled,
            };
            item.Click += (_, _) => action();
            parent.DropDownItems.Add(item);
        }

        void Separator() => menu.Items.Add(new ToolStripSeparator());

        Add(L.T("menu.open"), OpenFileDialog, Keys.Control | Keys.O, true, "open");
        Add(L.T("menu.openUrl"), OpenUrlDialog, Keys.Control | Keys.L, true, "openUrl");

        var recent = new ToolStripMenuItem(L.T("menu.recent"));
        List<string> recentPaths = RecentFiles.Visible(_settings.Recent);
        if (recentPaths.Count == 0)
        {
            recent.DropDownItems.Add(new ToolStripMenuItem(L.T("menu.recent.empty")) { Enabled = false });
        }
        else
        {
            foreach (string recentPath in recentPaths)
            {
                string captured = recentPath;
                var item = new ToolStripMenuItem(captured);
                item.Click += (_, _) => OpenFromShell(captured);
                recent.DropDownItems.Add(item);
            }
        }

        if (_settings.Recent.Count > 0)
        {
            recent.DropDownItems.Add(new ToolStripSeparator());
            var clear = new ToolStripMenuItem(L.T("menu.recent.clear"));
            clear.Click += (_, _) =>
            {
                _settings.Recent.Clear();
                _settings.Save();
            };
            recent.DropDownItems.Add(clear);
        }

        menu.Items.Add(recent);

        Add(L.T("menu.reload"), ReloadActive, Keys.F5, hasDoc, "reload");
        Add(L.T("menu.reloadAll"), () => ReloadAllTabs(), Keys.Shift | Keys.F5, _sessions.Count > 0, "reloadAll");
        Add(L.T("menu.back"), () => GoBack(), Keys.Alt | Keys.Left, CanGoBack, "back");
        Add(L.T("menu.forward"), () => GoForward(), Keys.Alt | Keys.Right, CanGoForward, "forward");
        Separator();
        Add(L.T("menu.save"), () => SaveActive(false), Keys.Control | Keys.S, hasDoc, "save");
        Add(L.T("menu.saveAs"), () => SaveActive(true), Keys.Control | Keys.Shift | Keys.S, hasDoc, "saveAs");
        Add(L.T("menu.copyPath"), () => CopyFilePath(), Keys.None, hasPath);
        Add(L.T("menu.copyName"), () => CopyFileName(), Keys.None, hasPath);
        Separator();

        var edit = new ToolStripMenuItem(L.T("menu.edit"));
        AddTo(edit, L.T("menu.copyMarkdown"), () => CopyAsMarkdown(), Keys.Control | Keys.Shift | Keys.C, hasDoc, "copyMarkdown");
        AddTo(edit, L.T("menu.copyHtml"), () => CopyHtml(), Keys.Control | Keys.Shift | Keys.H, hasDoc, "copyHtml");
        AddTo(edit, L.T("menu.copyHtmlFragment"), () => CopyHtmlFragment(), Keys.None, hasDoc);
        AddTo(edit, L.T("menu.copyAll"), CopyAllText, Keys.None, hasDoc);
        AddTo(edit, L.T("menu.replace"), ShowReplace, Keys.Control | Keys.H, hasDoc, "replace");
        AddTo(edit, L.T("menu.findInFiles"), ShowFindInFiles, Keys.Control | Keys.Shift | Keys.F, true, "findInFiles");
        AddTo(edit, L.T("menu.keyBindings"), ShowKeyBindings, Keys.None, true);

        bool editorReady = _mode == ViewMode.Editor && hasDoc;
        var format = new ToolStripMenuItem(L.T("menu.format")) { Enabled = editorReady };
        AddTo(format, L.T("fmt.h1"), () => _editor.ApplyFormat(FormatKind.Heading1), Keys.Control | Keys.D1, editorReady);
        AddTo(format, L.T("fmt.h2"), () => _editor.ApplyFormat(FormatKind.Heading2), Keys.Control | Keys.D2, editorReady);
        AddTo(format, L.T("fmt.h3"), () => _editor.ApplyFormat(FormatKind.Heading3), Keys.Control | Keys.D3, editorReady);
        format.DropDownItems.Add(new ToolStripSeparator());
        AddTo(format, L.T("fmt.bold"), () => _editor.ApplyFormat(FormatKind.Bold), Keys.Control | Keys.B, editorReady);
        AddTo(format, L.T("fmt.italic"), () => _editor.ApplyFormat(FormatKind.Italic), Keys.Control | Keys.I, editorReady);
        AddTo(format, L.T("fmt.strike"), () => _editor.ApplyFormat(FormatKind.Strike), Keys.Control | Keys.Shift | Keys.X, editorReady);
        AddTo(format, L.T("fmt.code"), () => _editor.ApplyFormat(FormatKind.InlineCode), Keys.None, editorReady);
        format.DropDownItems.Add(new ToolStripSeparator());
        AddTo(format, L.T("fmt.quote"), () => _editor.ApplyFormat(FormatKind.Quote), Keys.None, editorReady);
        AddTo(format, L.T("fmt.bullet"), () => _editor.ApplyFormat(FormatKind.BulletList), Keys.None, editorReady);
        AddTo(format, L.T("fmt.numbered"), () => _editor.ApplyFormat(FormatKind.NumberedList), Keys.None, editorReady);
        AddTo(format, L.T("fmt.task"), () => _editor.ApplyFormat(FormatKind.TaskList), Keys.None, editorReady);
        format.DropDownItems.Add(new ToolStripSeparator());
        AddTo(format, L.T("fmt.codeBlock"), () => _editor.ApplyFormat(FormatKind.CodeBlock), Keys.Control | Keys.Shift | Keys.K, editorReady);
        AddTo(format, L.T("fmt.mathBlock"), () => _editor.ApplyFormat(FormatKind.MathBlock), Keys.None, editorReady);
        AddTo(format, L.T("fmt.mermaidBlock"), () => _editor.ApplyFormat(FormatKind.MermaidBlock), Keys.None, editorReady);
        format.DropDownItems.Add(new ToolStripSeparator());
        AddTo(format, L.T("fmt.link"), () => _editor.ApplyFormat(FormatKind.Link), Keys.Control | Keys.K, editorReady);
        AddTo(format, L.T("fmt.image"), () => _editor.ApplyFormat(FormatKind.Image), Keys.None, editorReady);
        AddTo(format, L.T("fmt.table"), () => _editor.ApplyFormat(FormatKind.Table), Keys.None, editorReady);
        AddTo(format, L.T("fmt.hr"), () => _editor.ApplyFormat(FormatKind.HorizontalRule), Keys.None, editorReady);
        AddTo(format, L.T("fmt.toggleTask"), () => _editor.ApplyFormat(FormatKind.ToggleTask), Keys.None, editorReady);
        format.DropDownItems.Add(new ToolStripSeparator());
        AddTo(format, L.T("fmt.tableEditor"), ShowTableEditor, Keys.None, editorReady);
        AddTo(format, L.T("fmt.symbols"), ShowSymbolPalette, Keys.None, editorReady);
        edit.DropDownItems.Add(format);
        menu.Items.Add(edit);

        var encoding = new ToolStripMenuItem(L.T("menu.encoding"));
        AddTo(encoding, L.T("menu.encoding.utf8"), () => ReloadWithEncoding(TextEncodingKind.Utf8), Keys.None, hasPath);
        AddTo(encoding, L.T("menu.encoding.utf16"), () => ReloadWithEncoding(TextEncodingKind.Utf16LE), Keys.None, hasPath);
        AddTo(encoding, L.T("menu.encoding.cp1251"), () => ReloadWithEncoding(TextEncodingKind.Windows1251), Keys.None, hasPath);
        menu.Items.Add(encoding);

        Add(L.T("menu.openExternal"), OpenInExternalEditor, Keys.None, hasPath);
        Add(L.T("menu.chooseExternal"), ChooseExternalEditor, Keys.None, true);
        Separator();
        Add(L.T("menu.exportHtml"), () => Export("html"), Keys.None, hasDoc);
        Add(L.T("menu.exportText"), () => Export("text"), Keys.None, hasDoc);
        Add(L.T("menu.exportPng"), () => Export("png"), Keys.None, hasDoc);
        Add(L.T("menu.exportPdf"), () => Export("pdf"), Keys.None, hasDoc);
        Add(L.T("menu.exportEpub"), () => Export("epub"), Keys.None, hasDoc);
        Add(L.T("menu.exportSvg"), () => Export("svg"), Keys.None, hasDoc);
        Separator();

        Add(L.T("menu.print"), PrintDocument, Keys.Control | Keys.P, hasDoc, "print");
        Separator();

        var view = new ToolStripMenuItem(L.T("menu.view"));
        AddViewItem(view, L.T("menu.outline"), _outlineVisible, ToggleOutline);
        AddViewItem(view, L.T("menu.preview"), _previewVisible, TogglePreview);
        AddViewItem(view, L.T("menu.rememberMode"), _settings.RememberMode, () =>
        {
            _settings.RememberMode = !_settings.RememberMode;
        });
        AddViewItem(view, L.T("menu.lineNumbers"), _lineNumbers, () =>
        {
            _lineNumbers = !_lineNumbers;
            _settings.LineNumbers = _lineNumbers;
            _editor.ShowLineNumbers = _lineNumbers;
            _renderer.Settings = _renderer.Settings with { CodeLineNumbers = _lineNumbers };
            _renderer.Invalidate();
            _view.RebindLayout();
            _editor.Invalidate();
        });
        AddViewItem(view, L.T("menu.wrapCode"), _wrapCode, () =>
        {
            _wrapCode = !_wrapCode;
            _settings.WrapCode = _wrapCode;
            _renderer.Settings = _renderer.Settings with { WrapCode = _wrapCode };
            _renderer.Invalidate();
            _view.RebindLayout();
        });
        AddViewItem(view, L.T("menu.collapseCode"), _collapseCode, () =>
        {
            _collapseCode = !_collapseCode;
            _settings.CollapseCode = _collapseCode;
            _renderer.Settings = _renderer.Settings with { CollapseCode = _collapseCode };
            _renderer.Invalidate();
            _view.RebindLayout();
        });
        AddViewItem(view, L.T("menu.focusMode"), _focusMode, () =>
        {
            _focusMode = !_focusMode;
            _settings.FocusMode = _focusMode;
            _settings.Save();
            _view.FocusMode = _focusMode;
            _view.Invalidate();
        });

        var fontSizeMenu = new ToolStripMenuItem(L.T("menu.fontSize"));
        foreach (float size in new[] { 14f, 16f, 18f, 20f, 22f })
        {
            float captured = size;
            var item = new ToolStripMenuItem(
                captured.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " px")
            {
                Checked = Math.Abs(_readingFontSize - captured) < 0.01f,
            };
            item.Click += (_, _) => SetReadingFontSize(captured, persist: true);
            fontSizeMenu.DropDownItems.Add(item);
        }

        view.DropDownItems.Add(fontSizeMenu);

        var lineHeightMenu = new ToolStripMenuItem(L.T("menu.lineHeight"));
        foreach (float height in new[] { 1.4f, 1.62f, 1.8f, 2f })
        {
            float captured = height;
            var item = new ToolStripMenuItem(
                captured.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture))
            {
                Checked = Math.Abs(_readingLineHeight - captured) < 0.01f,
            };
            item.Click += (_, _) => SetReadingLineHeight(captured, persist: true);
            lineHeightMenu.DropDownItems.Add(item);
        }

        view.DropDownItems.Add(lineHeightMenu);

        var readingFontMenu = new ToolStripMenuItem(L.T("menu.readingFont"));
        var defaultFontItem = new ToolStripMenuItem(L.T("menu.fontDefault"))
        {
            Checked = _readingFont.Length == 0,
        };
        defaultFontItem.Click += (_, _) => SetReadingFont(string.Empty, persist: true);
        readingFontMenu.DropDownItems.Add(defaultFontItem);
        foreach (string family in new[] { "Segoe UI", "Calibri", "Cambria", "Georgia", "Verdana", "Tahoma" })
        {
            string captured = family;
            var item = new ToolStripMenuItem(captured)
            {
                Checked = string.Equals(_readingFont, captured, StringComparison.OrdinalIgnoreCase),
            };
            item.Click += (_, _) => SetReadingFont(captured, persist: true);
            readingFontMenu.DropDownItems.Add(item);
        }

        view.DropDownItems.Add(readingFontMenu);

        var columnMenu = new ToolStripMenuItem(L.T("menu.columnWidth"));
        var autoColumn = new ToolStripMenuItem(L.T("menu.columnAuto"))
        {
            Checked = _settings.ColumnWidth <= 0f && _view.ReadingWidthOverride is null,
        };
        autoColumn.Click += (_, _) => SetColumnWidth(0f, persist: true);
        columnMenu.DropDownItems.Add(autoColumn);
        foreach (float preset in new[] { 600f, 720f, 840f, 960f })
        {
            float captured = preset;
            var item = new ToolStripMenuItem(
                captured.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " px")
            {
                Checked = _view.ReadingWidthOverride is float current && Math.Abs(current - captured) < 0.5f,
            };
            item.Click += (_, _) => SetColumnWidth(captured, persist: true);
            columnMenu.DropDownItems.Add(item);
        }

        view.DropDownItems.Add(columnMenu);
        AddViewItem(view, L.T("menu.numbering"), _numbering, () =>
        {
            _numbering = !_numbering;
            _settings.Numbering = _numbering;
            _renderer.Settings = _renderer.Settings with { NumberHeadings = _numbering };
            _renderer.Invalidate();
            _view.RebindLayout();
        });
        AddViewItem(view, L.T("menu.lineBreaks"), _settings.LineBreaks, () =>
        {
            _settings.LineBreaks = !_settings.LineBreaks;
            ReparseActive();
        });
        AddViewItem(view, L.T("menu.smartPunctuation"), _settings.SmartPunctuation, () =>
        {
            _settings.SmartPunctuation = !_settings.SmartPunctuation;
            ReparseActive();
        });
        AddViewItem(view, L.T("menu.serif"), _serif, () =>
        {
            _serif = !_serif;
            _settings.Serif = _serif;
            _theme = _theme.WithSerif(_serif);
            _renderer.SetTheme(_theme);
            _view.RebindLayout();
            ApplyTheme(persist: true);
        });
        foreach (string mode in new[] { "full", "75", "50" })
        {
            string captured = mode;
            var item = new ToolStripMenuItem(WidthLabel(mode) + "  ·  " + L.T("menu.width"))
            {
                Checked = _widthMode == mode,
            };
            item.Click += (_, _) =>
            {
                SetWidthMode(captured, persist: true);
                _settings.Save();
            };
            view.DropDownItems.Add(item);
        }

        AddViewItem(view, L.T("menu.newWindow"), _settings.OpenInNewWindow, () =>
        {
            _settings.OpenInNewWindow = !_settings.OpenInNewWindow;
            _settings.Save();
        });
        view.DropDownItems.Add(new ToolStripSeparator());
        AddTo(view, L.T("menu.stats"), ShowStatistics, Keys.None, hasDoc);
        menu.Items.Add(view);

        var theme = new ToolStripMenuItem(L.T("menu.theme"));
        foreach (ThemeMode mode in new[] { ThemeMode.Auto, ThemeMode.Light, ThemeMode.Dark })
        {
            var item = new ToolStripMenuItem(mode switch
            {
                ThemeMode.Light => L.T("menu.theme.light"),
                ThemeMode.Dark => L.T("menu.theme.dark"),
                _ => L.T("menu.theme.auto"),
            })
            {
                Checked = _themeMode == mode,
            };
            item.Click += (_, _) =>
            {
                _themeMode = mode;
                ApplyTheme(persist: true);
            };
            theme.DropDownItems.Add(item);
        }

        menu.Items.Add(theme);
        Separator();
        Add(L.T("menu.shortcuts"), ShowShortcuts, Keys.F1, true, "shortcuts");
        Add(L.T("menu.preferences"), ShowPreferences, Keys.Control | Keys.Oemcomma, true, "preferences");
        Add(L.T("menu.settings"), () => OpenExternal(_settings.Directory), Keys.None);
        Add(L.T("menu.about"), ShowAbout, Keys.None);
        Separator();
        Add(L.T("menu.exit"), Close, Keys.Alt | Keys.F4);

        return menu;
    }

    private void ShowShortcuts()
    {
        using var dialog = new InfoDialog(L.T("shortcuts.title"), L.T("shortcuts.text"), _theme);
        dialog.ShowDialog(this);
    }

    private void ShowCommandPalette()
    {
        var model = new CommandPaletteModel(BuildPaletteItems());
        PaletteItem? selected;
        using (var dialog = new CommandPaletteForm(L.T("palette.title"), model, _theme))
        {
            dialog.ShowDialog(this);
            selected = dialog.SelectedItem;
        }

        selected?.Execute();
    }

    private void GoToHeading(HeadingInfo heading)
    {
        if (_active is null)
        {
            return;
        }

        NavigateToAnchor(heading.Id);
    }

    private void ShowAbout()
    {
        using var dialog = new AboutDialog(_theme);
        dialog.ShowDialog(this);
    }

    /// <summary>Re-parses the active document after a parser-level option changed.</summary>
    private void ReparseActive()
    {
        if (_active is null)
        {
            return;
        }

        float scroll = _view.ScrollY;
        _active.Document = Parse(_active.Text, _active.Path);
        UpdateStatistics(_active);
        _renderer.Images.AllowRemoteImages = _active.AllowExternalImages;
        _renderer.SetDocument(_active.Document);
        UpdateExternalImagesBar();
        _view.RebindLayout();
        _view.ScrollTo(scroll, animate: false);
        _outline.SetDocument(_active.Document);
        SyncGlossary();
        UpdateStatus();
    }

    private void ReloadActive()
    {
        if (_active is null)
        {
            return;
        }

        ReloadSession(_active, forced: null, showToast: true);
    }

    private void ReloadWithEncoding(TextEncodingKind kind)
    {
        if (_active is null)
        {
            return;
        }

        ReloadSession(_active, forced: kind, showToast: false);
    }

    private bool ReloadSession(Session session, TextEncodingKind? forced, bool showToast)
    {
        if (session.Path is null)
        {
            return false;
        }

        bool web = DocumentSource.IsWebUrl(session.Path);
        Cursor? previousCursor = null;
        if (DocumentSource.IsRemote(session.Path))
        {
            previousCursor = Cursor;
            Cursor = Cursors.WaitCursor;
        }

        try
        {
            byte[] bytes;
            string? charset = null;
            if (web)
            {
                WebFetchResult fetched = WebFetch.Fetch(session.Path, WebFetch.MaxDocumentBytes);
                bytes = fetched.Bytes;
                charset = fetched.Charset;
                string finalAddress = DocumentSource.NormalizeWebUri(fetched.FinalUri);
                if (!string.Equals(finalAddress, session.Path, StringComparison.OrdinalIgnoreCase))
                {
                    session.Path = finalAddress;
                }
            }
            else
            {
                long length = new FileInfo(session.Path).Length;
                if (!FileGuard.CanOpen(session.Path, length))
                {
                    throw new InvalidOperationException(L.T("error.tooLarge"));
                }

                bytes = TextFile.ReadBytes(session.Path);
            }

            TextFileContent content = forced is TextEncodingKind kind
                ? TextFile.DecodeAs(bytes, kind)
                : TextFile.Decode(bytes, charset);
            session.Text = InputFormats.Convert(content.Text, session.Path);
            session.Encoding = content.Encoding;
            session.EncodingName = content.EncodingName;
            session.Dirty = false;
            session.Document = Parse(content.Text, session.Path);
            UpdateStatistics(session);

            if (ReferenceEquals(session, _active))
            {
                _renderer.Images.AllowRemoteImages = session.AllowExternalImages;
                _renderer.SetDocument(session.Document);
                UpdateExternalImagesBar();
                _view.RebindLayout();
                _outline.SetDocument(session.Document);
                _outline.SetHeader(session.Title, Stats(session));
                SyncGlossary();
                _suppressEditorEvents = true;
                _editor.Text = session.Text;
                _suppressEditorEvents = false;
                _editor.Dirty = false;
                _editor.GoToOffset(Math.Min(session.Caret, content.Text.Length));
                _view.ScrollTo(session.ScrollY, animate: false);
                UpdateTitle();
                UpdateTabs();
                UpdateStatus();
            }
            else
            {
                UpdateTabs();
            }

            if (showToast)
            {
                Toast(L.T("menu.reload"));
            }
            else if (forced is not null)
            {
                Toast(string.Format(System.Globalization.CultureInfo.CurrentCulture, L.T("toast.reloadedEncoding"), session.EncodingLabel));
            }

            return true;
        }
        catch (Exception ex)
        {
            if (showToast || ReferenceEquals(session, _active))
            {
                Toast(ex.Message);
            }

            return false;
        }
        finally
        {
            if (previousCursor is not null)
            {
                Cursor = previousCursor;
            }
        }
    }

    // ---------------------------------------------------------------- exports
    private bool RequireDocument()
    {
        if (_active?.Document is not null)
        {
            return true;
        }

        Toast(L.T("toast.noDocument"));
        return false;
    }

    public bool CopyFileName()
    {
        if (_active?.Path is not { Length: > 0 } path)
        {
            Toast(L.T("toast.noFile"));
            return false;
        }

        try
        {
            Clipboard.SetText(DocumentSource.DisplayName(path), TextDataFormat.UnicodeText);
            Toast(L.T("toast.copiedName"));
            return true;
        }
        catch (Exception ex)
        {
            Toast(ex.Message);
            return false;
        }
    }

    /// <summary>F9: hand the file to the system .md association or the configured command.</summary>
    public void OpenInExternalEditor()
    {
        if (_active?.Path is not { Length: > 0 } path)
        {
            Toast(L.T("toast.noFile"));
            return;
        }

        if (DocumentSource.IsWebUrl(path))
        {
            // A URL has no local file to hand to an editor: open it in the default browser.
            OpenExternal(path);
            return;
        }

        try
        {
            Process.Start(ExternalEditor.StartInfo(path, _settings.ExternalEditor));
        }
        catch (Exception ex)
        {
            Toast(ex.Message);
        }
    }

    private void CopyAllText()
    {
        if (!RequireDocument())
        {
            return;
        }

        try
        {
            ClipboardSupport.SetTextWithRetry(PlainTextExporter.ToText(_active!.Document!));
            Toast(L.T("toast.copied"));
        }
        catch (Exception ex)
        {
            Toast(ex.Message);
        }
    }

    private void ChooseExternalEditor()
    {
        using var dialog = new OpenFileDialog
        {
            Title = L.T("menu.chooseExternal"),
            Filter = "Programs (*.exe)|*.exe|" + L.T("dialog.allFiles") + " (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false,
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        _settings.ExternalEditor = dialog.FileName;
        _settings.Save();
        Toast(string.Format(System.Globalization.CultureInfo.CurrentCulture, L.T("toast.externalEditor"), dialog.FileName));
    }
}
