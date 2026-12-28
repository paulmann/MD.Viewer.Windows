# Changelog

The canonical history is
[CHANGELOG.md](https://github.com/paulmann/MD.Viewer.Windows/blob/main/CHANGELOG.md) (Keep a
Changelog format).

## 1.11.1 — 2026-12-28

* **Dark-theme menus**: the main menu and the document/editor context menus are painted with the active palette (background, hover, text, arrows, check marks, separators) instead of the light system menu.
* **Key bindings fixes**: **Customize shortcuts…** is at the top of the main menu and the F1 list is **Shortcut reference**; the editor table and buttons follow the theme, disabled buttons stay readable in dark and light themes, the dialog has a dark title bar, and the Settings button fits its label.
* **Shortcut reference dialog**: sizes itself to the text and its OK button follows the theme.
* Tests: 608 → 611 checks.

## 1.11.0 — 2026-12-28

* **Settings dropdowns**: «Markdown compatibility» is now a real dropdown (four profiles, hover, click, keyboard, close outside, one list open, corrected active highlight), and a new **Theme** dropdown (**Follow Windows / Light / Dark**) works the same way and applies on OK.
* **Configurable key bindings**: the remappable action list grows from 8 to 31 actions; user bindings replace the built-in shortcuts, the duplicate hard-coded `ProcessCmdKey` handlers were removed, and menu items show the current shortcuts.
* **Key bindings editor**: `KeyBindingsDialog` shows Action / Assigned / Default, captures via **Assign…**, double-click, Enter or F2, cancels with Esc, names the owning action on conflicts, resets one action or all, and highlights changed bindings; Settings has a **Hotkeys…** button.
* **Localization**: all new strings are translated into the six interface languages (en/ru/de/es/zh/hi).
* Tests: 602 → 608 checks.

## 1.10.1 — 2026-12-28

* **csharp-code-review**: the full review pipeline (StyleCop/Roslynator/SonarAnalyzer and `dotnet format`) was run; analyzer autofixes and manual fixes resolve the production Bug/Vulnerability/Critical/Blocker findings, and the third pass reports none. Remaining items are 22 test false positives (deterministic `Random`, intentional `GC.Collect`, `http://` in network tests) and the style/reliability backlog (494 style + 93 reliability, mainly S1075/SA1401/CA1859/SYSLIB1054), intentionally not suppressed.
* **Reliability**: explicit timeouts on every `Regex` in the diagram/LaTeX parsers, `InlineParser`, `FindInFiles` and `EpubExporter`; duplicate math negation entry, identical branches, float-sentinel comparison and a redundant `continue` fixed; `CancellationToken` flows through `Task.Run`, `ContinueWith`, `WriteAsync` and `FlushAsync`, with async writes in `WebFetch` and the test server.
* **Hardening and cleanup**: absolute `explorer.exe` path for `RevealInExplorer` and print settings; literal `http://` removed from German/Hindi hints; dead fields/locals and redundant null-forgiving operators removed; `DefinitionItem`, `CommandNames`, `PaperSizeNames`, locks, localization and formatting improved.
* Tests: 602 checks, zero compiler warnings.

## 1.10.0 — 2026-12-26

* **Markdown object editor**: double-clicking a link, image or nested badge in Editor or Source opens fields for every part (alt/text, image or link address, tooltip) with a live preview from the standard `MarkdownRenderer`; **Choose file…** fills address fields, UNC and device paths are rejected, and the dialog works in Editor and Source.
* **Structured inline objects**: `InlineObjectParser` splits links, images and nested badges into their parts (escaping, empty and angle-bracket destinations, quoted/parenthesized titles, quote/list/fence containers); every part has its own token kind and palette colour in the light and dark themes, with WCAG checks.
* **Outline navigation in Editor and Source**: headings inside containers keep absolute line numbers, the outline jumps to the heading in Editor, Source and split preview, large documents parse the outline in the background, and split-preview Back/Forward history is restored.
* **Fixes**: text is drawn with `TextFormat.Typographic` so glyphs stay inside the selection rectangle and caret; timers, watchers, renderers and cancellation sources are disposed, background tasks cancel cleanly, background layouts stay on their tab, preview sync and math-block caching are fixed, normalized matching is allocation-free, and a tab after a quote prefix works.
* Tests: 584 → 602 checks.

## 1.9.1 — 2026-12-24

* **Security (MDV-015, MDV-016)**: `HtmlToMarkdown.IsSafeUrl` strips control characters before parsing a scheme (so `java<TAB>script:x` is judged as `javascript:`), rejects backslash, UNC and mixed-slash targets, and keeps relative links whose colon belongs to the path, query or fragment (`search?q=a:b`, `docs/page.md#sec:1`); `DocxImporter` reads `word/document.xml` with `DtdProcessing.Prohibit`, no XML resolver and bounded entity/document characters. Pasted HTML links and image sources now route through this filter (raster data URIs stay allowed for images only).
* **Print preview**: the printer chosen in **Page setup…** is adopted by the settings pane and used for printing; a refreshed printer list applies the fallback device when the selected printer disappeared; printer driver failures beyond `InvalidPrinterException`/`Win32Exception` are caught by a shared `IsPrinterFailure` filter; the `--print` help now reads “open the print preview”.
* Tests: 581 → 584 checks.

## 1.9.0 — 2026-12-24

* **Print preview**: `Ctrl+P`, the menu and `--print` open MD Viewer's own themed print preview window instead of the Windows 11 dialog (“This app doesn't support print preview”); pages come from the same `DocumentPrinter` pagination as printing.
* **Print settings**: printer choice and refresh, printer properties, add-a-printer link, page setup, orientation, paper size, print quality, paper source, colour mode, duplex, copies, collation, page range, print to file, page navigation, whole-page / page-width zoom, direct printing; `--print-preview-shot` captures the window for development.
* **Fixed**: a page ending early at a block boundary no longer paints the start of the next page at its bottom (`PageSpan` clip); the preview geometry falls back to A4 when a printer driver throws while reporting its page properties.
* Tests: 575 → 581 checks.

## 1.8.0 — 2026-12-24

* **Mermaid**: native `sankey-beta`, `radar-beta`, `treemap-beta`, `kanban`, `packet-beta`, `requirementDiagram`, `architecture-beta`, C4 and `zenuml` with validation and tests.
* **Profiles**: `full`, `commonmark`, `github`, `obsidian` (`--profile`, aliases `gfm`, `common-mark`, `cm`, `strict`).
* **Editor**: slash commands, HTML/CF_HTML paste to Markdown, completion for anchors/files/emoji/TeX.
* **Documents**: DOCX export/import, draft autosave with 20 snapshots, Find in Files (`Ctrl+Shift+F`), Link Checker (`--check-links`), rebindable keymap.
* **Quality**: fuzzing, soak, 120 KB benchmark; 575 checks, zero warnings; fixed heading numbering, clipboard retries, gantt overflow, pie NaN/Infinity and block column limits.

## 1.7.0 — 2026-12-24

* **Reading experience**: rendered-view selection, copy and a context menu (copy, copy link, copy
  code, copy code with line numbers, expand/collapse); editor Format menu, auto-pairs, smart typing,
  line operations, table editor dialog and symbol palette; Find & Replace (`Ctrl+H`) with match
  cases, whole word, regular expressions and whole-document scope.
* **Formulas**: physics/chemistry/unit commands (`\ce`, `\pu`, `\si`, `\qty`, `\bra`, `\ket`, `\dv`,
  `\pdv`), equation tags and `\eqref`, colours, macros (`\newcommand`, `\def`), symbol palette.
* **Diagrams**: `erDiagram`, `gitGraph`, `mindmap`, `timeline`, `quadrantChart`, `xychart` and
  `block` drawn natively; Graphviz DOT, D2 and PlantUML sequence/class subsets translated into the
  native renderer; failed conversion falls back to the code card.
* **Markdown**: safe HTML subset mapped to native nodes (`<details>/<summary>`, `<kbd>`, `<mark>`,
  `<sub>`, `<sup>`, `<br>`); CommonMark delimiter-stack emphasis; ~350 HTML5 entities; multi-line
  setext headings; deterministic fuzzing and a large-document benchmark.
* **Code blocks**: line numbers, diff colours for `diff`/`patch`, collapsing over 24 lines and
  numbered copy.
* **Inputs and exports**: CSV/TSV, `.ipynb`, reStructuredText, AsciiDoc, LaTeX, Rmd/qmd converted on
  open; exports HTML (formulas and diagrams embedded), EPUB 3, SVG, PNG scale (`--export-scale`),
  PDF paper size (`--paper a4|letter`), print page ranges.
* **Large documents**: incremental block layout reuse and background layout above 200 000
  characters.
* **Reading settings**: text size, line spacing, body font, focus mode, pinned column width and
  palette JSON overrides; accessibility objects and Tab/Enter link navigation.
* **New CLI switches**: `--export epub|svg`, `--export-scale`, `--paper`, `--collapse-code`,
  `--font-size`, `--line-height`, `--reading-font`, `--palette`, `--focus`.
* Tests: 339 → 460 checks.

## 1.6.3 — 2026-12-23

* **Security review fixes (MDV-001…009)**: UNC links are checked before any SMB probe (local
  documents refuse them, SMB documents stay on their share, confirmation precedes `File.Exists`);
  ShellExecute uses an image/PDF allowlist; redirects and images pin the validated DNS address
  (no rebinding), resolver cache has TTL and fails closed; image cache is a bounded LRU with
  downscaling and SHA-256 data-URI keys; only PNG/JPEG/GIF/WebP signatures reach GDI+; headless
  exports need `--allow-remote-images`; tab drops need a live own-process HWND; remote images have
  a 10 s per-layout budget; reloads enforce the 64 MB cap. 322 → 339 checks.

## 1.6.2 — 2026-12-23

* **External images consent**: external http/https images are blocked by default; when the open
  document references them, a bar shows **Allow external images** for that document/tab and
  re-layouts after clicking. Command palette entry, six languages, AST-based `DocumentImages`
  detection, headless exports/printing keep loading images. 319 → 322 checks.

## 1.6.1 — 2026-12-23

* **Security (source layer)**: URLs with credentials, empty hosts or over 8 192 chars are rejected;
  redirects are validated hop by hop (http/https + host only, max 5, no https → http downgrade, no
  public → private transition); remote images on loopback/private/link-local hosts are blocked
  unless the document is on the same host, https documents cannot load http images, SMB images must
  stay on the document's share, and remote requests are capped at 24 per layout with an 8 s timeout;
  exported HTML drops UNC/protocol-relative URLs; URL-derived file names are sanitized. 305 → 319
  checks (`source security` suite).

## 1.6.0 — 2026-12-23

* **URL and SMB sources**: open http/https URLs (`File → Open URL…`, `Ctrl+L`, CLI, drag-and-drop,
  recent, session) and `\\server\share\…` paths; relative images/links resolve against the document
  URL/share, remote images load with 64 MB / 100 MP / 32 000 px limits, `--export` accepts URLs,
  URL documents save via Save As. HTTP `Content-Type charset` is honoured; device namespaces stay
  blocked; a local document never triggers SMB via an absolute UNC image.
* **Menu placement**: the `…` File-menu button is now the first button in the far-left corner;
  second/third-level menus stay on its monitor (`--menu-dump` reports submenus); 305 checks.
* **Docs**: privacy/about text, README, docs and wiki describe on-demand network access instead of
  "no network at all".

## 1.5.0 — 2026-12-23

* **UI and installer**: the toolbar title no longer overlaps the copy buttons; the language picker is a dropdown list; About/Settings/FindBar text fits all six languages; the installer is localized for all six interface languages.
* **Copy/export**: Copy as Markdown (`Ctrl+Shift+C`), Copy as HTML (`Ctrl+Shift+H`) as valid
  `CF_HTML` (`Version:0.9`, UTF-8 byte offsets, fragment markers) plus `UnicodeText`, and Copy HTML
  fragment (body only).
* **Encodings**: BOM (UTF-8/UTF-16LE/BE), strict UTF-8, Windows-1251 fallback; File → Encoding
  reopen menu; status bar shows actual encoding; saving preserves encoding and BOM.
* **Navigation and tools**: recent files (10), navigation history (`Alt+←/→`, depth 100), document
  statistics dialog and status-bar words · chars, open in external editor with configurable command,
  copy file path/name, reload all tabs (`Shift+F5`), portable mode (`--portable` / `mdview.portable`).
* **Security (VULN-01…08, HARD-01/02)**: link confirmation policy with no executable launch, URI
  `file:` resolution, UNC blocking for images/links/recent/session, URL sanitizer stripping control
  chars and unsafe schemes, bounded block/math recursion (64/100), image limits (64 MB/10 MB/100 MP/
  32 000 px), atomic settings with 1 MB cap, HWND-verified tab drops, CLI `--force` overwrite guard,
  64 MB open-file cap and binary confirmation, P/Invoke via `DllImport`, SDK `latestPatch`,
  `artifacts/checksums.txt` on publish, signing TODO.
* **Docs**: updated architecture, build, CLI, Markdown, testing, design, installer docs; localized
  READMEs and wiki sets (ru/de/es/zh/hi).
* **PDF and command palette**: direct PDF 1.4 export (`File → Export → PDF…`, `--export pdf`) through
  the layout engine; `Ctrl+K` command palette (commands, headings, recent files); six interface
  languages with Settings → Language and `--lang`.
* **Formulas**: KaTeX/MathJax vocabulary — ~210 symbols and the full construct set, typeset by our
  own engine; `math coverage` suite (110 formulas / ~900 commands); 221 → 282 checks with audit
  regression suites.

## 1.4.1 — 2026-11-24

* **Fixed:** the File menu could open on another display; it is now anchored in screen coordinates
  and verified against the button's monitor after opening. Measured on four displays.
* **Added:** draggable tabs — another monitor gives the document its own window at the drop point,
  another window takes it as a tab, and dropping it on its own window changes nothing.
* The ☰ button answers the right mouse button; `--position`, `--menu-dump` for the checks.

## 1.4.0 — 2026-11-24

* **Fixed:** table text ran past the table border; columns are pinned to the page and cells paint
  clipped.
* **Added:** formula typesetting by the built-in TeX engine; the 100/75/50 % width switch; a settings
  dialog (tabs or a new window); several files on the command line open as tabs.

## 1.3.3 — 2026-11-09

* The theme button flips the appearance in one click instead of cycling through a state that looks
  identical.
* Files open in the rendered view; **Remember the last view mode** brings the old behaviour back.

## 1.3.2 — 2026-11-09

* An in-place upgrade purges `docs` and `samples`, so dropped pages do not linger.

## 1.3.1 — 2026-11-09

* Scroll blank-page fix, a visible mode switcher, no modal dialogs during installation.

## 1.3.0 — 2026-11-09

* Installer, application icon drawn in code, session-only command-line switches.

Earlier versions are in the repository changelog.
