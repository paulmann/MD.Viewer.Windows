# MD Viewer for Windows

A native Markdown reader and editor for Windows 10/11: own CommonMark/GFM parser, own layout engine,
GDI+ painting. **No browser engine, no .NET installation, no CDN, no telemetry** — one
self-contained `mdview.exe`.

📥 **[Download the latest release](https://github.com/paulmann/MD.Viewer.Windows/releases/latest)** —
installer 35.1 MB · portable exe 50 MB

| | |
| --- | --- |
| **Modes** | Rendered · Source (highlighted, read-only) · Editor (`Ctrl+E`; `Ctrl+Shift+P` splits a live preview) |
| **Themes** | Light, dark, and *follow Windows* — one click flips the appearance |
| **Tabs** | Every document in a tab; drag a tab to another monitor to give it its own window, or onto another window to make it a tab there (the source HWND is verified) |
| **Width** | 100 % / 75 % / 50 % of the pane next to the magnifier; 100 % is measured after the outline |
| **Formulas** | TeX typeset by the built-in engine: fractions, roots, scripts, matrices, cases, limits, growing fences. The **vocabulary is KaTeX/MathJax** — ~210 symbols and the whole command set |
| **Diagrams** | Mermaid drawn natively: flowchart, sequence, pie, class, state, gantt, journey |
| **Copy / Export** | Copy as Markdown (`Ctrl+Shift+C`), Copy as HTML/CF_HTML (`Ctrl+Shift+H`), Copy HTML fragment; standalone HTML, plain text, PNG, direct PDF, print; command palette (`Ctrl+K`) |
| **Encodings** | BOM (UTF-8/UTF-16LE/BE), strict UTF-8 and Windows-1251 auto-detection; “Reopen as…” menu; saving preserves encoding and BOM |
| **Navigation** | Recent files (10), back/forward history (`Alt+←/→`), reload all (`Shift+F5`), outline, search, anchors |
| **Tools** | Document statistics, open in external editor, copy file path/name, portable mode (`--portable` / `mdview.portable`) |
| **Languages** | English, Russian, German, Spanish, Chinese and Hindi (Settings → Language, `--lang`) |
| **Security** | Link confirmation policy, no executable launch, device paths refused, SMB/UNC and http/https sources on demand, URL sanitizer, parser/image/file limits, atomic saves, `--force` output guard |
| **Command line** | File(s), URL or SMB path, mode, theme, zoom, width, line, anchor, print, export, portable, diagnostics |
| **Network** | On demand only: http/https URLs (`Ctrl+L`, CLI, drop) and SMB paths open with their relative images/links; local documents never trigger SMB; no telemetry or update checks |

## Where to read next

* **[Getting Started](Getting-Started)** — install, first run, keyboard, new features.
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

The long-form documentation lives in the repository: [`docs/`](https://github.com/paulmann/MD.Viewer.Windows/tree/main/docs).

## Licence

PolyForm Noncommercial 1.0.0 — see [LICENSE](https://github.com/paulmann/MD.Viewer.Windows/blob/main/LICENSE).
