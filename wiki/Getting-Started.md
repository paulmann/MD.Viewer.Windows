# Getting Started

## Install

Run `MD.Viewer-1.10.0-setup.exe`. It installs into `C:\Program Files\Deynekin\MD.Viewer`, adds an
entry to *Installed apps*, offers shortcuts (Start menu, desktop, Quick Launch, Favorites) and
registers `.md`. Silent switches and the install/uninstall checklist:
[docs/INSTALLER.md](https://github.com/paulmann/MD.Viewer.Windows/blob/main/docs/INSTALLER.md).

**Portable:** `mdview.exe` anywhere, no installation. The file carries its own .NET runtime — a
machine without .NET starts it just fine. Add `--portable` or create a `mdview.portable` marker file
next to the exe to keep `settings.json` there as well.

## First run

Launching with no arguments restores the previous session (up to 8 tabs); `--no-session` starts
empty. Drag `.md` files onto the window to open them in tabs.

## The three modes

| Mode | Shortcut | What you get |
| --- | --- | --- |
| Rendered | `Ctrl+R` | The laid-out document: typography, tables, callouts, code cards, diagrams, formulas |
| Source | `Ctrl+U` | Raw Markdown, read-only, syntax-coloured, line numbers |
| Editor | `Ctrl+E` | A real editor: soft wrap, block indent, list continuation, undo, Format menu, find & replace |

`Ctrl+Shift+M` cycles. Files always open **rendered**; **View → Remember the last view mode** brings
back the old behaviour.

## Editing helpers

The **Format** menu in the editor applies Markdown without typing markers: headings (`Ctrl+1` … `Ctrl+6`),
bold (`Ctrl+B`), italic (`Ctrl+I`), strike (`Ctrl+Shift+X`), code block (`Ctrl+Shift+K`), link
(`Ctrl+K`), image, table, rule, task list. Typing pairs brackets and quotes, continues lists on
Enter, moves list items on Tab and moves lines with `Alt+↑`/`Alt+↓`. **Format → Table editor** opens
a grid for the table under the caret (add or remove rows and columns, set alignment, apply);
**Format → Symbols** inserts Greek letters, arrows, operators, maths and currency symbols.

**Find & Replace** (`Ctrl+H`) searches the whole document with the same modes as Find (match case,
whole word, regular expression) and offers Replace and Replace all.

## Code blocks

Code cards show a language header with a **Copy** button. **View → Line numbers** numbers both the
editor and code blocks; **View → Wrap code** wraps long lines; **View → Collapse long code blocks**
turns blocks longer than 24 lines into a 12-line preview with a *Show all N more lines* bar (click
the bar or use the context menu). `diff`/`patch` blocks colour added and removed lines. Right-click
a card for **Copy code** and **Copy code with line numbers**.

## Reader settings

**View** also carries the appearance controls: **Focus mode** dims everything except the block at
the centre of the viewport; **Text size** (14–22 px), **Line spacing** (1.4–2.0), **Reading font**
(theme default or an installed family such as Georgia or Cambria) and **Column width** (Auto or
600 / 720 / 840 / 960 px) tune the page. A custom palette lives in `settings.json` as `PaletteJson`,
for example `{"Surface":"#fdf6e3","Accent":"#b45309"}` — the same value works with `--palette` and
unknown colours are ignored.

## Input formats

Besides Markdown, the viewer opens **CSV/TSV** (as tables), Jupyter **`.ipynb`** notebooks (Markdown
cells and code blocks), **reStructuredText**, **AsciiDoc**, **LaTeX** and **Rmd/qmd** files: the
text is converted to Markdown on open, and *Save as* proposes a `.md` name.

## Copy, encodings, navigation and statistics

* **Edit → Copy as Markdown** (`Ctrl+Shift+C`) copies the source; **Copy as HTML** (`Ctrl+Shift+H`)
  copies a standalone HTML document as proper `CF_HTML` (byte offsets, fragment markers) with
  `UnicodeText` alongside; **Copy HTML fragment** copies body markup only. In the rendered view
  select text with the mouse and copy it with `Ctrl+C` or the context menu; the same menu copies a
  link address or a code block.
* **File → Export** writes standalone HTML (formulas and diagrams embedded as images), plain text,
  PNG, PDF (A4 or Letter), EPUB 3 or SVG; **Print** (`Ctrl+P`) opens the built-in print preview
  (printer, page setup, orientation, paper, quality, tray, colour, duplex, copies, collation, page
  range, print to file) and prints directly from there.
* **File → Encoding → Reopen as…** chooses UTF-8, UTF-16 or Windows-1251 manually; the status bar
  shows the actual encoding and saving preserves it (including the BOM).
* **File → Open URL…** (`Ctrl+L`) opens an http/https document (the CLI and drag-and-drop accept URLs
  too); **File → Recent** lists up to 10 paths (missing local entries are skipped; URLs and SMB paths
  stay visible); **View → Back/Forward** or `Alt+←/→` walks navigation history; **View → Statistics**
  shows counts and reading time, while the status bar shows `words · chars`.
* **File → Open in external editor** (configurable command; default system `.md` association),
  **Copy file path/name**, **Reload all tabs** (`Shift+F5`), **Open in external editor command…**.
* Clicking a paragraph in the rendered view moves the editor caret to the matching source line, and
  scrolling the editor scrolls the preview. Documents above 200 000 characters are laid out in the
  background with a *Laying out a large document…* notice, and unchanged blocks are reused between
  layouts.

## Safety checks

Links to files outside the document folder ask for confirmation; executables are never launched
(only revealed in Explorer); device namespaces are refused; SMB/UNC paths and http/https URLs open on
demand with their relative images/links; a local document never probes SMB for an absolute UNC
image; exported HTML sanitises URL schemes; parser depth, image sizes and open-file size (64 MB) are
limited; binary files ask before opening. See [Troubleshooting](Troubleshooting) and
[Command Line](Command-Line).

## Keyboard

| Keys | Action |
| --- | --- |
| `Ctrl+O` / `Ctrl+S` / `Ctrl+Shift+S` | Open / save / save as |
| `F5` / `Shift+F5` | Reload the file / reload all tabs |
| `Ctrl+Shift+C` / `Ctrl+Shift+H` | Copy as Markdown / Copy as HTML |
| `Alt+Left` / `Alt+Right` | Navigation history back / forward |
| `Ctrl+F`, `F3`, `Shift+F3`, `Esc` | Find, next, previous, close find |
| `Ctrl+H` | Find & Replace |
| `Ctrl+B` / `Ctrl+I` / `Ctrl+K` | Bold / italic / link in the editor |
| `Ctrl+1` … `Ctrl+6`, `Ctrl+Shift+X`, `Ctrl+Shift+K` | Heading 1–6 / strike / code block (editor) |
| `Alt+↑` / `Alt+↓` | Move the current line (editor) |
| `Ctrl+W`, `Ctrl+T`, `Ctrl+Tab` | Close tab, new tab, next tab |
| `Ctrl+plus` / `Ctrl+minus` / `Ctrl+0` | Zoom |
| `Ctrl+Shift+M` / `Ctrl+Shift+L` / `Ctrl+\` | Mode / theme / outline |
| `Ctrl+Shift+P` / `Ctrl+P` | Editor and live preview side by side / print |
| `Ctrl+,` | Settings |
| `Tab` / `Shift+Tab` / `Enter` in the rendered view | Move link focus / open the focused link |
| `F1` | Shortcut list |

## Settings

`%APPDATA%\MD.Viewer\settings.json` holds preferences, recent files and the session (or next to
`mdview.exe` in portable mode). Settings are written atomically and files over 1 MB are ignored.
**View → Settings…** (`Ctrl+,`) edits the useful ones: new files in tabs or in a new window, view
width, remember the last mode, outline sidebar. The reader controls live in the **View** menu and
are stored in the same file (`ReadingFontSize`, `ReadingLineHeight`, `ReadingFont`, `PaletteJson`,
`FocusMode`, `ColumnWidth`, `CollapseCode`). Settings survive both upgrade and uninstall.

## New in 1.10.0

* **Markdown object editor** — double-clicking a link, image or nested badge in Editor or Source opens fields for every part (alt/text, image or link address, tooltip) with a live preview from the standard `MarkdownRenderer`; **Choose file…** fills address fields, UNC and device paths are rejected, and the dialog works in Editor and Source.
* **Structured inline objects** — `InlineObjectParser` splits links, images and nested badges into their parts (escaping, empty and angle-bracket destinations, quoted/parenthesized titles, quote/list/fence containers); every part has its own token kind and palette colour in the light and dark themes, with WCAG checks.
* **Outline navigation in Editor and Source** — headings inside containers keep absolute line numbers, the outline jumps to the heading in Editor, Source and split preview, large documents parse the outline in the background, and split-preview Back/Forward history is restored.
* **Selection and review fixes** — text is drawn with `TextFormat.Typographic` so glyphs stay inside the selection rectangle and caret; timers, watchers, renderers and cancellation sources are disposed, background tasks cancel cleanly, background layouts stay on their tab, preview sync and math-block caching are fixed, normalized matching is allocation-free, and a tab after a quote prefix works.
* **Checks** — 584 → 602.
