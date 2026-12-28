# MD Viewer for Windows

A native Markdown reader and editor for Windows 10/11: own CommonMark/GFM parser, own layout engine,
GDI+ painting. **No browser engine, no .NET installation, no CDN, no telemetry** — one
self-contained `mdview.exe`.

📥 **[Download the latest release](https://github.com/paulmann/MD.Viewer.Windows/releases/latest)** —
installer 35.5 MB · portable exe 50.4 MB

| | |
| --- | --- |
| **Modes** | Rendered · Source (highlighted, read-only) · Editor (`Ctrl+E`; `Ctrl+Shift+P` splits a live preview) |
| **Editor** | Format menu and shortcuts (headings, bold, italic, strike, code block, link, table, rule), Find & Replace (`Ctrl+H`), auto-pairs, table editor dialog, symbol palette |
| **Themes** | Light, dark, and *follow Windows* — one click flips the appearance; palette overrides via JSON |
| **Reading** | Text size, line spacing, body font, focus mode, pinned column width; 100 % / 75 % / 50 % width next to the magnifier |
| **Tabs** | Every document in a tab; drag a tab to another monitor to give it its own window, or onto another window to make it a tab there (the source HWND is verified) |
| **Formulas** | TeX typeset by the built-in engine: fractions, roots, scripts, matrices, cases, limits, growing fences, colours, equation tags and `\eqref`. The **vocabulary is KaTeX/MathJax** plus mhchem (`\ce`, `\pu`) and siunitx units (`\si`, `\qty`) |
| **Diagrams** | Mermaid drawn natively: flowchart, sequence, pie, class, state, gantt, journey, ER, gitGraph, mindmap, timeline, quadrant chart, xy chart and block; Graphviz DOT, D2 and PlantUML (sequence/class) subsets are translated into the same renderer |
| **Code blocks** | Highlighting for ~20 language families, copy button, line numbers, diff colours (`diff`/`patch`), collapse of blocks over 24 lines, copy with line numbers |
| **Markdown** | CommonMark/GFM core, safe HTML subset (`<details>/<summary>`, `<kbd>`, `<mark>`, `<sub>`, `<sup>`, `<br>`), tables with an editor, glossary tooltips, footnotes, definition lists, `[TOC]`, YAML front matter, ~350 HTML5 entities |
| **Inputs** | CSV/TSV, Jupyter `.ipynb`, reStructuredText, AsciiDoc, LaTeX, Rmd/qmd converted on open; local files, SMB/UNC paths and http(s) URLs |
| **Copy / Export** | Copy as Markdown (`Ctrl+Shift+C`), Copy as HTML/CF_HTML (`Ctrl+Shift+H`), Copy HTML fragment; export HTML (formulas and diagrams embedded), plain text, PNG, PDF (A4/Letter), EPUB 3, SVG; print (`Ctrl+P` with built-in preview and print settings); command palette (`Ctrl+K`) |
| **Encodings** | BOM (UTF-8/UTF-16LE/BE), strict UTF-8 and Windows-1251 auto-detection; “Reopen as…” menu; saving preserves encoding and BOM |
| **Navigation** | Recent files (10), back/forward history (`Alt+←/→`), reload all (`Shift+F5`), outline, search, anchors |
| **Tools** | Document statistics, open in external editor, copy file path/name, portable mode (`--portable` / `mdview.portable`) |
| **Accessibility** | Document and editor accessible objects expose their text; Tab/Shift+Tab cycles links, Enter activates the focused link |
| **Languages** | English, Russian, German, Spanish, Chinese and Hindi (Settings → Language, `--lang`) |
| **Security** | Link confirmation policy, no executable launch, device paths refused, SMB/UNC and http/https sources on demand, URL sanitizer, parser/image/file limits, atomic saves, `--force` output guard |
| **Command line** | File(s), URL or SMB path, mode, theme, zoom, width, line, anchor, print, export (`html`, `text`, `png`, `pdf`, `epub`, `svg`, `md`), portable, diagnostics |
| **Network** | On demand only: http/https URLs (`Ctrl+L`, CLI, drop) and SMB paths open with their relative images/links; local documents never trigger SMB; no telemetry or update checks |

## Where to read next

* **[Getting Started](Getting-Started)** — install, first run, keyboard, editing, reader settings.
* **[Tabs and Screens](Tabs-and-Screens)** — moving documents between windows and monitors.
* **[Formulas](Formulas)** — what the TeX engine typesets, command by command.
* **[Markdown Support](Markdown-Support)** — the construct-by-construct matrix and safety limits.
* **[Command Line](Command-Line)** — every switch and exit code.
* **[Building](Building)** — toolchain, tasks, checksums and signing TODO.
* **[Troubleshooting](Troubleshooting)** — link confirmation, limits, encodings, diagnostics.
* **[Changelog](Changelog)** — what changed and when.

## Other languages

The wiki is available as the English base plus localized page sets (`Home-ru`, `Home-de`,
`Home-es`, `Home-zh`, `Home-hi`). The README is available in
[English](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.md),
[Русский](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.ru.md),
[Deutsch](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.de.md),
[Español](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.es.md),
[中文](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.zh.md),
[हिन्दी](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.hi.md).

The long-form documentation lives in the repository:
[`docs/`](https://github.com/paulmann/MD.Viewer.Windows/tree/main/docs) — English originals plus
localized copies with a language suffix (`*.ru.md`, `*.de.md`, `*.es.md`, `*.zh.md`, `*.hi.md`).

## Licence

PolyForm Noncommercial 1.0.0 — see [LICENSE](https://github.com/paulmann/MD.Viewer.Windows/blob/main/LICENSE).

## New in 1.10.1

* **csharp-code-review hardening** — the full review pipeline (StyleCop/Roslynator/SonarAnalyzer and `dotnet format`) was run; analyzer autofixes and manual fixes resolve the production Bug/Vulnerability/Critical/Blocker findings, and the third pass reports none.
* **Reliability** — explicit timeouts on every `Regex` in the diagram/LaTeX parsers, `InlineParser`, `FindInFiles` and `EpubExporter`; duplicate math negation entry, identical branches, float-sentinel comparison and a redundant `continue` fixed; `CancellationToken` flows through `Task.Run`, `ContinueWith`, `WriteAsync` and `FlushAsync`, with async writes in `WebFetch` and the test server.
* **Hardening and cleanup** — `RevealInExplorer` and print settings use the absolute `explorer.exe` path; literal `http://` removed from German/Hindi hints; dead fields, locals and redundant null-forgiving operators removed; `DefinitionItem`, `CommandNames`, `PaperSizeNames`, locks, localization and formatting improved.
* 602 checks, zero compiler warnings.
