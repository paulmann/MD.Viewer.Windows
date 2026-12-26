# MD Viewer for Windows

A native Markdown reader and editor for Windows 10/11 — **no browser engine, no .NET install,
no CDN, no telemetry**. One self-contained `mdview.exe` that lays out and paints Markdown itself.

[![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6)](#requirements)
[![.NET](https://img.shields.io/badge/.NET-11%20%2F%20C%23%2015-512BD4)](#c-15)
[![Dependencies](https://img.shields.io/badge/dependencies-zero-brightgreen)](#what-it-deliberately-does-not-do)
[![Tests](https://img.shields.io/badge/tests-602%20checks-brightgreen)](docs/TESTING.md)
[![License](https://img.shields.io/badge/license-PolyForm%20Noncommercial%201.0.0-orange)](LICENSE)
[![Release](https://img.shields.io/github/v/release/paulmann/MD.Viewer.Windows?label=release)](https://github.com/paulmann/MD.Viewer.Windows/releases/latest)

📥 **[Download for Windows](https://github.com/paulmann/MD.Viewer.Windows/releases/latest)** — installer 35.5 MB · portable exe 50.4 MB

**Read this in:** English · [Русский](README.ru.md) · [Deutsch](README.de.md) · [Español](README.es.md) · [中文](README.zh.md) · [हिन्दी](README.hi.md)

![Rendered view, light theme](docs/img/rendered-light.png)

---

## Contents

- [What's new in 1.10.0](#whats-new-in-1100)
- [What it is](#what-it-is)
- [Requirements](#requirements)
- [Quick start](#quick-start)
- [View modes](#view-modes)
- [Tabs and screens](#tabs-and-screens)
- [Markdown support](#markdown-support)
- [Command line](#command-line)
- [Keyboard](#keyboard)
- [Design notes](#design-notes)
- [C# 15](#c-15)
- [Build from source](#build-from-source)
- [What it deliberately does not do](#what-it-deliberately-does-not-do)
- [Copy, encodings, navigation, PDF and statistics](#copy-encodings-navigation-pdf-and-statistics)
- [Documentation in other languages](#documentation-in-other-languages)
- [Author](#author)
- [License](#license)

## What it is

A Markdown viewer that behaves like a native Windows application, because it is one: a WinForms
shell over a hand-written Markdown engine and a hand-written layout/paint pipeline, both drawing
through GDI+.

Most "Markdown viewers" are a browser in a trench coat. This one measures every glyph itself, so
it starts in well under a second, uses no RAM beyond its own layout, and renders identically in
light and dark mode without a single web asset.

| | |
| --- | --- |
| **Three view modes** | Rendered · Source (read-only, highlighted) · Editor (with optional live preview) |
| **Two themes** | Light and dark, plus *follow Windows* (`Ctrl+Shift+L` cycles) |
| **Tabs** | Every document in one window; drag a tab to another monitor to give it its own window, drag it onto another window to make it a tab there |
| **Outline** | Heading sidebar with scroll-spy, click to jump, `Ctrl+\` to toggle |
| **Find** | `Ctrl+F` in every mode, with match count and next/previous; **Find & Replace** (`Ctrl+H`) with match case, whole word, regex and Replace all |
| **Editor** | Format menu and shortcuts (headings, bold, italic, strike, code block, link, table, rule), auto-pairs, list continuation, line moves, table editor dialog, symbol palette |
| **Reading** | Text size, line spacing, body font, focus mode, pinned column width, palette overrides via JSON (`PaletteJson` / `--palette`) |
| **Zoom** | `Ctrl+wheel`, `Ctrl+plus/minus`, 60 %…260 %, remembered per session |
| **Width** | One-click 100 % · 75 % · 50 % of the pane; 100 % is measured after the outline, so a wide screen is used |
| **Formulas** | TeX typeset by our own engine — fractions, roots, scripts, matrices, cases, big operators with limits, stretched fences; KaTeX/MathJax vocabulary plus mhchem (`\ce`), siunitx units (`\si`, `\qty`), colours, `\tag`/`\label`/`\eqref` numbering and `\newcommand` macros |
| **Diagrams** | Mermaid drawn natively: flowchart, sequence, pie, class, state, gantt, journey, ER, gitGraph, mindmap, timeline, quadrant, xy chart, block; Graphviz DOT, D2 and PlantUML (sequence/class) subsets are translated into the same renderer |
| **Input formats** | CSV/TSV, Jupyter `.ipynb`, reStructuredText, AsciiDoc, LaTeX, Rmd/qmd converted to Markdown on open |
| **Export** | Standalone HTML (formulas and diagrams embedded), plain text, PNG, direct PDF (A4/Letter, own minimal writer, no print dialog), EPUB 3, SVG, Markdown copy — and Print (`Ctrl+P` with a built-in page preview, printer choice and properties, page setup, orientation, paper size, quality, tray, colour, duplex, copies, collation, page range and print to file) |
| **Command palette** | `Ctrl+K`: commands, recent files and the headings of the open document |
| **Copy** | Copy as Markdown (`Ctrl+Shift+C`) and as HTML (`Ctrl+Shift+H`, real CF_HTML for Word/Outlook), plus an HTML fragment without the page wrapper |
| **Encodings** | Auto-detects UTF-8 (with or without BOM), UTF-16 LE/BE and Windows-1251; reload as another encoding; saves back in the source encoding and BOM |
| **Navigation** | Recent files, back/forward (`Alt+←` / `Alt+→`), document statistics (words, characters, reading time) |
| **Command line** | File, URL or SMB path, mode, theme, zoom, width, line, anchor, print, export, screenshot, `--portable` |
| **Sources** | Local files, SMB/UNC shares (`\\server\share\…`) and http/https URLs (`File → Open URL…`, `Ctrl+L`, CLI, drag-and-drop); remote images and relative links resolve against the document URL/share |
| **Live reload** | Watches the file on disk and reloads it when it changes; reload all tabs (`Shift+F5`) |
| **Link safety** | Executable links are never launched; non-document and out-of-folder targets ask first; device namespaces (`\\.\`, `\\?\`) are refused; a local document never triggers SMB through an absolute UNC image |
| **Limits** | Parser nesting (blocks/Math), image size/pixels, data-URI length and bitmap size are bounded; settings are saved atomically |
| **Languages** | English, Russian, German, Spanish, Chinese and Hindi via Settings → Language or `--lang` (`auto` follows Windows) |

![Rendered view, dark theme](docs/img/rendered-dark.png)

![Print preview and print settings](docs/img/print-preview.png)

---

## What's new in 1.10.0

* **Markdown object editor** — double-clicking a link, image or nested badge in Editor or Source
  opens fields for every part (alt/text, image or link address, tooltip) with a live preview from
  the standard `MarkdownRenderer`; **Choose file…** fills address fields, UNC and device paths are
  rejected, and the dialog works in Editor and Source.
* **Structured inline objects** — `InlineObjectParser` splits links, images and nested badges into
  their parts (escaping, empty and angle-bracket destinations, quoted/parenthesized titles,
  quote/list/fence containers); every part has its own token kind and palette colour in the light
  and dark themes, with WCAG checks.
* **Outline navigation in Editor and Source** — headings inside containers keep absolute line
  numbers, the outline jumps to the heading in Editor, Source and split preview, large documents
  parse the outline in the background, and split-preview Back/Forward history is restored.
* **Selection and review fixes** — text is drawn with `TextFormat.Typographic` so glyphs stay
  inside the selection rectangle and caret; timers, watchers, renderers and cancellation sources
  are disposed, background tasks cancel cleanly, background layouts stay on their tab, preview
  sync and math-block caching are fixed, normalized matching is allocation-free, and a tab after a
  quote prefix works.
* 602 checks, zero compiler warnings.

---
## Requirements

* Windows 10 1809+ or Windows 11 (x64).
* **Nothing else.** The shipped `mdview.exe` is self-contained: no .NET runtime, no WebView2, no
  Visual C++ redistributable, no fonts to install (it uses Segoe UI / Consolas / Cambria, which
  ship with Windows).

That matters because Windows itself carries only **.NET Framework 4.8** — it does not include
.NET 8, 10 or 11, and .NET 11 is still a release candidate. A runtime-dependent build would not
start on a clean machine; this one carries its own runtime: of the 52.8 MB file, roughly 50 MB is
that runtime and 74 KB is the application itself (`src/MdViewer.App/bin/.../mdview.exe`).

---

## Quick start

**Install** (recommended): run `MD.Viewer-1.10.0-setup.exe` — it puts the viewer into
`C:\Program Files\Deynekin\MD.Viewer`, adds it to *Installed apps*, offers shortcuts for the Start
menu, desktop, Quick Launch and Favorites, and registers `.md`. Details and silent switches:
[docs/INSTALLER.md](docs/INSTALLER.md).

**Portable**: `mdview.exe` next to your documents, no installation at all.

```powershell
# open a file, an SMB share path or an http/https URL
.\mdview.exe notes.md
.\mdview.exe \\server\share\docs\notes.md
.\mdview.exe https://example.com/docs/README.md

# open it in the editor, dark, zoomed to 125 %, scrolled to line 40
.\mdview.exe notes.md --mode editor --theme dark --zoom 1.25 --line 40

# export a standalone HTML next to the source
.\mdview.exe notes.md --export html

# print the rendered document (preview opens first; choose "Microsoft Print to PDF" there)
.\mdview.exe notes.md --print
```

Launching with no arguments restores the previous session (up to 8 tabs); `--no-session` starts
empty. Dragging `.md` files onto the window opens them in new tabs.

---

## View modes

| Mode | Shortcut | What you get |
| --- | --- | --- |
| **Rendered** | `Ctrl+R` | The laid-out document: typography, tables, callouts, code cards, diagrams |
| **Source** | `Ctrl+U` | The raw Markdown, read-only, syntax-coloured, with line numbers |
| **Editor** | `Ctrl+E` | A real editor: soft wrap, block indent, list continuation, undo, find, `Ctrl+B/I/K` |

`Ctrl+Shift+M` cycles through the three. In editor mode `Ctrl+Shift+P` splits the window into
editor + live preview; the preview re-renders 220 ms after you stop typing.

Files always open **rendered**; the last mode is not restored on start-up. If you would rather come
back to the mode you left, switch on **View → Remember the last view mode** (or pass `--mode`).

The theme button (and `Ctrl+Shift+L`) flips light ↔ dark in one click — it never walks through a
state that looks the same as the current one. **View → Theme → Follow Windows** puts it back under
system control, and the button then carries a dot to show that.

![Source mode](docs/img/source-light.png)

---

## Tabs and screens

Every document lives in a tab. Tabs are meant to be moved around:

* **Drag a tab to another monitor** — the document opens in its own window exactly where you
  dropped it, and leaves the tab strip behind.
* **Drag a tab onto another MD Viewer window** — it becomes a tab of that window (and disappears
  from the source window). Dragging it back works the same way in reverse.
* **Dropping a tab on its own window** changes nothing: no duplicate, no lost document.
* An unsaved document is saved first; if it cannot be saved it stays where it was.

New files open in tabs by default; **View → Settings…** (`Ctrl+,`) switches to *open in a new
window* instead, and picks the view width. Middle-click closes a tab.

The width button next to the magnifier cycles **100 % → 75 % → 50 %** of the pane. 100 % is measured
*after* the outline sidebar, so a 2560-pixel screen is actually used instead of a narrow column.
Menus always open on the monitor where the window lives, not on another one.

---

## Markdown support

CommonMark core plus the GFM and MD.Scribe extensions. The full matrix, including what degrades
gracefully, is in **[docs/MARKDOWN.md](docs/MARKDOWN.md)**.

* Headings (ATX/setext, `{#id}`, numbering), emphasis, strike, mark, sub/superscript, code spans
* Fenced code with `title="…"`, indented code, language-aware highlighting for ~20 language
  families, copy button per block, optional line numbers, diff colours (`diff`/`patch`), collapse
  bar for blocks over 24 lines, copy with line numbers
* Safe HTML subset as native nodes: `<details>/<summary>`, `<kbd>`, `<mark>`, `<sub>`, `<sup>`,
  `<br>`; everything else stays a labelled source card
* Tables with per-column alignment and an in-app table editor (rows, columns, alignment)
* Lists: nested, ordered with start values, task lists with checkboxes
* Block quotes, GitHub alerts (`> [!NOTE]` … `> [!CAUTION]`), definition lists
* Footnotes (reference and inline), `[TOC]`, YAML front matter, emoji shortcodes
* Math: `$inline$` and `$$display$$` typeset by our own TeX engine, using the **KaTeX/MathJax
  vocabulary** — ~210 symbol commands, fractions (`\frac`, `\dfrac`, `\cfrac`, `\over`, `\genfrac`),
  roots with indices, scripts, `\left…\middle…\right` fences that grow, `\big`…`\Bigg`,
  `\overset`/`\underset`/`\stackrel`, `\overbrace`/`\underbrace`, `\boxed`, `\cancel`,
  `\substack`, `\boldsymbol`, matrices (`matrix`, `pmatrix`, `bmatrix`, `vmatrix`, `smallmatrix`),
  cases, `array` with a per-column preamble, `aligned`/`align`/`gather`/`split`, accents, `\mathbb`/
  `\mathcal`/`\mathfrak`, operators with limits above and below, the full spacing set. Unknown
  commands and environments show their source instead of failing the page. Extensions: mhchem
  chemistry (`\ce`, `\pu`), siunitx units (`\si`, `\qty`, `\unit`), physics symbols (`\ohm`,
  `\angstrom`, `\celsius`), bra-ket and derivatives (`\bra`, `\ket`, `\dv`, `\pdv`), colour commands,
  equation tags and `\eqref` references, and `\newcommand`/`\def` macros
* Mermaid drawn natively — `flowchart`/`graph`, `sequenceDiagram`, `pie`, `classDiagram`,
  `stateDiagram-v2`, `gantt`, `journey`, `erDiagram`, `gitGraph`, `mindmap`, `timeline`,
  `quadrantChart`, `xychart`, `block`, `sankey-beta`, `radar-beta`, `treemap-beta`, `kanban`, `packet-beta`, `requirementDiagram`, `architecture-beta`, C4 (`C4Context`/`Container`/`Component`/`Dynamic`/`Deployment`) and `zenuml`; Graphviz DOT, D2 and PlantUML (sequence/class) subsets
  are translated into the native renderers; unsupported types fall back to a readable source card
  with a diagnostic
* Input formats: CSV/TSV, `.ipynb`, reStructuredText, AsciiDoc, LaTeX, Rmd/qmd are converted on
  open; exports: HTML (formulas and diagrams embedded), text, PNG, PDF (A4/Letter), EPUB 3, SVG
* Compatibility profiles: `full` (default), `commonmark`, `github` and `obsidian` (Settings or `--profile`); **Find in Files** (`Ctrl+Shift+F`), **Link Checker** (`--check-links`), keymap dialog and editor completion (anchors, files, emoji, TeX)
* Reader settings: text size, line height, body font family, focus mode, pinned column width and
  palette overrides via JSON; Find & Replace (`Ctrl+H`), table editor, symbol palette
* Images resolved relative to the document, captions from alt text, graceful placeholder when a
  file is missing, click to open in the default viewer; links to other `.md` files open in a new tab
* Two-column tables double as a **glossary**: hovering a term in the body shows its definition
* Optional typographic replacements (`--`, `---`, `...`) and a switch for single-newline breaks

![Mermaid sequence diagram and pie chart](docs/img/mermaid.png)

Raw HTML in a document is **never executed** — it is shown as source in a labelled card. That is
a security decision, not a missing feature.

---

## Command line

```
mdview [file.md] [options]
```

| Option | Meaning |
| --- | --- |
| `--mode render\|source\|editor` | Start in a view mode |
| `--theme light\|dark\|auto` | Colour theme (`auto` follows Windows) |
| `--zoom 1.25` / `125%` / `+10%` | Zoom factor |
| `--width <px>` | Reading column width (380…2400) |
| `--toc` / `--no-toc` | Show or hide the outline sidebar |
| `--line-numbers` / `--no-line-numbers` | Line numbers in source/editor and code blocks |
| `--wrap` / `--no-wrap` | Wrap long code lines |
| `--collapse-code` / `--no-collapse-code` | Collapse long code blocks to a preview |
| `--font-size <12…28>`, `--line-height <1.2…2.4>` | Reading text size and line spacing |
| `--reading-font <name>` | Body font family (empty = theme default) |
| `--palette <json>` | Palette overrides, e.g. `{"Surface":"#fdf6e3"}` |
| `--focus` / `--no-focus` | Focus mode (dim blocks outside the viewport centre) |
| `--serif` / `--sans` | Reading font family |
| --numbering | Number the headings |
| `--profile <full\|commonmark\|github\|obsidian>` | Markdown compatibility profile (gfm, common-mark, cm, strict accepted) |
| `--check-links` | Offline link report for a local Markdown file; exit 0/1/2 |
| `--line <n>`, `--anchor <id>` | Jump to a line or a heading anchor |
| `--maximized`, `--fullscreen` | Window state |
| `--watch` / `--no-watch` | Reload on file change |
| `--export html\|text\|png\|pdf\|md\|epub\|svg\|docx`, `--out <file>` | Headless export (no window); refuses to overwrite the source and existing targets without `--force` |
| `--export-scale <0.5…4>`, `--paper a4\|letter` | Raster scale for HTML/PNG/SVG/EPUB and PDF page size |
| `--force` | Overwrite an existing output file (export, screenshots, icon/dialog captures) |
| `--print` | Open the print preview |
| `--lang auto\|en\|ru\|de\|es\|zh\|hi` | Interface language (also in Settings → Language; `auto` follows Windows) |
| `--no-session` | Ignore the saved session |
| `--portable` | Keep settings next to `mdview.exe` (`mdview.portable` marker enables this automatically) |
| `--reset-settings` | Restore defaults and exit |
| `--diagnostics` | Print fonts, DPI, theme, settings directory and its source (`roaming`/`portable`/`override`) |
| `--screenshot <file>` | Capture the live window (development, see docs/TESTING.md); overwrite requires `--force` |
| `--version`, `--help` | Version / this list |

Exit codes: `0` success, `2` bad arguments/missing input/output equals source, `3` output already exists without `--force`. Text input is decoded by BOM (UTF-8/UTF-16), strict UTF-8, then Windows-1251.

---

## Keyboard

```
Ctrl+O open · Ctrl+S save · Ctrl+Shift+S save as · F5 reload · Shift+F5 reload all tabs
Ctrl+R rendered · Ctrl+U source · Ctrl+E editor · Ctrl+Shift+M cycle
Ctrl+F find · F3 find again · Ctrl+Shift+F find in files · Esc close find
Ctrl+Shift+C copy Markdown · Ctrl+Shift+H copy HTML · Ctrl+K command palette · Alt+Left / Alt+Right history
Ctrl+W close tab · Ctrl+T new tab · Ctrl+Tab next tab
Ctrl+plus / Ctrl+minus / Ctrl+0 zoom · Ctrl+Shift+L theme · Ctrl+, settings
Ctrl+\ outline · Ctrl+Shift+P editor preview · Ctrl+P print preview · F1 shortcuts
```

---

## Design notes

The interface is a deliberately small design system rather than a pile of default controls:
an 8-pt spacing rhythm, one accent colour, two neutral scales, a 32 px toolbar, a reading sheet
with real margins, and a type scale that keeps the measure between 60 and 85 characters.
Every colour pair that carries text is checked for WCAG contrast in the test suite, so a palette
tweak cannot silently make a label unreadable.

Details, tokens and the reasoning: **[docs/DESIGN.md](docs/DESIGN.md)**.

---

## C# 15

The app targets `net11.0-windows` and is written in C# 15. Three of its features are used for
real, not for show:

* **Union types** — `FrontMatterValue` is a union of `string`, `IReadOnlyList<string>`, `bool` and
  `long`; front-matter parsing and rendering switch over it exhaustively.
* **Closed hierarchies** — the Markdown AST roots (`Block`, `Inline`) are `closed`, so every
  `switch` in the renderer and the HTML exporter is compiler-checked for exhaustiveness.
* **Collection-expression arguments** — hot lists are created as
  `List<Block> output = [with(capacity: blocks.Length + 2)];` instead of a separate allocation call.

---

## Build from source

```powershell
# .NET 11 SDK (C# 15) required — see docs/BUILD.md for the exact version and the
# two environment quirks this workspace has.
pwsh -File build/build.ps1 -Task test      # build + 602 checks
pwsh -File build/build.ps1 -Task publish   # artifacts/publish/mdview.exe (self-contained)
```

Project layout:

```
src/MdViewer.Core     Markdown parser, AST, highlighter, Mermaid parser, exporters
src/MdViewer.Render   Theme tokens, text shaping, layout, painting
src/MdViewer.App      WinForms shell: window, views, editor, chrome, CLI
src/MdViewer.Tests    Headless test runner + snapshot and UI smoke tools
docs/                 Architecture, Markdown matrix, CLI, design, testing, build
samples/              Feature tour and a Russian typography sample
```

---

## What it deliberately does not do

* **No telemetry and no background network traffic.** No update checks, no CDN fonts, no analytics.
  Network requests happen only for an http/https URL or SMB path you explicitly open and for the
  images/links those documents reference; opening a local document never probes an SMB share for
  an absolute UNC image. External images are blocked until you click **Allow external images** in
  the bar shown when the open document uses them; after consent remote images load only with the
  same 64 MB / 100 MP / 32 000 px limits, are blocked on loopback/private/link-local hosts unless
  the document is on that same host, and are capped per layout (24 requests, 10 s total); URL
  credentials and unsafe redirects are rejected; each hop resolves once and connects to the pinned,
  validated address (no DNS rebinding); only PNG/JPEG/GIF/WebP image signatures reach GDI+; the
  decoded-image cache is a bounded LRU; SMB images must stay on the document's own share; exported
  HTML drops UNC, protocol-relative and mixed-slash URLs. Print and GUI PDF export follow the same
  per-document consent: blocked external images are skipped and the consent bar is shown instead of
  fetching them silently. Headless exports load external images only with `--allow-remote-images`,
  and the private/loopback address policy still applies even when the switch is given. Behind a
  system HTTP proxy the connection goes to the proxy, so address pinning covers the client's own
  DNS check only — the client still refuses private addresses before sending the request, while the
  proxy resolves the target host independently.
* **Executable links are never launched; unknown types never reach ShellExecute.** Only images and
  PDF on the explicit allowlist open with the system application. Local links must be readable
  documents/images (`.md`, `.txt`, images, PDF) inside the document folder; other files ask for
  confirmation or are only revealed in Explorer, `file:` links resolve via `Uri` (including SMB
  shares), and device paths (`\\.\`, `\\?\`) are refused. A local document never probes an SMB link:
  UNC links are blocked before any file-system call; an SMB document may link only within its own
  share and asks first.
* **No HTML/JavaScript execution.** Documents cannot run code inside the viewer. Only the safe
  subset (`<details>/<summary>`, `<kbd>`, `<mark>`, `<sub>`, `<sup>`, `<br>`) becomes native nodes;
  any other raw HTML is shown as source.
* **No plugin system.** The feature set is the feature set.
* **Mermaid covers the common diagram types.** `flowchart`, `sequenceDiagram`, `pie`, `classDiagram`,
  `gantt`, `journey`, `erDiagram`, `gitGraph`, `mindmap`, `timeline`, `quadrantChart`, `xychart`,
  `block`, `sankey-beta`, `C4…`, `requirementDiagram`, `architecture-beta`, `packet-beta`, `kanban`,
  `radar`, `treemap` and `zenuml` are drawn natively; an unknown type shows its source
  with a clear note; DOT/D2/PlantUML support is a subset that falls back to a code card; a diagram
  that cannot be parsed never breaks the page.
* **Formulas speak the KaTeX/MathJax vocabulary** — the same commands a document written for either
  engine uses, extended with mhchem chemistry, siunitx units, equation tags and macros — but layout
  is produced by our own engine: no MathJax, no KaTeX, no web fonts, no network. Unknown commands,
  unknown `\begin{}` environments and broken input are printed as their source: a formula can never
  break the document.

## Copy, encodings, navigation, PDF and statistics

* **Direct PDF export** (`File → Export → PDF…` and `--export pdf`) paints every page through the
  same layout engine into a minimal PDF 1.4 file — no print dialog, no external library.
  **Command palette** (`Ctrl+K`) filters commands, the open document's headings and recent files.
  **Interface languages**: English, Russian, German, Spanish, Chinese and Hindi via
  Settings → Language or `--lang` (`auto` follows Windows).
* **Copy as Markdown** (`Ctrl+Shift+C`, toolbar and Edit menu) copies the active document's source;
  **Copy as HTML** (`Ctrl+Shift+H`) copies the standalone HTML document produced by the same
  exporter as “Export HTML”, wrapped as proper `CF_HTML` (`Version:0.9`, byte offsets,
  `<!--StartFragment-->`) with `UnicodeText` alongside so Word and Outlook paste formatted content.
  **Edit → Copy HTML fragment** copies only the body markup without `<html>/<head>/styles`.
* **Encodings**: files open by BOM (UTF-8/UTF-16LE/UTF-16BE), an HTTP `Content-Type charset` hint
  (BOM wins), strict UTF-8, then a Windows-1251 fallback; **File → Encoding** lets you reopen as
  UTF-8, UTF-16 or Windows-1251. The status bar shows the real encoding and saving keeps it
  (including the original BOM).
* **URLs and SMB**: **File → Open URL…** (`Ctrl+L`), `mdview https://…`, a dropped URL, recent files
  and session restore open http/https documents; `\\server\share\…` paths work everywhere a local
  path does. Fetching follows up to 5 redirects, uses the system proxy, sends no cookies, caps
  responses at 64 MB and reports HTTP/timeout errors. A document opened from a URL is read-only:
  Save goes through Save As, external editor opens the browser, F5 re-fetches; relative images and
  links resolve against the final URL, and `--export` accepts URLs too.
* **Recent files** (up to 10, persisted, missing local paths skipped; URLs and SMB paths stay visible
  without probing), **navigation history**
  (`Alt+Left`/`Alt+Right`), **document statistics** (View → Statistics and words · chars in the
  status bar), **open in external editor** (configurable command, default system association),
  **portable mode** (`--portable` or a `mdview.portable` marker file), copy file path/name and
  **Reload all tabs** (`Shift+F5`).
* Links in documents are restricted to HTTP/HTTPS/mailto/ftp and local/SMB `.md/.mdown/.txt` files
  inside the document folder. Other files ask for confirmation; executable files
  (`.exe`, `.bat`, `.hta`, `.msi`, `.lnk`, …) are **never launched** — the app only offers to reveal
  them in Explorer. Paths outside the document folder need confirmation. A local document still
  never triggers an SMB connection through an absolute UNC image; UNC images/links inside an SMB
  document and http/https images work. Links to `png/jpg/jpeg/gif/webp/pdf` in the document folder
  open through the system association. Exported HTML strips control characters and unsafe schemes
  (`javascript:`, `data:text/html`, `file:`, malformed `java<TAB>script:`) and keeps only the
  allowlist plus `data:image/png|jpeg|gif|webp`.
* **Other hardening**: block nesting is capped at 64 (info diagnostic), TeX recursion at 100; images
  are capped at 64 MB file / 10 MB data URI / 100 MP / 32 000 px per side with validated image data;
  documents over 64 MB are refused and binary files (NUL in the first 4 KB) need confirmation;
  settings are capped at 1 MB and written atomically; tab drops verify the source HWND belongs to
  this process; saving a document uses a temp file + atomic replace; `--export` refuses
  `out == source` (code 2) and existing targets without `--force` (code 3). `-Task publish` writes
  SHA-256 sums to `artifacts/checksums.txt`; code signing is documented in `docs/BUILD.md` as a TODO
  until a certificate/signtool is available in the release environment.

## Documentation in other languages

English · [Русский](README.ru.md) · [Deutsch](README.de.md) · [Español](README.es.md) ·
[中文](README.zh.md) · [हिन्दी](README.hi.md). The wiki is available in the same languages (base
English plus localized pages: `Home-ru`, `Home-de`, `Home-es`, `Home-zh`, `Home-hi`), and the
long-form documentation in [`docs/`](docs/README.md) exists as English originals plus localized
copies (`*.ru.md`, `*.de.md`, `*.es.md`, `*.zh.md`, `*.hi.md`).

---

## Author

**Mikhail Deynekin** — [Deynekin.com](https://Deynekin.com) · [github.com/paulmann](https://github.com/paulmann) · <Mikhail@Deynekin.com>

![About the application](docs/img/about.png)

## License

PolyForm Noncommercial License 1.0.0 — see [LICENSE](LICENSE).







