# Architecture

*English · [Русский](ARCHITECTURE.ru.md) · [Deutsch](ARCHITECTURE.de.md) · [Español](ARCHITECTURE.es.md) · [中文](ARCHITECTURE.zh.md) · [हिन्दी](ARCHITECTURE.hi.md)*

```
file.md ──► InputFormats ──► SourceText ──► MarkdownParser ──► MarkdownDocument (AST + outline + footnotes)
                                                │
                                                ├─► HtmlExporter / RenderedHtmlExporter / PlainTextExporter
                                                ├─► PdfExporter / EpubExporter / SvgExporter        (Text & file output)
                                                └─► LayoutEngine ──► DocumentLayout                 (Visual output)
                                                                        │
                                                        ┌───────────────┼────────────────┐
                                                        ▼               ▼                ▼
                                                  DocumentView     DocumentPrinter   RenderToBitmap
                                                   (screen)          (print)          (PNG export)
```

One parser, one measured layout, three consumers. Anything that changes what a document looks like
changes it for the screen, the printer and the exporter at the same time.

## Layers

### `MdViewer.Core` — no UI

| Type | Role |
| --- | --- |
| `SourceText` | Text normalisation (BOM, CRLF, tabs), line index, offset↔line mapping |
| `MarkdownParser` | Orchestrates: front matter, link reference definitions, footnote definitions, block parsing, post-processing, heading ids and numbering, statistics, diagnostics |
| `BlockParser` | Line-oriented block parser; containers recurse on de-indented content up to `MarkdownOptions.MaxBlockDepth` (64) with an info diagnostic and text fallback |
| `InlineParser` | Emphasis, code spans, links/images/references, autolinks, math, emoji, footnotes, escapes; `SanitizeUrl` strips control characters and enforces the scheme allowlist |
| `MarkdownOptions` | Feature switches plus `MaxBlockDepth` (64) and `MaxMathDepth` (100) |
| `Ast` | `closed` hierarchies `Block` / `Inline` — exhaustive switches are compiler-checked |
| `SyntaxHighlighter` | Line tokenizer + language families, stateful for block comments and multi-line strings |
| `MermaidFlowchart` | Flowchart subset parser: nodes, shapes, edges, labels — plus sequence, pie, class, state, gantt, journey, ER, gitGraph, mindmap, timeline, quadrant, xychart and block parsers |
| `DiagramAdapters` | Graphviz DOT, D2 and PlantUML (sequence/class) → Mermaid translation feeding the native renderers; failures fall back to a code card |
| `MarkdownTableModel` | Parses/serialises Markdown tables for the table editor (rows, columns, alignment) |
| `InputFormats` | Converts CSV/TSV, `.ipynb`, reStructuredText, AsciiDoc, LaTeX, Rmd/qmd to Markdown on open |
| `Entities` | HTML5 named entities (~350) and numeric references with HTML5 replacement rules |
| `MathParser`, `MathSymbols`, `MathNode` | TeX reader: fractions, roots, scripts, fences, matrices, accents, operators; never throws, unreadable input becomes a node that prints itself |
| `HtmlExporter` | Self-contained HTML with embedded CSS and token classes; `ToHtmlFragment` for body-only copy |
| `PlainTextExporter` | Structure-preserving plain text (copy, export) |
| `CfHtml` | Windows "HTML Format" clipboard header/offsets (full document and fragment) |
| `TextFile` | Byte-level detection (BOM, HTTP charset hint, strict UTF-8, Windows-1251), encode and atomic save |
| `DocumentSource` | Source addressing: local file, SMB/UNC path or http/https URL; normalisation, display name/location, relative reference resolution, private-address classification, bounded 30 s host-resolution cache (fail-closed) |
| `DocumentImages` | AST walk that detects external (http/https) image references so the window can ask before loading them |
| `WebFetch` | Bounded http/https GET: 5 redirects, system proxy, no cookies, 64 MB cap, timeout, charset and final URL; every hop resolves once, validates all addresses and pins the socket to the checked IP (no DNS rebinding) |
| `PathGuard` | Classifies network paths (UNC / file URI host) and refuses device namespaces (`\\.\`, `\\?\`) |
| `DocumentStatistics` | Words, characters, lines, headings/code/images, reading time from the AST |

### `MdViewer.Render` — layout and paint

| Type | Role |
| --- | --- |
| `Theme`, `Palette`, `Typography`, `ThemeCatalog` | Design tokens, light/dark palettes, system theme detection |
| `FontBook` | Cached fonts (pixel units), measurement cache, font-file fallbacks |
| `InlineShaper` | Turns inline nodes into `ShapedText` — wrapping, mixed fonts, pills, images, math |
| `MathLayout`, `MathBox` subclasses | Math typography: measures a formula into boxes with width/ascent/depth and paints them (`MathGlyphBox`, `MathFractionBox`, `MathScriptBox`, `MathDelimiterBox`, `MathMatrixBox`…) |
| `LayoutEngine` | Measures blocks into absolutely positioned `BlockLayout` objects |
| `BlockLayout` subclasses | Text, heading, code, table, list, quote, alert, image, diagram, footnotes, TOC… |
| `PaintContext` | Cached brushes/pens, run painting, rounded paths |
| `MarkdownRenderer` | Owns fonts, images and the current layout; paints content and renders bitmaps (with a 32 000 px / 64 MP render limit); `ToggleCodeExpanded`, `SetReadingFont`, layout signature incl. settings and expanded code cards |
| `ImageCache` | Loads local/SMB/data/http(s) images with 64 MB file, 10 MB data URI, 100 MP and 32 000 px side limits and `validateImageData: true`; PNG/JPEG/GIF/WebP signature allowlist, bounded LRU cache (32 entries / 96 MB) with downscaling above 16 MP, SHA-256 data-URI keys, 10 s per-layout remote budget; a local document's absolute UNC image stays blocked |
| `PdfExporter` | Direct PDF 1.4 writer: pages painted by the layout engine and embedded as JPEG images; `PdfPaperOptions` (A4/Letter), page header/footer, heading bookmarks |
| `PagePaginator`, `DocumentPrinter` | Block-level pagination and page rendering shared by the print preview and printing (page ranges, headers/footers, page-boundary clipping) |
| `RenderedHtmlExporter` | HTML export with formulas and diagrams rendered to PNG data URIs |
| `EpubExporter` | EPUB 3 package: `mimetype`, `container.xml`, OPF, nav from the outline, XHTML, shared CSS |
| `SvgExporter` | Single SVG document wrapping the rendered page (embedded PNG) |
| `SourceLineMap` | Line↔Y mapping for editor↔preview synchronisation |
| `BlockSignatures`, `BackgroundLayout` | Per-block signatures for incremental layout reuse and full layout on a worker thread |

### `MdViewer.App` — shell

| Type | Role |
| --- | --- |
| `Program` | CLI dispatch, headless exports/checks, screenshot mode, exit codes, fatal handler, `SetDefaultDllDirectories` |
| `MainForm` | Sessions (local, SMB and URL sources), modes, chrome layout, shortcuts, menus with same-monitor submenus, Open URL dialog, external-images consent bar, export/print, recent/history, statistics, encoding reload/save, external editor, command palette |
| `DocumentView` | Scrolling sheet, link hit-testing, copy/collapse buttons, selection & context menu, search overlays, smooth scroll, focus mode, Tab link focus, accessible object |
| `MarkdownEditor` | Custom text editor: wrap, highlighting, selection, undo, list continuation, formatting toolbar/operators, find & replace, auto-pairs, table editing, accessible object |
| `TableEditorDialog` | Modal grid editor for Markdown tables |
| `PrintPreviewWindow` | Themed print preview and print options: paginated pages drawn by `DocumentPrinter`, printer choice / properties / add-printer link, page setup, orientation, paper size, quality, tray, colour mode, duplex, copies, collation, page range, print to file, whole-page / page-width zoom, direct printing |
| `ReplaceDialog`, `FindBar` | Find & Replace dialog (`Ctrl+H`) and quick find overlay |
| `AppSettings` (reader fields) | Text size, line height, reading font, palette JSON, focus mode, column width, collapse code |
| `Chrome.cs` / `Icons.cs` | Toolbar buttons, mode switcher, tabs, outline, find bar, status bar, vector icons |
| `CommandPalette.cs` | `Ctrl+K` filterable list of commands, headings and recent files |
| `LinkPolicy` | Link classification: http/https/mailto/ftp, local/SMB documents, network-target policy (local documents refuse UNC; SMB documents stay on their share; confirmation precedes `File.Exists`), viewable types, ShellExecute image/PDF allowlist, executables, device paths |
| `ClipboardSupport` / `RecentFiles` | CF_HTML clipboard delivery and the persisted recent-file list |
| `FileGuard` / `OutputGuard` | 64 MB open limit + binary sniff; CLI/GUI output overwrite protection and `--force` |
| `NavigationHistory` / `ExternalEditor` | Back/forward stack (depth 100) and external editor command launch |
| `AppSettings` | JSON preferences and session in `%APPDATA%\MD.Viewer` (or next to exe in portable mode), 1 MB cap, atomic temp-file save |
| `TabDrag` | Dragged-tab payload, source-HWND ownership check (`GetWindowThreadProcessId`), menu and submenu placement (`FitMenu`, `FitSubmenu`) |

## Coordinate model

Everything in the layout is **device pixels at the current zoom and DPI**. `Theme.Scale` is the
zoom, `FontBook.DpiScale` the monitor scale; `LayoutContext.Px(dip)` converts design units once.
Block layouts store absolute sheet coordinates, so hit-testing is a rectangle test and the printer
can translate a page into the same space.

## Threading

Parsing, layout and painting happen on the UI thread, guarded by a 220 ms debounce for live preview.
A document above 200 000 characters is parsed and laid out on a worker thread (`BackgroundLayout`)
with its own font book and image cache; the result is adopted only when the layout revision still
matches the latest edit (`MarkdownRenderer.AdoptLayout`), so a stale layout is never shown. File
watching marshals back with `BeginInvoke`.

## Performance characteristics

* Parse + layout of the 3.5 KB sample: ~30 ms cold, ~6 ms when the layout is cached.
* Layout is recomputed only when width, theme, zoom, or the document text changes.
* Painting walks the block list with an early exit above/below the viewport.
* Text measurement is memoised per (font, string) — wrapping a long paragraph re-measures each
  word once across the whole session.

## Security posture

* Network access is explicit and bounded: `WebFetch` fetches only http/https URLs the user opens
  (menu/`Ctrl+L`, CLI, dropped URL, recent/session) or images referenced by documents, with a 64 MB
  cap, 5 redirects, timeout, no cookies and the system proxy; SMB/UNC paths are accepted as document
  sources (CLI, dialog, drop, links, recent, session). Device namespaces (`\\.\`, `\\?\`) are
  refused everywhere. A local document never triggers an SMB connection through an absolute UNC
  image; relative images/links inside an SMB document resolve on its share.
* Raw HTML is never parsed or executed; it is displayed as escaped text.
* `InlineParser.SanitizeUrl` removes control characters (U+0000–U+001F, U+007F), allows only
  `http`, `https`, `mailto`, `ftp`, relative URLs and `data:image/(png|jpeg|gif|webp);`; all other
  schemes (`javascript:`, `vbscript:`, `file:`, `data:text/html`, unknown) become empty. Link
  reference definitions pass through the same sanitizer; `HtmlExporter` additionally drops
  UNC/backslash, protocol-relative and drive-letter URLs from `href`/`src` so an exported page
  cannot make a browser probe SMB shares.
* URL sources reject embedded credentials, empty hosts and over-long addresses; `file://localhost/…`
  normalizes to a local path. `WebFetch` validates every redirect hop (http/https + host only, no
  credentials, max 5, no https→http downgrade, no public→private transition) and caps response size
  and timeout. Remote images on private/loopback/link-local hosts (including DNS names resolving
  there) are blocked unless the http(s) document is on the same host; an https document cannot load
  http images; SMB images must stay on the document's own share; remote image requests are capped
  at 24 per layout with an 8 s timeout.
* `LinkPolicy`: executable extensions (`.exe`, `.bat`, `.hta`, `.msi`, `.lnk`, scripts, installers,
  app packages) are never launched — they are only revealed in Explorer through `ArgumentList`.
  Readable documents/images/PDFs inside the document folder open normally; everything else,
  including any target outside the folder, requires a confirmation dialog. `file:` links resolve via
  `Uri` to local or UNC paths (`file://server/share/...` included); a URL document resolves relative
  links against its final URL and never follows `file:` links.
* Parser nesting is capped via `MarkdownOptions.MaxBlockDepth` (64) and `MarkdownOptions.MaxMathDepth`
  (100); block-limit hits add an info diagnostic, math limits set the parser error flag, and
  `MathLayout` has its own depth guard. Images are bounded by file size (64 MB), data-URI length
  (10 MB), pixel count (100 MP) and side length (32 000), with `validateImageData: true`.
* `FileGuard` caps documents at 64 MB and confirms binary heads (NUL in the first 4 KB).
* Saves are atomic (sibling temp file + replace) in the document's encoding and BOM; `settings.json`
  is written through `settings.json.tmp` and replaced, with files over 1 MB ignored on load.
* Single-bitmap rendering has a size limit (32 000 px side / 64 MP) so a hostile document cannot
  exhaust memory.
* Tab drops with a non-zero source HWND are accepted only when `GetWindowThreadProcessId` reports
  this process; foreign or invalid handles return `DragDropEffects.None`.
* CLI `--export` refuses `out == source` (exit 2) and existing targets without `--force` (exit 3);
  the same guard applies to `--screenshot`, `--save-icon`, `--about-shot` and `--prefs-shot`.
* `Diagnostics` prints environment metadata only (version, runtime, fonts, settings path/source) —
  never document content.
