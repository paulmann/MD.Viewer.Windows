# Command line

```text
mdview [file.md | http(s)://… | \\server\share\file.md] [more…] [options]
```

Several sources open as tabs (local files, SMB/UNC paths and http/https URLs). Exit codes: `0`
success, `2` bad arguments/missing input/output equal to source, `3` output already exists without
`--force`.

## Appearance

| Switch | Meaning |
| --- | --- |
| `--mode <render\|source\|editor>` | start in a specific mode (`raw`, `text`, `preview` accepted) |
| `--theme <light\|dark\|auto>` | colour theme |
| `--zoom <1.25\|125%\|+10%>` | zoom factor; non-finite values rejected |
| `--width <px>` | reading column width (380…2400); cannot exceed the pane |
| `--serif` / `--sans` | reading font family |
| `--reading-font <name>` | body font family (empty = theme default) |
| `--font-size <12…28>` | reading text size in dip (default 16) |
| `--line-height <1.2…2.4>` | line-height multiplier (default 1.62) |
| `--palette <json>` | palette overrides, e.g. `{"Surface":"#fdf6e3"}` |
| `--focus` / `--no-focus` | focus mode: dim blocks outside the viewport centre |
| `--numbering` / `--no-numbering` | number the headings |
| `--toc` / `--no-toc` | outline sidebar |
| `--line-numbers` / `--no-line-numbers` | line numbers in the editor and code blocks |
| `--wrap` / `--no-wrap` | wrap long code lines |
| `--collapse-code` / `--no-collapse-code` | collapse code blocks over 24 lines to a preview |
| `--maximized`, `--fullscreen` | window state |
| `--position <x,y>` | window origin in screen coordinates (used by a dragged tab) |

## Navigation

| Switch | Meaning |
| --- | --- |
| `--line <n>` | jump to a line |
| `--anchor <id>` | jump to a heading anchor |

## Output

| Switch | Meaning |
| --- | --- |
| `--export <html\|text\|png\|pdf\|md\|epub\|svg>` | export and exit, without a window (`pdf` writes PDF 1.4 through the layout engine; `epub` builds an EPUB 3 archive; `svg` wraps the rendered page in one SVG with an embedded PNG) |
| `--export-scale <0.5…4>` | raster scale for HTML/PNG/SVG/EPUB export |
| `--paper <a4\|letter>` | page size for `--export pdf` (default `a4`) |
| `--out <file>` | export target; defaults to the source name with a new extension |
| `--force` | overwrite an existing output file (export, screenshots, dialog/icon captures) |
| `--allow-remote-images` | let headless `--export png`/`pdf` load external http(s) images |
| `--print` | open the print preview |

`--export` refuses to overwrite the source file (code `2`) and refuses an existing target without
`--force` (code `3`); the source may be an http/https URL (default output name taken from the URL
path in the current directory). Text is decoded by BOM (UTF-8/UTF-16), an HTTP `Content-Type
charset` hint (BOM wins), strict UTF-8, then Windows-1251. URL fetches use the system proxy, send no
cookies, follow at most 5 redirects and stop at 64 MB. `--export` shares the GUI parser/exporter:
schemes are sanitized, raw HTML is never executed.

## Other

| Switch | Meaning |
| --- | --- |
| `--watch` / `--no-watch` | reload when the file changes on disk |
| `--lang <auto\|en\|ru\|de\|es\|zh\|hi>` | interface language (`auto` follows Windows; also in Settings → Language) |
| `--no-session` | ignore the saved session |
| `--portable` | keep `settings.json` next to `mdview.exe` (`mdview.portable` marker enables automatically) |
| `--reset-settings` | restore defaults and exit |
| `--diagnostics` | print version, runtime, fonts, DPI, theme, settings path and source (`roaming`/`portable`/`override`) |
| `--version`, `--help` | version, help |

## Aliases

`-m`, `--view` = `--mode` · `-l` = `--line` · `-a` = `--anchor` · `--outline`, `--sidebar` =
`--toc` · `--max` = `--maximized` · `-v` = `--version` · `-h`, `-?` = `--help`.

## Development switches

These exist for the screenshot and layout suites; they are documented because they are useful when
reporting a bug. Existing outputs are refused without `--force`.

| Switch | Meaning |
| --- | --- |
| `--screenshot <file>`, `--screenshot-delay <ms>` | capture the client area and exit |
| `--ui-dump` | print control geometry, tabs and layout statistics |
| `--menu-dump` | open the File menu, print the button and menu rectangles in screen coordinates |
| `--theme-clicks <n>`, `--width-clicks <n>` | press the theme / width button n times (capped at 1000) |
| `--scroll <px>` | scroll the rendered view |
| `--prefs-shot <file>`, `--about-shot <file>`, `--print-preview-shot <file>` | capture a dialog |
| `--save-icon <file>` | write the generated application icon |

## New in 1.8.0

| Switch | Meaning |
| --- | --- |
| `--profile <full\|commonmark\|github\|obsidian>` | Markdown compatibility profile (`gfm`, `common-mark`, `cm`, `strict` are accepted aliases) |
| `--check-links` | Offline link report for a local Markdown file; exit code `0` ok, `1` broken links, `2` usage/read error |
| `--export docx` | Minimal OOXML DOCX export |

## New in 1.9.0

| Switch | Meaning |
| --- | --- |
| `--print` | open the built-in print preview window |
| `--print-preview-shot <file>` | development: capture the print preview window and exit |
