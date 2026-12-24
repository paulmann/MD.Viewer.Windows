# Troubleshooting

## “You must install or update .NET to run this application”

You are running a **development build**, not the shipped program. `dotnet build` produces
`mdview.dll` (no `.exe`, deliberately); the only `mdview.exe` in the repository is
`artifacts/publish/mdview.exe`, and the download from the release page is the same self-contained
file — it carries the runtime inside and starts on a machine without .NET.

How to tell them apart:

| File | Size | Runtime |
| --- | ---: | --- |
| `artifacts/publish/mdview.exe` (release asset) | ~50 MB | inside the file |
| installed `C:\Program Files\Deynekin\MD.Viewer\mdview.exe` | ~114 MB | inside the file |
| an old framework-dependent apphost | ~130 KB | needs .NET 11 |

## A link does not open or asks for confirmation

Only `http`/`https`/`mailto`/`ftp` links and local `.md`/`.mdown`/`.txt` files inside the document
folder open directly. Other local files and paths outside the document folder ask for confirmation
(default **No**). Executables (`.exe`, `.bat`, `.hta`, `.msi`, `.lnk` and the rest of the audit
blocklist) are **never launched** — the app only offers to reveal them in Explorer (`explorer.exe
/select` via `ArgumentList`).

SMB/UNC paths (`\\server\share\…`, `file://server/...`) and http/https URLs open on demand: use
`File → Open URL…` (`Ctrl+L`), the CLI, or drop a file/URL onto the window. A relative image/link in
an SMB or URL document resolves against that document; a local document still does not open an
absolute UNC image. Device namespaces (`\\.\`, `\\?\`) are refused. Links to
`png/jpg/jpeg/gif/webp/pdf` in the document folder open through the system association.

Exported HTML drops control characters and unsafe schemes (`javascript:`, `data:text/html`,
`file:`, malformed `java<TAB>script:`); only the allowlist plus `data:image/png|jpeg|gif|webp` remains.

## A file is too large or looks binary

`FileGuard` refuses documents over **64 MB** (`FileGuard.MaxOpenFileBytes`). A file whose first
4 KB contain a NUL byte is treated as binary and asks **“Open it anyway?”** (default No).

Images are limited to 64 MB file, 10 MB data URI, 100 megapixels and 32 000 px per side; larger
images show a diagnostic instead of loading.

## A document hangs or a formula overflows

Block nesting is capped at 64 (`MarkdownOptions.MaxBlockDepth`) with an info diagnostic
`Block nesting limit reached`; TeX recursion is capped at 100 (`MarkdownOptions.MaxMathDepth`).
Excess content degrades to text/empty math row instead of crashing. Diagnostics are available on
`MarkdownDocument.Diagnostics`.

## A formula renders as source

Unknown command or environment. See [Formulas](Formulas) for the supported set; a formula never
breaks the rest of the page.

## A long code block is collapsed

**View → Collapse long code blocks** is on: blocks over 24 lines show a 12-line preview and a *Show
all N more lines* bar. Click the bar, or right-click the block → *Show all lines*; to see every block
expanded, turn the option off. Right-click also offers *Copy code* and *Copy code with line numbers*.

## A large document takes a moment to appear

Documents above 200 000 characters are parsed and laid out on a background thread; a *Laying out a
large document…* toast shows meanwhile, the window stays responsive, and the result of an outdated
edit is discarded. Unchanged blocks are reused on the following layouts.

## Focus mode hides part of the page

**View → Focus mode** dims everything except the block in the middle of the viewport (150/255
surface veil) to help reading long text. Scroll to move the focus; turn the switch off to restore the
normal page.

## Text size, font or colours do not change

The reader controls live in the **View** menu: *Text size* (14–22 px), *Line spacing* (1.4–2.0),
*Reading font* (theme default or an installed family), *Column width*, *Focus mode*. A custom palette
is JSON in `settings.json` (`PaletteJson`), e.g. `{"Surface":"#fdf6e3"}`: an invalid document, unknown
key or bad colour is ignored and the theme stays unchanged. A font that is not installed falls back
to the UI font.

## The menu appears on the wrong monitor

Fixed in 1.6.0 — the `…` File-menu button is the first button in the far-left corner, and
second/third-level menus unfold to the right, clamped to the button's monitor. `--menu-dump` prints
the button, menu and submenu rectangles with their monitor match. Older builds: update.

## The window is not where I left it

The saved position is validated against the virtual desktop, so unplugging a monitor keeps the window
reachable. `--position x,y` overrides it for one session.

## Screenshots are blank

`Control.DrawToBitmap` does not capture double-buffered custom controls. Use `--screenshot`, which
goes through `PrintWindow`, or `-Task shots` for the full smoke suite. Existing output files require
`--force`.

## Where are my settings?

`%APPDATA%\MD.Viewer\settings.json`. With `--portable` or a `mdview.portable` marker file,
`settings.json` lives next to `mdview.exe`. Settings are written atomically and files over 1 MB are
ignored (defaults are used). `--reset-settings` restores defaults. `--diagnostics` prints the actual
settings directory and its source (`roaming`, `portable` or `override`). Reader fields stored there:
`ReadingFontSize`, `ReadingLineHeight`, `ReadingFont`, `PaletteJson`, `FocusMode`, `ColumnWidth`,
`CollapseCode`.

## A document opens in the wrong mode or encoding

Files always open rendered. If you want the last mode back, enable **View → Remember the last view
mode** (or pass `--mode`). Encoding is detected from BOM, strict UTF-8, then Windows-1251; use
**File → Encoding → Reopen as…** to override; saving keeps encoding and BOM.

## Diagnostics

```powershell
mdview.exe --version        # version + whether the runtime is embedded
mdview.exe --diagnostics    # fonts, DPI, system theme, settings path/source
mdview.exe --ui-dump        # control geometry and layout statistics
```

Diagnostics never print document content.

## 1.9.1 notes

* **Pasted HTML links** — control-character or backslash schemes (`java<TAB>script:x`, `java\script:x`), UNC targets and drive paths are not kept as link targets; relative links with a colon in the query or fragment still convert. The DOCX importer rejects any DTD/entity declaration.
* **Print preview** — changing the printer inside **Page setup…** updates the sidebar and is the printer the job goes to; a removed printer falls back to the device now at that position; driver errors show a message instead of closing the dialog.

## 1.9.0 notes

* **“This app doesn't support print preview”** — `Ctrl+P`, **File → Print…** and `--print` now open MD Viewer's own preview window; the Windows 11 system dialog is no longer used. Choose settings in the preview and press **Print** (or `Enter`); `Esc` closes it.
* Quality, tray and duplex rows appear only when the selected printer's driver reports those capabilities. Page setup and printer properties open the driver's own dialogs; print-to-file writes the driver's output for the selected printer.

## 1.8.0 notes

* Unknown `--profile` value — the command line refuses it (`unknown profile`); Settings falls back to `full`.
* A draft was restored on open — an autosave snapshot newer than the file exists; save the document or discard the draft.
* `--check-links` works offline on local files only; it reports unsafe schemes, UNC/device paths and missing anchors without opening anything.
* DOCX import refuses packages over 512 entries or 32 MB unpacked and any path traversal.
