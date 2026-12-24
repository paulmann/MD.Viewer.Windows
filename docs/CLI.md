# Command line reference

*English · [Русский](CLI.ru.md) · [Deutsch](CLI.de.md) · [Español](CLI.es.md) · [中文](CLI.zh.md) · [हिन्दी](CLI.hi.md)*

```
mdview [file.md | http(s)://… | \\server\share\file.md] [options]
```

Everything is optional. With no arguments the last session is restored (up to eight files);
`--no-session` disables that. The source argument accepts a local file, an SMB/UNC path or an
http/https URL; `Ctrl+L` opens a URL from the window and a dropped URL opens a tab.

## Opening and navigation

| Option | Alias | Meaning |
| --- | --- | --- |
| `file.md` | — | Open this file, SMB path or http/https URL; extra sources open as additional tabs |
| `--mode <render\|source\|editor>` | `-m`, `--view` | Start in a view mode (`raw`, `text`, `preview` accepted) |
| `--line <n>` | `-l` | Jump to line `n` (source/editor) or the section that contains it |
| `--anchor <id>` | `-a` | Scroll to a heading id |
| `--toc` / `--no-toc` | `--outline`, `--sidebar` | Show or hide the outline panel |
| `--maximized` | `--max` | Start maximized |
| `--fullscreen` | — | Borderless maximized window |

## Appearance

| Option | Meaning |
| --- | --- |
| `--theme <light\|dark\|auto>` | Colour theme; `auto` follows the Windows app mode |
| `--zoom <1.25>` | Absolute factor |
| `--zoom <125%>` | Percentage |
| `--zoom <+10%>` | Relative to the current value |
| `--width <px>` | Reading column width, clamped to 380…2400 |
| `--serif` / `--sans` | Reading font family |
| `--numbering` / `--no-numbering` | Number headings |
| `--line-numbers` / `--no-line-numbers` | Line numbers in source, editor and code blocks |
| `--wrap` / `--no-wrap` | Wrap long code lines |
| `--collapse-code` / `--no-collapse-code` | Collapse code blocks longer than 24 lines to a preview with a "show all" bar |
| `--font-size <12…28>` | Reading text size in dip (default 16) |
| `--line-height <1.2…2.4>` | Line-height multiplier (default 1.62) |
| `--reading-font <name>` | Body font family (empty = theme default) |
| `--palette <json>` | Palette overrides on top of the theme, e.g. `{"Surface":"#fdf6e3"}` |
| `--focus` / `--no-focus` | Focus mode: dim everything outside the block at the viewport centre |

## Output

| Option | Meaning |
| --- | --- |
| `--export <html\|text\|png\|pdf\|md\|epub\|svg>` | Export and exit, without opening a window (`pdf` renders pages through the layout engine into a minimal PDF 1.4 writer; `epub` builds an EPUB 3 archive; `svg` wraps the rendered page in one SVG with an embedded PNG); the source may be an http/https URL |
| `--export-scale <0.5…4>` | Raster scale for HTML/PNG/SVG/EPUB export (default 1 for HTML/PNG, 2 for EPUB/SVG fragments) |
| `--paper <a4\|letter>` | Page size for `--export pdf` (default `a4`) |
| `--out <file>` | Export target; defaults to the source name with a new extension (a URL's file name in the current directory) |
| `--force` | Overwrite an existing output file (without it `--export` exits with code 3) |
| `--allow-remote-images` | Let headless `--export png`/`pdf` load external http(s) images (off by default; the interactive window asks per document) |
| `--print` | Open the print preview with the document rendered |
| `--screenshot <file>` | Show the window, capture the client area, exit (development) |
| `--screenshot-delay <ms>` | Wait before capturing (default 700) |
| `--position <x,y>` | Open the window at this screen position (used when a tab is dragged to another screen) |
| `--ui-dump` | Print the live control geometry and exit (development) |
| `--menu-dump` | Open the File menu, print the button, menu and submenu rectangles with monitor matches, exit (development) |
| `--theme-clicks <n>` | Press the theme button n times before a screenshot (development) |
| `--width-clicks <n>` | Press the width button n times before a screenshot (development) |
| `--scroll <px>` | Scroll the rendered view before a screenshot (development) |
| `--prefs-shot <file>` | Capture the Settings dialog and exit (development) |
| `--about-shot <file>` | Capture the About dialog and exit (development) |
| `--print-preview-shot <file>` | Capture the print preview dialog and exit (development) |
| `--save-icon <file>` | Write the generated application icon and exit (development) |

## Other

| Option | Meaning |
| --- | --- |
| `--watch` / `--no-watch` | Reload when the file changes on disk |
| `--lang <auto\|en\|ru\|de\|es\|zh\|hi>` | Interface language (`auto` follows Windows; also in Settings → Language) |
| `--no-session` | Ignore the saved session |
| `--portable` | Keep `settings.json` (settings and tab session) next to `mdview.exe`; a `mdview.portable` marker file enables the same mode automatically |
| `--reset-settings` | Restore defaults and exit |
| `--diagnostics` | Print version, runtime, fonts, DPI, theme, settings directory and its source (`roaming`, `portable` or `override`) |
| `--version`, `-v` | Print the version |
| `--help`, `-h`, `-?` | Print this reference |

`--export` refuses to overwrite the source file (exit code 2) and refuses to overwrite any existing
target without `--force` (exit code 3); the same guard applies to `--screenshot`, `--save-icon`,
`--about-shot`, `--prefs-shot` and `--print-preview-shot`. Text input is decoded automatically: BOM (UTF-8 / UTF-16 LE /
UTF-16 BE), an HTTP `Content-Type charset` hint for URL sources (BOM wins), strict UTF-8, then
Windows-1251. `--export md` writes the decoded source text as UTF-8. URL fetches use the system
proxy, send no cookies, stop at 64 MB, validate every redirect (http/https + host only, no
credentials, at most 5 hops, no https → http downgrade, no public → private-network redirect) and
resolve each hop once to a validated, pinned address (no DNS rebinding). URLs with embedded
credentials (`user:pass@`) or over 8 192 characters are rejected. Headless `png`/`pdf` exports do
not load external images unless `--allow-remote-images` is passed; the per-layout limits (24
requests, 10 s total, 8 s per request, 64 MB / 100 MP / 32 000 px per image) still apply.

## Exit codes

| Code | Meaning |
| --- | --- |
| `0` | Success (including GUI runs and exports) |
| `1` | Export failed (I/O error or render-size limit) |
| `2` | Bad argument, unknown option, missing input file, or `--export` target equal to source |
| `3` | Output file already exists and `--force` was not passed |

## Notes

* The executable is a GUI-subsystem app, but it attaches to the parent console so `--version`,
  `--export` and `--diagnostics` print into PowerShell or `cmd`.
* A GUI process does not block PowerShell's `&`, so use `Start-Process -Wait` in scripts when the
  next step depends on the window being closed.
* Unknown options and impossible values are reported and the help text is printed; the app never
  starts with a silently wrong configuration. `--zoom`/`--width`/`--scroll` reject non-finite numbers.
* `--export` uses the same parser/exporter as the GUI: URL schemes are sanitised, raw HTML is never
  executed, and `--diagnostics` never prints document content.
* Opening a document with the GUI refuses files over 64 MB and asks before opening a binary file
  (NUL byte in the first 4 KB). `--export` reads through the same encoding detector.

- `--profile <full|commonmark|github|obsidian>` selects the rendering compatibility profile for this session (extension switches in `MarkdownOptions`).

- `--check-links` — audit local links of a document (exit 0 clean, 1 broken links, 2 bad arguments); never touches the network.
