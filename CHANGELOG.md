# Changelog

All notable changes to this project are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and this project adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.11.1] — 2026-12-28

### Fixed

- **Dark-theme menus**: the main menu and the context menus of the document view and the editor
  are painted with the active palette (background, hover, text, arrows, check marks, separators)
  instead of the light system menu renderer.
- **Key bindings entry**: the customize command is labelled **Customize shortcuts…** at the top
  level of the main menu and the F1 list is **Shortcut reference** — previously both read
  «Hotkeys» and the editor was easy to miss; Settings has a wide enough **Customize shortcuts…**
  button.
- **Key bindings editor**: the action table is a themed grid instead of a native `ListView`, the
  buttons are painted by the theme in every state, disabled captions stay readable on dark and
  light surfaces (the «Reset action» button was unreadable in the dark theme), and the dialog gets
  a dark title bar.
- **Shortcut reference dialog**: sizes itself to the body text, scrolls only when needed, and its
  OK button follows the theme.
- Localization (en/ru/de/es/zh/hi): renamed the two menu labels.
- Tests: 608 → 611 checks; new checks cover the disabled-caption contrast pair and the themed
  button colour; the csharp-code-review pipeline passes with no production Critical/Blocker
  findings.

## [1.11.0] — 2026-12-28

### Added

- **Theme dropdown in Settings**: a real dropdown for the theme (**Follow Windows / Light / Dark**)
  with the same interaction rules as the language and Markdown-profile lists; the choice is applied
  when Settings is confirmed and is persisted.
- **Configurable key bindings**: the remappable action list grows from 8 to 31 actions (`open`,
  `openUrl`, `save`, `saveAs`, `closeTab`, `newTab`, `nextTab`, `reload`, `reloadAll`, `back`,
  `forward`, `find`, `findAgain`, `replace`, `findInFiles`, `commandPalette`, `print`,
  `modeRendered`, `modeSource`, `modeEditor`, `cycleMode`, `toggleTheme`, `copyMarkdown`,
  `copyHtml`, `zoomIn`, `zoomOut`, `zoomReset`, `toggleOutline`, `togglePreview`, `shortcuts`,
  `preferences`). User bindings replace the built-in shortcuts; the duplicate hard-coded
  `MainForm.ProcessCmdKey` handlers for these keys were removed and menu items show the current
  shortcuts.
- **Key bindings editor**: `KeyBindingsDialog` now shows an Action / Assigned / Default table with
  explicit capture via the **Assign…** button, double-click, Enter or F2; Esc cancels capture,
  conflicts name the owning action, and selected-action reset, reset-all and changed-binding
  highlighting are available. A **Hotkeys…** button in Settings opens the dialog; changes are saved
  when Settings is confirmed.
- **Localization**: all new strings are translated into the six interface languages (en/ru/de/es/zh/hi).

### Changed

- **Markdown compatibility dropdown**: the Settings «Markdown compatibility» control is now a real
  dropdown (like «Language») with four profiles, hover/click/keyboard navigation, selection, closing
  outside the list, only one list open at a time and corrected active-list highlighting.
- Tests: 602 → 608 checks; new checks cover canonical/unique defaults of all commands, the capture
  dialog through `ProcessCmdKey`, resetting one action, the theme dropdown and the profile list.

### Fixed

- **Settings dropdowns**: the theme dropdown follows the same rules and applies its selection on OK;
  the active-list highlight and single-open-list behaviour are correct for both new lists.

## [1.10.1] — 2026-12-28

### Changed

- **csharp-code-review pipeline**: the full analysis chain (StyleCop/Roslynator/SonarAnalyzer plus
  `dotnet format`) was run over the codebase; analyzer autofixes and manual fixes were applied. The
  third control pass reports no production Bug/Vulnerability/Critical/Blocker findings. Remaining
  review items are test false positives (deterministic `Random` in fuzz tests, intentional
  `GC.Collect`, `http://` in network tests — 22 findings) and the style/reliability backlog (494
  style + 93 reliability, mainly S1075/SA1401/CA1859/SYSLIB1054), intentionally not suppressed.

### Fixed

- **Regex timeouts (S6444)**: all `Regex` instances in the diagram/LaTeX parsers, `InlineParser`,
  `FindInFiles` and `EpubExporter` now use explicit timeouts.
- **Parser and selection defects**: a duplicate entry in the `MathParser` negation table (CA2244),
  identical conditional branches (S3923), exact float-sentinel comparison in `TextSelection`
  (S1244) and a redundant `continue` (S1751) were fixed.
- **Cancellation and async I/O**: `CancellationToken` is passed through `Task.Run`, `ContinueWith`,
  `WriteAsync` and `FlushAsync` (S8949), with asynchronous writes in `WebFetch` and the test server
  (S6966).
- **Process and localization hardening**: `RevealInExplorer` and print-settings opening use the
  absolute `explorer.exe` path (S4036), and literal `http://` was removed from the German/Hindi
  user hints (S5332).
- **Cleanup**: dead fields/locals and redundant null-forgiving operators were removed; `DefinitionItem`,
  `CommandNames`, `PaperSizeNames`, thread-safe locks, localization and formatting were improved.
- Tests: 602 checks remain green, zero compiler warnings.

## [1.10.0] — 2026-12-26

### Added

- **Markdown object editor**: double-clicking a link, image or nested badge in Editor or Source opens
  `ComplexObjectDialog` with a field for every part (alt/text, image or link address, tooltip), a
  live preview rendered by the standard `MarkdownRenderer`, a **Choose file…** button for address
  fields that keeps ordinary text editing, and `PathGuard` rejection of UNC and device paths. The
  `ComplexObjectActivated` event is raised by `MarkdownEditor` and handled by `MainForm`; the dialog
  works in Editor and Source.
- **Structured inline objects**: `InlineObjectParser` splits links, images and nested badges into
  their parts, handling escaping, empty destinations, angle-bracket destinations, titles in quotes
  or parentheses and quote/list/fence containers. New token kinds (`ImageAlt`, `ImageUrl`,
  `ImageTitle`, `LinkText`, `LinkUrl`, `LinkTitle`) and palette colours (`MarkdownLink*`,
  `MarkdownImage*`) colour each part in the light and dark themes.
- **Outline navigation in Editor and Source**: heading line numbers are absolute (including headings
  inside containers) in `BlockParser`; `MarkdownEditor` tracks logical lines and soft wraps;
  `MainForm` jumps to the heading in Editor, Source and split preview; large documents parse the
  outline in the background; Back/Forward history in split preview is restored correctly.

### Changed

- **Theme tests**: the `theme` suite grows from 27 to 29 checks for the new markdown-object colour
  pairs and their WCAG AA contrast in both themes.
- Tests: 584 → 602 checks; the new `markdown objects` suite (16 checks) in
  `MdViewer.Tests/ComplexObjectTests.cs` covers structured inline objects, part colours, the object
  editor dialog, outline navigation in Editor/Source, split-preview history, selection glyph bounds,
  logical line numbering and container-aware parsing.

### Fixed

- **Editor and Source selection**: text is drawn with `TextFormat.Typographic`, matching the
  measured layout, so the last glyphs of a line stay inside the selection rectangle and caret.
- **Review hardening**: timers, `FileSystemWatcher`, renderers and cancellation sources are
  disposed; background tasks cancel correctly; a background layout is not applied to another tab;
  preview synchronisation is kept; math-block parsing is cached; normalised text matching no longer
  allocates; a tab after a quote prefix is handled correctly.

## [1.9.1] — 2026-12-24

### Security

- **HTML paste URL filter (MDV-015)**: `HtmlToMarkdown.IsSafeUrl` strips control characters before parsing the scheme (so `java<TAB>script:x` and `java<LF>script:x` are judged as `javascript:`), rejects backslash, UNC and mixed-slash targets (`java\script:x`, `\\server\share`, `C:\…`), and only lets `http`, `https`, `mailto` and `ftp` through; relative targets whose colon belongs to the path, query or fragment (`search?q=a:b`, `docs/page.md#sec:1`) still pass. The paste pipeline (`Convert` links and image sources) now routes every target through this filter — raster `data:image/…` sources stay allowed for images only — so UNC, mixed-slash and protocol-relative targets never reach the Markdown buffer.
- **DOCX import (MDV-016)**: `DocxImporter` reads `word/document.xml` through explicit `XmlReaderSettings` (`DtdProcessing.Prohibit`, no XML resolver, bounded entity and document characters), so DTDs, external entities and entity-expansion payloads are rejected regardless of platform defaults.

### Fixed

- **Print preview**: the printer chosen in **Page setup…** is now adopted by the settings pane and used for printing; previously `PrintNow` forced the printer selected in the sidebar, sending the job to a different device than the one the preview was laid out for.
- **Print preview**: refreshing the printer list applies the fallback device when the previously selected printer disappeared, keeping the selection, capabilities and preview geometry in sync.
- **Print preview**: printer driver failures beyond `InvalidPrinterException`/`Win32Exception` (for example the transient `DivideByZeroException` from `PageSettings.HardMarginX`) are handled by a shared `IsPrinterFailure` filter instead of escaping the dialog.
- **CLI**: the `--print` help line now reads “open the print preview” — it opens the preview and does not print automatically.

### Changed

- Tests: 581 → 584 checks (HTML paste URL filter, DOCX DTD/entity rejection, page-setup printer adoption and `--print` help).

## [1.9.0] — 2026-12-24

### Added

- **Print preview**: `Ctrl+P`, the menu and `--print` open MD Viewer's own themed print preview
  window instead of the Windows 11 system dialog (which shows “This app doesn't support print
  preview” for Win32 apps). Pages are rendered by the same `DocumentPrinter` that prints them, with
  a settings pane carrying printer choice and refresh, printer properties, add-a-printer link, page
  setup, orientation, paper size, print quality, paper source, colour mode, duplex, copies,
  collation, page range, print to file, page navigation, whole-page / page-width zoom and direct
  printing. `--print-preview-shot` captures the window for development.

### Fixed

- Printing no longer paints the first blocks of the next page into the bottom of a page that ended
  early at a block boundary: the page clip follows the paginated page span.
- Print preview geometry falls back to A4 (hard margins to 0) when a printer driver throws while
  reporting its page properties, such as a transient divide-by-zero in `HardMarginX`/`HardMarginY`.

### Changed

- Tests: 575 → 581 checks (print preview pagination, rendering, page-boundary clipping, print
  settings and six-language labels).

## [1.8.0] — 2026-12-24

### Added

- **Mermaid**: native `sankey-beta`, `radar-beta`, `treemap-beta`, `kanban`, `packet-beta`,
  `requirementDiagram`, `architecture-beta`, C4 (`C4Context`/`Container`/`Component`/`Dynamic`/
  `Deployment`) and `zenuml` diagrams with parsers, layouts, validation and tests; an unknown
  diagram still falls back to a labelled source card.
- **Rendering profiles**: `full` (default), `commonmark`, `github` and `obsidian` select which
  Markdown extensions are parsed; chosen in Settings or with `--profile <name>` (`gfm`,
  `common-mark`, `cm`, `strict` aliases accepted); `MarkdownProfiles.TryGet`/`Resolve` expose
  diagnostics and the effective options.
- **Editor**: slash-command menu (`heading`, `bullet`, `numbered`, `table` with size dialog,
  `code`, `link`, `quote`); HTML/CF_HTML clipboard paste converted to Markdown with safe-URL
  filtering and input limits; autocomplete for anchors, files, emoji and TeX commands.
- **DOCX**: minimal OOXML exporter (`--export docx`) and importer with zip limits, path
  traversal and junk-package rejection.
- **Autosave**: crash-safe drafts, bounded snapshots (20) and status toast (`AutosaveStore`).
- **Find in Files** (`Ctrl+Shift+F`) with case/word/regex options, file masks and a 500-hit cap.
- **Link Checker**: offline `--check-links` report with exit codes `0`/`1`/`2`, anchors, local
  files and external/UNC/device classification.
- **Keymap**: rebindable shortcuts with normalization, conflict refusal, reset and JSON
  persistence; Key Bindings dialog.
- **Quality and security**: deterministic fuzzing (2000 Markdown inputs), diagram/DOCX fuzz,
  GDI/memory soak and a 120 KB first-render benchmark; goals §9 security corpus across HTML,
  EPUB, SVG, DOCX and plain text.

### Changed

- **MainForm** split into `MainForm.Commands.cs` (~920 lines of command entry points); shared
  `WidthModes.Normalize` and `TextTruncation.Fit` remove duplicated helpers.
- **Performance**: bounded LRU cache of parsed Mermaid models (`DiagramModelCache`) with
  viewport paint culling.
- Tests: 460 → 575 checks; zero compiler warnings.

### Fixed

- Heading numbering with skipped levels produced leading zeros (`0.1`, `0.0.1`); it now starts
  at `1` (`MarkdownParser`).
- Copy as Markdown / Copy all text now retry clipboard access under contention
  (`ClipboardSupport.SetTextWithRetry`).
- Gantt durations overflowed on huge values; parsing now validates the range (0…36500) and
  reports a parser error instead of throwing (`MermaidGantt`).
- Pie charts accepted NaN/Infinity; non-finite values are rejected (`MermaidPie`).
- Journey scores are clamped to 0…5 and `block-beta` columns are bounded to 12 (`MermaidExtra`).
- Dead code removed: `IsTaskPrefix`, `LocalSessionPaths`, `BlockLayout.SelectionBounds`,
  `PathGuard.IsLocalPath`.
## [1.7.0] — 2026-12-24

### Added

- **Reading experience**
  - Selection, copy and a context menu in the rendered view: Copy, Copy link address, Copy code,
    Copy code with line numbers, Expand/Collapse code block, Select all.
  - Editor: formatting toolbar/menu, auto-pairs, smart typing, line operations (move, duplicate,
    toggle comments/tasks), image insertion; **Find & Replace** (`Ctrl+H`) with search modes
    (case, whole word, regex) and whole-document scope.
  - Formulas: physics/chemistry/unit commands, equation numbering, colours, macros, symbol palette.
  - Mermaid: `erDiagram`, `gitGraph`, `mindmap`, `timeline`, `quadrantChart`, `xychart`, `block`
    drawn natively; Graphviz DOT, D2 and a PlantUML sequence/class subset are translated into the
    native renderers (`DiagramAdapters`).
  - Safe HTML subset mapped to native nodes: `<details>/<summary>`, `<kbd>`, `<mark>`, `<sub>`,
    `<sup>`, `<br>`; any other raw HTML stays a labelled source card.
  - Input formats: CSV/TSV, Jupyter `.ipynb`, reStructuredText, AsciiDoc, LaTeX, Rmd/qmd are
    converted to Markdown on open (`InputFormats`).
  - Editor↔preview synchronisation: clicking the rendered view moves the editor caret, the editor
    viewport scrolls the preview.
  - Large documents: block-level incremental layout reuse and background layout above 200 000
    characters (`BackgroundLayout`, `BlockSignatures`).
  - Code cards: optional line numbers, diff line colours (`diff`/`patch`), collapse of blocks
    longer than 24 lines with a "show all" bar, numbered copy.
  - Table editor dialog (`MarkdownTableModel` + `TableEditorDialog`): add/remove rows and columns,
    alignment, round-trip to Markdown.
  - Accessibility: document/editor accessible objects expose text, Tab/Shift+Tab cycles links,
    Enter activates the focused link.
  - Reader settings: text size (12–28 dip), line height (1.2–2.4), body font family, focus mode,
    pinned column width, and user palette overrides via JSON (`{"Surface":"#rrggbb", …}`).
  - Exports: EPUB 3 (`--export epub`), SVG (`--export svg`), PNG/HTML scale (`--export-scale`),
    PDF page size (`--paper a4|letter`), print range selection; HTML export embeds rendered
    formulas and diagrams as PNG data URIs (`RenderedHtmlExporter`).
  - Parser: CommonMark delimiter-stack emphasis (rule of three, intraword underscores, Unicode
    punctuation flanking), ~350 HTML5 named entities with HTML5 numeric rules, multi-line setext
    headings, deterministic fuzzing of Markdown/TeX/Mermaid and a large-document benchmark.
  - New CLI switches: `--export epub|svg`, `--export-scale`, `--paper`, `--collapse-code`,
    `--font-size`, `--line-height`, `--reading-font`, `--palette`, `--focus`.

### Changed

- Tests: 339 → 575 checks (new suites: selection, editor formatting, search & replace, HTML
  rendered export, pagination & PDF, editor-preview sync, input formats, safe HTML subset,
  incremental & background layout, export formats, table editor, accessibility, diagram adapters,
  parser emphasis/entities/setext/fuzzing/benchmark, code blocks, reading settings).

## [1.6.3] — 2026-12-23

### Security

- **Security review fixes (MDV-001 … MDV-009)**:
  - **MDV-001 (medium)**: clicking a UNC or `file://server/share` link in a local document no
    longer triggers an SMB connection and NTLM authentication before confirmation.
    `LinkPolicy.TryResolveLocal` reports network targets; a local document refuses network links
    outright, an SMB document may link only inside its own share, and `File.Exists` is postponed
    until after an explicit confirmation dialog for network targets.
  - **MDV-002 (low)**: ShellExecute is restricted by an allowlist — only images (`.png`, `.jpg`,
    `.jpeg`, `.gif`, `.webp`) and `.pdf`; documents open in the viewer and every other type
    (`.search-ms`, `.settingcontent-ms`, `.msixbundle`, `.appinstaller`, `.html`, …) is only
    revealed in Explorer. The dangerous-extension block list was extended with the missing handlers.
  - **MDV-003 (low)**: `WebFetch` resolves each hop once, validates all returned addresses and
    pins the socket to the checked IP through `SocketsHttpHandler.ConnectCallback` (DNS
    rebinding/TOCTOU closed). Host caching has a 30 s TTL and a 256-entry cap, resolution failures
    fail closed, IPv4-compatible IPv6/NAT64/TEST-NET addresses are classified as private, and the
    same-host private-image exemption applies only to documents served from a private host.
  - **MDV-004 (low)**: `ImageCache` is a bounded LRU cache (32 entries / 96 MB instead of growing
    for the whole session); images above 16 MP are downscaled for display while source dimensions
    stay in layout; data-URI cache keys use SHA-256 instead of length + `GetHashCode`.
  - **MDV-005 (info)**: image decoding accepts only PNG, JPEG, GIF and WebP signatures before GDI+
    parses the bytes; WMF/EMF/TIFF/BMP inputs are refused.
  - **MDV-006 (info)**: headless `--export png`/`pdf` no longer load external images by default;
    the new `--allow-remote-images` switch enables them explicitly.
  - **MDV-007 (info)**: a tab drop requires a live window handle owned by this process — payloads
    with handle 0 or a foreign handle are refused (including the text fallback).
  - **MDV-008 (info)**: remote image requests share a per-layout time budget (10 s, each request
    capped at the remaining time and 8 s).
  - **MDV-009 (info)**: F5/watch reload and `TextFile.Read` enforce the 64 MB cap on the stream; a
    file that grew after opening is refused instead of read into memory.
- **Additional hardening**: `HtmlExporter` drops mixed-slash UNC variants (`/\server`, `\/server`)
  and trims/control-checks URLs; `LinkPolicy.IsAllowedWebUrl` bounds all web-link schemes to
  8 192 characters; `ImageCache` enforces the byte cap while streaming local image files.

### Added

- `--allow-remote-images` command-line switch for headless exports (`--help`, `docs/CLI.md`).
- Interface strings `dialog.openNetwork` and `dialog.openUnsupported` (English and Russian; other
  languages fall back to English).

### Changed

- Tests: 322 → 339 checks; the new `review …` suites cover MDV-001…009, export URL filtering and
  the CLI switch; `dragged tabs` now checks another-window drag with a live HWND and rejects a
  zero-handle payload.

## [1.6.2] — 2026-12-23

### Added

- **External images consent**: external http/https images are now blocked by default. When the
  open document references external images — absolute `http(s)://` URLs, or relative images in a
  document opened from a URL — a notification bar appears above the document with an
  **Allow external images** button (`ExternalImagesBar`). Clicking it allows external images for
  that document/tab and re-lays out the page; the bar disappears, and switching tabs restores each
  document's own consent state. The action is also available in the command palette. All six
  interface languages are translated.
- `DocumentImages` walks the AST (paragraphs, headings, quotes, alerts, lists, footnotes, links,
  image blocks) to detect external image usage without matching code blocks or `data:` images.

### Changed

- `ImageCache.AllowRemoteImages` defaults to `false`; external images return the
  `external images are disabled` placeholder until explicitly allowed. The private-network,
  https→http, redirect, per-layout budget (24), timeout (8 s) and SMB same-share guards remain in
  force after consent.
- Explicit headless exports and printing (`--export png`, PDF export, print dialog, snapshots) load
  external images as before; only the interactive window asks first.
- Tests: 319 → 322 checks (external-images gate, AST detection, MainForm prompt/consent).

## [1.6.1] — 2026-12-23

### Security

- **URL validation**: `DocumentSource.IsWebUrl` now rejects embedded credentials (`user:pass@`),
  empty hosts, control/whitespace characters and URLs over 8 192 characters; `LinkPolicy` uses the
  same rule for http/https links; `file://localhost/...` drive URIs normalize to local paths and
  `file://server/share/...` to UNC paths instead of a malformed `\\localhost\C:\...` path.
- **Redirect hardening**: `WebFetch` follows redirects manually. Each hop must stay http/https with
  a host, no credentials, no whitespace and no `https → http` downgrade; at most 5 hops; a public
  start URL may not redirect to a private/loopback host and the image loader passes its own
  per-hop policy. Charset names from `Content-Type` are validated (ASCII, ≤ 64 chars).
- **Remote image guard**: loopback, private (RFC 1918), CGNAT, link-local, multicast/reserved ranges
  and `localhost`/`.local`/`.internal` hosts are blocked for automatic image loads unless the
  document itself is an http(s) document on the same host; host names are also resolved (cached,
  2 s cap) so a public name pointing at 127.0.0.1 is blocked. An https document may not load http
  images. Remote image fetches are capped at 24 per layout with an 8 s timeout (UI-freeze and
  request-flood mitigation), and redirects to blocked targets are refused.
- **SMB isolation**: images in a document opened from `\\server\share\...` must stay on that same
  server/share (`DocumentSource.TryGetUncShareRoot`); cross-share images cannot trigger NTLM
  authentication to another host. A local document still never triggers SMB via an absolute UNC
  image.
- **Export sanitization**: `HtmlExporter` drops UNC/backslash URLs, protocol-relative URLs (which
  inherit `file:` when the exported HTML is opened locally) and drive-letter URLs from `href`/`src`
  so exported pages cannot make a browser probe SMB shares.
- **Safe URL-derived names**: default `Save As`/`--export` file names from URLs sanitize control and
  invalid characters, collapse `.`/`..`, cap at 120 characters and prefix Windows reserved device
  names (`CON`, `NUL`, `COM1`, …).
- Tests: 305 → 319 checks; new `source security` suite (14 checks) covering every item above.

## [1.6.0] — 2026-12-23

### Added

- **URL sources (http/https)**: `File → Open URL…` (`Ctrl+L`), the first CLI argument
  (`mdview https://…`), dropping a URL onto the window, recent files and session restore; `--export`
  accepts URLs too. Fetching follows up to 5 redirects, uses the system proxy, sends no cookies,
  caps responses at 64 MB, honours `Content-Type charset` (a BOM wins), and reports HTTP status and
  timeout errors. Relative links and images in a URL document resolve against the final URL; remote
  images load with the same 64 MB / 100 MP / 32 000 px limits and are cached per URL. A URL document
  is never written back: Save opens Save As, external editor opens the browser.
- **SMB/UNC sources**: documents open from `\\server\share\…` paths (CLI, open dialog, drag-and-drop,
  links, recent files, session restore) and `file://server/share/...` links resolve again. Relative
  images and links in an SMB document resolve on the share; reload, watch and atomic save work as
  for local files.
- **Menu placement**: the `…` File-menu button moved from the right side of the toolbar to the
  far-left corner as the first button. Second/third-level menus unfold to the right and are kept on
  the button's monitor (`TabDrag.FitSubmenu`, `KeepSubmenusOnScreen`), so dropdowns no longer land
  on a secondary display. `--menu-dump` reports submenu rectangles and their monitor match.
- Tests: 282 → 305 checks (URL/SMB address policy, charset hints, loopback HTTP fetch/redirect/size
  cap, remote images, URL opening in `MainForm`, URL export guard, submenu geometry, menu button
  position, updated link/image/SMB policy tests).

### Changed

- **Network policy**: HTTP(S) and SMB access are now explicit features instead of being refused.
  Device namespaces (`\\.\`, `\\?\`) stay blocked. A local document still never triggers an SMB
  connection through an absolute UNC image; UNC images and links inside an SMB document, and
  http/https images, work. Network requests happen only for the URL/SMB source you open and the
  images/links it references.
- About/privacy text, README, docs and wiki now describe on-demand network access instead of
  "no network at all".

## [1.5.0] — 2026-12-23

### Security

- **VULN-01**: document links to executables (`.exe`, `.bat`, `.hta`, `.msi`, `.lnk`, …) are never
  launched; non-document local files and paths outside the document folder require confirmation,
  executables can only be revealed in Explorer; `file:` URLs are resolved via `Uri` with UNC rejected.
- **VULN-02**: `InlineParser.SanitizeUrl` strips U+0000–U+001F/U+007F and enforces an allowlist
  (`http`, `https`, `mailto`, `ftp`, relative paths, `data:image/png|jpeg|gif|webp`); HTML export
  uses the same policy and drops `javascript:`/`data:text/html`/malformed schemes.
- **VULN-03**: UNC/network paths are rejected by `PathGuard` for images, links, recent files and
  session restore (no SMB/NTLM probe from rendering or startup).
- **VULN-04**: block nesting (64) and TeX math recursion (100) are bounded, with an info diagnostic
  and safe text fallback instead of a stack overflow.
- **VULN-05**: image loading caps files at 64 MB, data URIs at 10 MB and images at 100 MP / 32 000 px
  per side, using `validateImageData: true` everywhere.
- **VULN-06 / VULN-07 / VULN-08 / HARD-02**: size-capped atomic settings, HWND ownership check for
  tab drops, `--force` required to overwrite CLI export outputs (exit code 3), 64 MB open-file cap
  with binary-file confirmation (`FileGuard`).
- **HARD-01**: `global.json` uses `latestPatch`, `AllowUnsafeBlocks` removed (P/Invoke via
  `DllImport`), `build.ps1 -Task checksum` writes SHA-256 `artifacts/checksums.txt` on publish.
- **Additional 1.4.1 audit fixes**: live reload captures its session at event time and debounces;
  single-bitmap render limit (32 000 px side / 64 M pixels) prevents OOM in PNG export and printing;
  CLI hardening rejects non-finite numbers and catches export I/O errors (exit code 1); malformed
  OLE drag payloads no longer throw; `SetDefaultDllDirectories(LOAD_LIBRARY_SEARCH_DEFAULT_DIRS)` is
  called at start-up; undisposed `SolidBrush`/`Pen` in painted chrome are disposed per paint.
- **Links from a document can no longer launch arbitrary programs.** Web links are limited to
  `http`/`https`/`mailto`/`ftp`; local targets resolve through `LinkPolicy`, UNC/device paths are
  refused, executables/scripts/installers are blocked, other local files reach the shell only after
  an explicit confirmation; `.md`/`.txt` links still open as tabs. Saves are atomic
  (`TextFile.WriteAtomic`: sibling temp file, `Flush(true)`, replace) for documents and settings.

### Added

- **Interface languages**: English, Russian, German, Spanish, Chinese and Hindi with a
  **Settings → Language** selector (click or Left/Right to cycle; `auto` follows Windows) and
  `--lang auto|en|ru|de|es|zh|hi`; the saved language is applied at startup and live after OK.
  All UI strings are translated for all six languages; 6 new localization tests.
- **Copy as Markdown / Copy as HTML / Copy HTML fragment**: toolbar buttons (code-drawn icons) and
  Edit menu items with `Ctrl+Shift+C` / `Ctrl+Shift+H`; HTML is delivered as a real `CF_HTML`
  clipboard payload (`Version:0.9` with UTF-8 byte offsets and fragment markers) next to
  `UnicodeText`, with a body-only fragment variant.
- **Encodings**: BOM (UTF-8/UTF-16LE/UTF-16BE), strict UTF-8 and Windows-1251 auto-detection with
  the File → Encoding reopen menu; status bar shows the actual encoding and saving preserves it,
  including the BOM.
- **Recent files**, **navigation history** (`Alt+Left`/`Alt+Right`, depth 100), **document
  statistics** dialog and compact words · chars in the status bar, **open in external editor** with
  configurable command, **portable mode** (`--portable` / `mdview.portable` marker) and
  **Reload all tabs** (`Shift+F5`), plus copy file path/name from the File menu and status bar.
- **Direct PDF export** — `File → Export → PDF…` and `--export pdf` write a PDF 1.4 file without a
  print dialog: every page is painted by the same AST → layout → paint pipeline into a bitmap and
  embedded as a JPEG image in a hand-written minimal PDF (catalog, pages, xref table, `startxref`).
  No external library and no new dependency.
- **Command palette** (`Ctrl+K`) — a filterable list of commands (open/save/reload/copy/statistics/
  export/modes/theme/settings), the open document's headings and recent files; type to filter, arrows
  to move, Enter to run, Esc to close. (In the editor `Ctrl+K` keeps inserting a link.)
- Tests: 193 → 282 checks; new suites for CF_HTML offsets, encodings, clipboard, navigation history,
  statistics, recent files, external editor, portable mode, link/image policy, parser depth limits,
  HTML escaping, CLI hardening, render limits, PDF export, the command palette, localization, the
  1.4.1 audit regression suites, `--force` export guard and the file guard (64 MB/binary).
- **Formulas now speak the KaTeX/MathJax vocabulary** — the same commands a document written for
  either engine uses — while layout stays our own (no MathJax, no KaTeX, no web fonts, no network).
  * The symbol table grew from 110 to ~210 commands: Greek with variants, the full binary/relation/
    arrow sets (including long and double arrows, harpoons, loops), large operators (`\oiint`,
    `\iiiint`, `\bigsqcup` …), `\hbar`/`\ell`/`\Re`/`\Im`/`\aleph`/`\beth`, corners, `\checkmark`,
    `\TeX`/`\LaTeX`.
  * New constructs: the infix `a \over b`, `\atop`, `\choose`, `\brace`, `\brack`, `\above`,
    `\genfrac`, `\substack`/`\subarray`, `\overset`/`\underset`/`\stackrel`,
    `\overbrace`/`\underbrace` (and the paren/group/bracket variants), `\boxed`/`\fbox`,
    `\cancel`/`\bcancel`/`\xcancel`, `\rule`, `\raisebox`, `\llap`/`\rlap`/`\clap`, `\smash`,
    `\phantom`/`\hphantom`/`\vphantom`, `\boldsymbol`/`\bm`/`\pmb`/`\mathbfit`,
    `\mathop`/`\mathbin`/`\mathrel`/`\mathord`/`\mathopen`/`\mathclose`/`\mathpunct`,
    `\href`/`\url`, `\mod`, `\textsf`/`\textmd`, the full spacing set (`\negthinspace` …
    `\negthickspace`, `\kern`, `\mkern`, `\mskip`, `\hspace*`), and `\hline`/`\cline`/`\hdashline`
    inside arrays.
  * Environments: `smallmatrix`, `dcases`, `rcases`, `alignedat`, `gathered`, `split`, `multline`,
    `eqnarray`, `displaylines`, `darray`, `subarray` and the `matrix*` forms; `array` now honours a
    per-column preamble (`{lcr}`, `|`, `p{…}` as left-aligned).
  * Bold math is a real face change: `\boldsymbol{\alpha}` draws bold glyphs, not upright text.
- **A new test suite, `math coverage`**: 110 formulas covering ~900 commands, each of which must parse
  without a fallback node and lay out to a box with real metrics. A vocabulary regression now fails
  the build instead of appearing as raw TeX in a document.

### Fixed

- **UI layout**: the toolbar document title/subtitle now starts after the copy buttons and is
  ellipsized (or omitted on narrow windows) instead of being painted underneath them; the mode
  switcher is placed without overlapping the right-hand buttons; the language choice is a real
  dropdown list (opens, selects, closes) instead of click-cycling; the About dialog sizes its
  label column from the longest translated label; the Settings hint wraps and fits, the FindBar
  count no longer covers the navigation icons, the outline header ellipsizes; dialogs use the dark
  title bar in the dark theme; the installer is localized for all six interface languages.
- **Security hardening**: exported HTML drops unsafe URL schemes (`javascript:`, `data:` in links,
  non-image data URLs, `file:`) and UNC paths; document link clicks are limited to HTTP/HTTPS/mailto
  and local `.md/.txt` files (no shell execution of arbitrary files/UNC); UNC image paths are
  rejected; parser nesting depth is bounded; CLI rejects non-finite numbers and clamps runaway
  click/delay values; `--export` refuses to overwrite its own source; settings and document saves
  use temporary files + atomic replace; malformed OLE drag payloads and non-file drops are ignored;
  paint-path GDI brushes are disposed.
- **The English README showed a screenshot with Russian text.** `docs/img/mermaid.png` was captured
  from `samples/mermaid.md`, whose diagram labels are Russian, and the same file was used by both
  READMEs. Screenshots now come in two complete sets: the plain names in `docs/img` are English
  (`README.md`), the `-ru` names are Russian (`README.ru.md`). `build/doc-shots.ps1` regenerates all
  twelve files from `samples/demo.md`, `samples/mermaid-en.md`, `samples/ru-пример.md` and
  `samples/mermaid.md`, and the diagram figures are rendered with `--export png` so they contain the
  document only — no window chrome.
- `mdview-tests --ui-smoke <file>` ignored the file: the path was read from `args[0]`, which is
  `--ui-smoke`, so every run captured `samples/demo.md`. The input is now the first argument that is
  neither a switch nor a switch value, and `--lang <en|ru>` names the captures for a language
  (`rendered-light.png` / `rendered-light-ru.png`). This is what produced the mixed-language pictures
  in the first place.
- `build/screenshots.ps1` never applied its `-Input` parameter: `$Input` is PowerShell's automatic
  pipeline enumerator, so the parameter silently stayed empty. Renamed to `-Markdown`, and the
  script now picks a `DOTNET_ROOT` that actually carries .NET 11 instead of trusting the session's
  runtime-only copy (`-Task shots` failed with exit code 2 before this).

### Changed

- **Documentation and wiki were brought in line with every feature and security audit fix**
  (VULN-01…08, HARD-01/02): updated `docs/ARCHITECTURE.md`, `docs/BUILD.md`, `docs/CLI.md`,
  `docs/MARKDOWN.md`, `docs/TESTING.md`, `docs/DESIGN.md`, `docs/INSTALLER.md`, all six READMEs,
  and the full wiki; localized READMEs and localized wiki page sets (`-ru`, `-de`, `-es`, `-zh`,
  `-hi`).
- **Development builds no longer produce a runnable-looking `mdview.exe`.** The `dotnet build`
  output was a framework-dependent apphost: double-clicking it showed *“You must install or update
  .NET to run this application”* even though the shipped file carries its own runtime. The project
  sets `UseAppHost=false` unless the build is self-contained, so the only `mdview.exe` in the tree is
  the published one; `build.ps1 -Task run` starts `mdview.dll` through the SDK. `--version` and the
  About diagnostics now say whether the runtime is embedded or the build needs .NET.
- The toolbar gained the two copy buttons; `File → Encoding`, `File → Recent`, `File → Copy file
  path/name`, `File → Open in external editor`, `File → Export → PDF…` and `Shift+F5`;
  `View → Statistics…`; `Ctrl+K` opens the command palette; the `Edit` submenu owns the copy
  commands.

## [1.4.1] — 2026-11-24

Tabs became movable objects, and the File menu no longer picks a monitor of its own.

### Fixed

- **The menu could open on another display.** A dropdown is positioned from its own coordinates, so
  on a multi-monitor desktop any drift (mixed DPI, a window straddling two screens) sent the File
  menu to the neighbouring monitor. It is now anchored in screen coordinates, and after opening it
  is checked: if the menu did not land on the button's monitor, it is moved there and kept inside
  that monitor's working area. Measured on four displays (2560×1440, 1440×2560 ×2, 2560×1440) with
  the window at each one: the menu always sat under its button on the same screen.
- The ☰ button also answers the right mouse button, which is how people try to open it.

### Added

- **Tabs can be dragged.** Pull a tab to another monitor and the document opens in a new window
  exactly where it was dropped; drag it onto another MD Viewer window and it becomes a tab there,
  disappearing from the source window. Dropping it back on its own window changes nothing. An
  unsaved document is saved first, and if that fails it stays in place. The payload travels as a
  custom clipboard format plus a prefixed text fallback, so the move also works between two
  processes — verified with real mouse input on this machine: 1 window → 2 windows and back to
  2 tabs without a restart.
- `--position <x,y>` opens a window at a screen position (used by the drag), `--menu-dump` reports
  the menu geometry for the multi-monitor checks.

## [1.4.0] — 2026-11-24

Formulas are typeset by the viewer itself, wide screens are finally used, tables stay inside the
page, and several documents can live in tabs or in separate windows.

### Fixed

- **Table text ran past the table border.** The column budget was `max(page width, sum of minimums)`,
  so a table with long words grew wider than the sheet while the border was still drawn at the sheet
  width — the last column's text spilled over the frame and the border cut through a column. Columns
  are now pinned to the page (a proportional split with a 40 px floor when the minimums cannot fit),
  the frame follows the columns, and every cell paints clipped to its rectangle. Long URLs are
  broken inside the cell instead of pushing the table out.

### Added

- **Formulas (MathJax/KaTeX class, own engine).** `$inline$` and `$$block$$` are parsed into a TeX
  syntax tree (`MdViewer.Core.Formulas`) and typeset by our own box model (`MdViewer.Render.Formulas`):
  fractions, roots with indices, raised/lowered scripts, growing `\left…\right` fences, matrices
  (`matrix`, `pmatrix`, `bmatrix`, `Bmatrix`, `vmatrix`, `Vmatrix`, `cases`, `aligned`, `array`),
  accents and bars, `\text`, `\mathrm`/`\mathbf`/`\mathbb`/`\mathcal`/`\mathfrak`, function names,
  large operators with limits above/below in display style, TeX spacing classes, and multi-line
  display math. No MathJax, no KaTeX, no web fonts, no new dependency — Cambria Math ships with
  Windows. Unreadable commands and environments fall back to their source and never throw.
- **View width switch next to the magnifier**: 100 % · 75 % · 50 % of the free pane, one click each,
  remembered in the settings. 100 % is measured after the outline sidebar, so the previous 720/980 px
  cap no longer leaves half of a 2560 px screen empty. The same three states are in `View → View width`.
- **Settings dialog** (`View → Settings…`, `Ctrl+,`): new files open in tabs (default) or in a new
  window, the rendered width, *remember the last view mode*, and the outline sidebar. The tab strip
  now compresses many pills instead of running off the window, and a middle click closes a tab.
- Several files can be passed on the command line (`mdview a.md b.md`) — they open as tabs.
- `--prefs-shot <png>`, `--width-clicks <n>` for the screenshot suite.

### Changed

- `--width <px>` still pins an explicit column, but it can no longer overflow the pane.
- Test suite: 176 checks (table overflow at three widths, math parser and layout, width modes, tabs,
  new-window start info).

## [1.3.3] — 2026-11-09

Two habits of the interface that were wrong by default.

### Changed

- **The theme button flips the appearance instead of cycling three modes.** The old cycle went
  `Auto → Light → Dark`; with Windows in dark mode “Auto” and “Dark” look identical, so the first
  click changed nothing and reaching light took two clicks. The button (and `Ctrl+Shift+L`) now
  switches light ↔ dark in one click, the icon shows what is on screen, and a dot marks when the
  theme follows Windows. `View → Theme` still offers all three states.
- **Files open in the rendered view.** The last used mode is no longer restored on start-up — the
  viewer always opens rendered, unless `--mode` says otherwise. `View → Remember the last view mode`
  brings the old behaviour back for anyone who wants it.

### Added

- `--theme-clicks <n>` and `--scroll <px>` for the screenshot tests, plus seven checks that pin the
  new defaults: rendered start-up, the remember-mode switch, `--mode` precedence, and that one theme
  click always changes the appearance — even from Auto.

## [1.3.2] — 2026-11-09

Upgrades now clean up after themselves, and the upgrade/uninstall behaviour is measured instead of
assumed.

### Fixed

- **An in-place upgrade kept files the new version no longer ships.** `[InstallDelete]` now purges
  `{app}\docs` and `{app}\samples` before copying. Verified with planted `docs\obsolete-page.md` and
  `samples\old-sample.md`: both gone after upgrading 1.3.1 → 1.3.2.

### Documented and verified

- Upgrade 1.3.0 → 1.3.1 → 1.3.2: one Installed-apps entry (version updated, no duplicates), task
  selection remembered, all four shortcuts kept, `%APPDATA%\MD.Viewer\settings.json` byte-identical
  (same SHA-256), and the app starts with those very settings — dark theme, 125 % zoom, Source mode.
- Uninstall leaves `%APPDATA%\MD.Viewer` alone, so settings survive removal and reinstall;
  `--reset-settings` is the deliberate way to clear them. See docs/INSTALLER.md.

## [1.3.1] — 2026-11-09

Two bugs found by installing and using the product, both visible in the first minute.

### Fixed

- **Scrolling past the first screen left the page blank.** `DocumentView` applied the scroll offset
  twice — once as a transform and once inside `MarkdownRenderer.PaintContent`, which also does the
  viewport culling. The culling then measured the wrong slice and stopped painting every block below
  the first viewport. The offset is now applied in one place. Verified with captures at 0, 700, 1500
  and 2400 px: 22 683 / 23 671 / 15 126 / 16 027 inked samples instead of an empty page.
- **The three-mode switcher never appeared.** `ModeSwitcher` was created, themed and positioned but
  never added to the toolbar's control collection, so Rendered / Source / Editor was invisible since
  the first release (the shortcuts and the menu still worked). Now it is added and sits centred.
- **The installer no longer shows a modal message during “Installing…”.** The per-user `.md` choice
  note is appended to the Finish page instead of interrupting the progress page with a dialog that
  looks like an error.

## [1.3.0] — 2026-11-09

Installer, application icon, and the theme bug the owner hit.

### Added

- **Windows installer** (`installer\MD.Viewer.iss`, Inno Setup 6): installs to
  `C:\Program Files\Deynekin\MD.Viewer`, registers itself in **Installed apps** with a working
  uninstaller, offers checkboxes for the Start menu folder, desktop icon, Quick Launch, Favorites
  and the `.md` association, and two Finish-page checkboxes — launch the viewer and open README.md.
  Setup is 34.8 MB (LZMA2 over an uncompressed payload; see docs/INSTALLER.md for the measurement).
- **File association**: `.md`, `.markdown` and `.mdown` get the `MDViewer.Markdown` ProgID, an
  “Open with” entry and a Default-apps registration. Uninstall clears the default only if it still
  points at the viewer.
- **Application icon**, drawn in code and written as a nine-resolution `.ico`
  (`--save-icon`), embedded in the exe so Explorer, the taskbar and Installed apps show it.
- `--save-icon <file>` for regenerating that icon; the installer wizard artwork is rendered from
  the same source by `build/installer-art.ps1`.
- `-Task installer` in the build script.

### Fixed

- **The saved theme could pin light mode forever.** `--theme light` (and `--zoom`, `--mode`,
  `--serif`, `--no-toc`, `--line-numbers`, `--wrap`, `--numbering`) wrote the value into the
  preferences, so every later launch ignored the Windows setting. Command-line switches are now
  session-only; a gesture in the UI still persists.
- **“Auto” now follows Windows live**: the window listens for `WM_SETTINGCHANGE` /
  `WM_THEMECHANGED` and repaints when the OS app mode changes.
- Theme detection falls back to `SystemUsesLightTheme` when `AppsUseLightTheme` is missing.
- `--width` was parsed but never applied to the reading column; `--toc/--no-toc` and the other
  switches now reach the window instead of the settings file.

## [1.2.1] — 2026-11-09

Nothing about the runtime changed — only the wording that made it look like a requirement.

### Changed

- The About page printed a bare `.NET 11` next to the version, which read as "requires .NET 11".
  It now has separate rows: **Version** (`1.2.1 · C# 15`) and **Runtime**
  (`11.0.0-rc.3 · embedded in the exe, nothing to install`).
- `--version` and `--diagnostics` say the same thing explicitly: the runtime is embedded and no
  .NET installation is required.

### Documentation

- Requirements explain that Windows carries only .NET Framework 4.8 — not .NET 8/10/11 — and give
  the measurement: 52.5 MB published file versus a 74 KB framework-dependent build, i.e. ~50 MB is
  the embedded runtime.

## [1.2.0] — 2026-11-09

Markdown coverage closed against the audit, and an About page that names its author.

### Added

- **About page** with product card (version, licence, author, build), links to the repository,
  licence and documentation, a diagnostics button, and the credit/privacy lines — the same shape
  as the TrayIconGuard About page, with this repository and product name.
- **Glossary tooltips**: any two-column table feeds a glossary; hovering the term in the body shows
  a floating definition card. `Term (ABBR)` registers the abbreviation and the long form too.
- **Smart punctuation**, now implemented behind a View switch: `--`/`---`/`...`, `(c)/(r)/(tm)`,
  `!=`, `<=`, `>=`, `+-`. Code spans and code blocks are never touched.
- **Single-newline switch** in View: legacy behaviour (on) versus classic CommonMark paragraph flow.
- **Clickable images**: clicking a picture opens the file in the default viewer.
- `--about-shot <png>` for the screenshot suite.

### Fixed

- **Hard line breaks** (two trailing spaces or `\`) were destroyed by the block parser trimming line
  ends — now preserved.
- **Emphasis** no longer closes on a delimiter run of the wrong length: `*a **b** c*` renders as
  emphasis around strong, not two broken fragments.
- **Link reference definitions** may be indented up to three spaces and may carry their title on the
  next line.
- **Definition lists** support several terms per block and several definitions per term.
- A layer with no nodes could crash the flowchart layout (`Sequence contains no elements`).

### Changed

- Unsupported Mermaid types name themselves in the fallback card.
- The test runner prints a per-suite tally, so documentation numbers cannot drift from the code.

## [1.1.0] — 2026-11-09

Mermaid grew from flowcharts to **seven diagram types**, all drawn natively by the same layout and
paint pipeline as the rest of the document.

### Added

- **Sequence diagrams** (`sequenceDiagram`): participants and actors, lifelines, solid and dashed
  arrows with filled/open heads, self-messages, `autonumber`, notes (`left of` / `right of` /
  `over`), `loop` / `alt` / `opt` / `par` frames with labels and `else` dividers, `==` / `---`
  dividers.
- **Pie charts** (`pie`): title, slices with percentages inside the wedges, a legend, `showData`.
- **Class diagrams** (`classDiagram`): class boxes with `<<annotation>>`, visibility sigils,
  attributes and methods, and relations — inheritance, realization, composition, aggregation,
  association, dependency — with labels and cardinalities.
- **State diagrams** (`stateDiagram-v2`): states, labelled transitions, `[*]` start/end dots and
  `state "…" as Id` aliases; composite states are flattened.
- **Gantt charts** (`gantt`): sections, explicit dates with `dateFormat`, `Nd`/`Nw` durations,
  `after` dependencies, milestones, `done` bars and a date axis with adaptive ticks.
- **Journey charts** (`journey`): sections, tasks, 1…5 score dots and actors.
- `samples/mermaid.md` — one page that exercises every supported diagram.

### Changed

- One dispatcher (`MermaidDiagrams`) chooses the parser by header. Unsupported types
  (`erDiagram`, `gitGraph`, `mindmap`, `timeline`, `quadrantChart`, `sankey`, `xychart`, `C4`,
  `block`) now say exactly that in the fallback card instead of a generic message.
- `Flowchart.LeftToRight` is settable so a `direction` statement can switch a state diagram's axis.

### Fixed

- A layer with no nodes could crash the flowchart layout (`Sequence contains no elements`) when a
  dependency chain skipped layer numbers.

## [1.0.0] — 2026-11-08

First release. A native Markdown reader/editor for Windows with its own parser, layout engine and
painter — no browser engine, no runtime dependency.

### Added

**Reading experience**

- Rendered / Source / Editor view modes with per-document state (`Ctrl+R`, `Ctrl+U`, `Ctrl+E`,
  `Ctrl+Shift+M` to cycle).
- Light and dark themes plus "follow Windows", switchable at runtime (`Ctrl+Shift+L`).
- Reading sheet with real margins, 720 pt measure, 1.62 line height, optional serif face.
- Outline sidebar with scroll-spy and click-to-jump (`Ctrl+\`), heading numbering in the gutter.
- Tabs for several documents (`Ctrl+T`, `Ctrl+W`, `Ctrl+Tab`), session restore of up to 8 files.
- Find in every mode (`Ctrl+F`, `F3`), with match count and next/previous.
- Zoom 60 %…260 % through `Ctrl+wheel`, `Ctrl+plus/minus`, `Ctrl+0`.
- File watching with reload, drag-and-drop opening, recent files.

**Markdown**

- CommonMark core: headings (ATX/setext), emphasis, code spans and fences, lists, quotes,
  thematic breaks, inline/reference/shortcut links, autolinks, entities, escapes, hard breaks.
- GFM: tables with per-column alignment, strikethrough, task lists, bare URL autolinking.
- MD.Scribe extensions: GitHub alerts, footnotes (reference and inline), definition lists,
  `==mark==`, `^sup^`, `~sub~`, emoji shortcodes, `{#id}` heading attributes, `[TOC]`,
  YAML front matter, attribute width on images, "universal pattern chains".
- Math: inline `$…$` (currency-safe) and display `$$…$$` through a TeX-subset typesetter.
- Mermaid flowcharts laid out and drawn natively; other diagram types fall back to a labelled
  source card.
- Raw HTML is captured and shown as source, never executed.

**Rendering**

- Own text shaper: word wrapping, mixed runs, pills for inline code, image runs, superscripts,
  footnote markers.
- Code cards with language header, `title="…"` labels, syntax highlighting for ~20 language
  families, per-block copy button, optional wrapping.
- Tables with measured columns, header band, zebra rows, cell-level link hit-testing.
- Callouts, quotes, definition lists, image figures with captions, missing-image placeholders.
- Custom slim scrollbar, smooth scrolling, link hover feedback, heading anchors.

**Editing**

- Editor with soft wrap, syntax colouring, line numbers, current-line highlight, selection,
  double/triple-click selection, block indent (`Tab`/`Shift+Tab`), list continuation on `Enter`,
  undo/redo with typing coalescing, `Ctrl+B/I/K` formatting verbs.
- Optional editor + live preview split (`Ctrl+Shift+P`), re-rendering 220 ms after typing stops.

**Output**

- Headless export: standalone HTML with embedded CSS (light/dark via `prefers-color-scheme`),
  plain text, PNG, Markdown copy.
- Print with pagination through the same layout engine (Print to PDF works out of the box).
- Full command line: file, mode, theme, zoom, width, line, anchor, watch, export, print,
  screenshot, diagnostics, language, session reset.

**Platform**

- Self-contained single-file `mdview.exe` (~50 MB): runs on Windows 10/11 with no .NET installed.
- Per-monitor V2 DPI awareness, dark title bar and rounded corners via DWM.
- Russian and English interface, chosen from the OS language or `--lang`.
- `FrontMatterValue` union type, `closed` AST hierarchies and collection-expression arguments —
  C# 15 on .NET 11.

**Quality**

- 110 automated checks: parser (64), layout (11), theme contrast (24), diagrams/editor (8),
  print pagination (2), plus snapshot and UI-smoke tooling.
- Screenshot suite that drives the real window through every mode and theme and verifies that
  each capture is non-blank.

### Known limitations

- Mermaid support covers flowcharts only.
- Math is a TeX subset (fractions, roots, sums, Greek, scripts); matrices and environments are
  not typeset.
- Emoji coverage is the ~300 most used shortcodes; unknown codes render literally.
- No text selection in rendered mode: copy per block, or "Copy all text" from the menu.

[Unreleased]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.11.1...HEAD
[1.11.1]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.11.0...v1.11.1
[1.11.0]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.10.1...v1.11.0
[1.10.1]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.10.0...v1.10.1
[1.10.0]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.9.1...v1.10.0
[1.9.1]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.9.0...v1.9.1
[1.9.0]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.8.0...v1.9.0
[1.8.0]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.7.0...v1.8.0
[1.7.0]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.6.3...v1.7.0
[1.6.3]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.6.2...v1.6.3
[1.6.2]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.6.1...v1.6.2
[1.6.1]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.6.0...v1.6.1
[1.6.0]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.5.0...v1.6.0
[1.5.0]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.4.1...v1.5.0
[1.4.1]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.4.0...v1.4.1
[1.4.0]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.3.3...v1.4.0
[1.3.3]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.3.2...v1.3.3
[1.3.2]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.3.1...v1.3.2
[1.3.1]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.3.0...v1.3.1
[1.3.0]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.2.1...v1.3.0
[1.2.1]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.2.0...v1.2.1
[1.2.0]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/paulmann/MD.Viewer.Windows/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/paulmann/MD.Viewer.Windows/releases/tag/v1.0.0
