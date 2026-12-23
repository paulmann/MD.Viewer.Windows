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
| `--numbering` / `--no-numbering` | number the headings |
| `--toc` / `--no-toc` | outline sidebar |
| `--line-numbers` / `--no-line-numbers`, `--wrap` / `--no-wrap` | code presentation |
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
| `--export <html\|text\|png\|pdf\|md>` | export and exit, without a window (`pdf` writes PDF 1.4 through the layout engine) |
| `--out <file>` | export target; defaults to the source name with a new extension |
| `--force` | overwrite an existing output file (export, screenshots, dialog/icon captures) |
| `--print` | open the print dialog |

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
| `--prefs-shot <file>`, `--about-shot <file>` | capture a dialog |
| `--save-icon <file>` | write the generated application icon |
