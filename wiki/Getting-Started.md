# Getting Started

## Install

Run `MD.Viewer-1.6.2-setup.exe`. It installs into `C:\Program Files\Deynekin\MD.Viewer`, adds an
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
| Editor | `Ctrl+E` | A real editor: soft wrap, block indent, list continuation, undo, find |

`Ctrl+Shift+M` cycles. Files always open **rendered**; **View → Remember the last view mode** brings
back the old behaviour.

## Copy, encodings, navigation and statistics

* **Edit → Copy as Markdown** (`Ctrl+Shift+C`) copies the source; **Copy as HTML** (`Ctrl+Shift+H`)
  copies a standalone HTML document as proper `CF_HTML` (byte offsets, fragment markers) with
  `UnicodeText` alongside; **Copy HTML fragment** copies body markup only.
* **File → Encoding → Reopen as…** chooses UTF-8, UTF-16 or Windows-1251 manually; the status bar
  shows the actual encoding and saving preserves it (including the BOM).
* **File → Open URL…** (`Ctrl+L`) opens an http/https document (the CLI and drag-and-drop accept URLs
  too); **File → Recent** lists up to 10 paths (missing local entries are skipped; URLs and SMB paths
  stay visible); **View → Back/Forward** or `Alt+←/→` walks navigation history; **View → Statistics**
  shows counts and reading time, while the status bar shows `words · chars`.
* **File → Open in external editor** (configurable command; default system `.md` association),
  **Copy file path/name**, **Reload all tabs** (`Shift+F5`), **Open in external editor command…**.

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
| `Ctrl+B` / `Ctrl+I` / `Ctrl+K` | Bold / italic / link in the editor |
| `Ctrl+W`, `Ctrl+T`, `Ctrl+Tab` | Close tab, new tab, next tab |
| `Ctrl+plus` / `Ctrl+minus` / `Ctrl+0` | Zoom |
| `Ctrl+Shift+M` / `Ctrl+Shift+L` / `Ctrl+\` | Mode / theme / outline |
| `Ctrl+Shift+P` / `Ctrl+P` | Editor and live preview side by side / print |
| `Ctrl+,` | Settings |
| `F1` | Shortcut list |

## Settings

`%APPDATA%\MD.Viewer\settings.json` holds preferences, recent files and the session (or next to
`mdview.exe` in portable mode). Settings are written atomically and files over 1 MB are ignored.
**View → Settings…** (`Ctrl+,`) edits the useful ones: new files in tabs or in a new window, view
width, remember the last mode, outline sidebar. Settings survive both upgrade and uninstall.
