# Testing

*English · [Русский](TESTING.ru.md) · [Deutsch](TESTING.de.md) · [Español](TESTING.es.md) · [中文](TESTING.zh.md) · [हिन्दी](TESTING.hi.md)*

```powershell
pwsh -File build/build.ps1 -Task test     # everything below, exit code 0/1
```

602 checks; the runner is a console executable (`mdview-tests.exe`) with no test
framework dependency.

| Suite | Checks | What it protects |
| --- | --- | --- |
| `parser` (12 sub-suites) | 72 | Every Markdown construct, front matter, footnotes, chains, entities, statistics |
| `parser: CommonMark emphasis` | 9 | Delimiter stack: intraword underscores, rule of three, punctuation flanking, nested runs |
| `parser: HTML5 entities` | 3 | Named/numeric decoding, HTML5 replacement rules, code spans untouched |
| `parser: setext headings` | 3 | Long/indented underlines, multi-line headings, spaced dashes stay a rule |
| `parser: fuzzing` | 4 | Random Markdown/TeX/Mermaid/adapter input never throws (parse, layout, export) |
| `parser: benchmark` | 1 | ~400-section document parses, lays out and exports within budget |
| `code blocks` | 7 | Line-number gutter and numbered copy, diff colours, collapse/expand, short blocks stay open |
| `reading settings` | 8 | Palette JSON validation, `WithReading` scaling, layout effects, font fallback, focus block, column width |
| `selection` | 5 | Copy/select-all on the rendered text map, context-menu targets, link copy |
| `editor formatting` | 10 | Toolbar operations: bold/italic/code/heading/list/task/quote/link/image/table/rule |
| `search & replace` | 5 | Search modes, replace one/all, whole-document scope, regex safety |
| `html rendered export` | 4 | Formulas and diagrams embedded as PNG data URIs, image map |
| `pagination & pdf` | 4 | Block pagination, page ranges, header/footer, bookmarks |
| `editor-preview sync` | 3 | Line↔Y mapping, click-to-line, viewport scroll sync |
| `input formats` | 8 | CSV/TSV, `.ipynb`, rst/adoc/tex/rmd/qmd conversion and detection |
| `safe html subset` | 6 | `details/summary`, `kbd`, `mark`, `sub/sup`, `br` as native nodes; other HTML stays source |
| `incremental & background layout` | 6 | Block signatures, reuse of unchanged blocks, width invalidation, background == sync |
| `export formats` | 4 | EPUB 3 archive layout and XHTML validity, SVG wrapper, A4/Letter PDF boxes, scaled PNG |
| `table editor` | 4 | Table model parse/serialise, add/remove rows and columns, editor range replacement |
| `accessibility` | 3 | Document/editor accessible objects, Tab link focus, Enter activation |
| `diagram adapters` | 6 | DOT, D2, PlantUML sequence/class → Mermaid, layout integration, fallback to code |
| `math extensions` | 7 | Physics/chemistry/unit commands, numbering, colours, macros, palette |
| `layout` | 13 | Wrapping, anchors, link regions, table width and overflow, zoom, pathological input |
| `math parser` | 9 | Fractions, scripts, roots, fences, matrices, unknown environments, broken input |
| `math layout` | 7 | Box metrics: fractions taller than letters, raised/lowered scripts, growing fences, matrix width |
| `math coverage` | 5 | 110 KaTeX/MathJax formulas (~900 commands) parse into a box with no fallback node, symbols resolve to glyphs, unknown commands still degrade |
| `theme` | 29 | WCAG contrast for every palette pair that carries text (including diff tints and markdown-object parts), both themes, plus registry detection |
| `start-up defaults`, `theme gesture` | 7 | Rendered start-up, remember-mode switch, `--mode` precedence, one-click theme flip |
| `view width`, `tabs`, `dragged tabs`, `menu placement` | 21 | 100/75/50 % narrowing, persisted choice, two documents in tabs, tab payload across processes, drop effects (including a live own-window HWND and rejection of a zero-handle payload), menu geometry |
| `diagrams` + `mermaid:*` | 24 | Flowchart, sequence, pie, class, state, gantt, journey, ER, gitGraph, mindmap, timeline, quadrant, xychart, block, shapes, labels, dispatch, fallbacks |
| `editor` | 4 | Insert/replace/selection, find hits, caret coordinates |
| `extras` | 19 | Emphasis corners, reference links, definition lists, typography, line breaks, glossary, images |
| `glossary hover` | 3 | Term hit-testing on the real document view |
| `print` | 9 | Pagination terminates and splits a long document; preview navigation, range validation, page rendering, page-boundary clipping, orientation, paper, colour, duplex, collation, print-to-file, page-setup printer adoption, `--print` help and six-language labels |
| `cf_html` | 4 | CF_HTML header offsets (full and fragment), byte offsets with Cyrillic, escaping |
| `encodings` | 9 | BOM detection, strict UTF-8, Windows-1251 fallback, forced reload, roundtrip save |
| `copy` | 4 | Clipboard content for Markdown/HTML/fragment, refusal without a document |
| `navigation history` | 4 | Collapse, depth limit, forward-branch truncation, back/forward over files |
| `statistics` | 3 | Words, characters, headings/code/images, reading time, form integration |
| `recent files` | 2 | Ordering, dedupe, ten-item cap, missing paths skipped |
| `external editor` | 2 | System association and safe single-argument command start |
| `portable` | 2 | `--portable` settings folder and corrupt settings fallback |
| `link policy` | 5 | Web schemes, relative resolution, SMB/UNC resolution, device paths refused, dangerous extensions |
| `parser depth limits` | 4 | Deep blockquotes, brackets, emphasis and TeX fractions never overflow |
| `image policy` | 3 | UNC images refused for local documents, `file:` images refused, oversized data URI refused |
| `html escaping` | 3 | Front matter/title/attribute escaping, dangerous URL schemes stripped |
| `cli hardening` | 3 | Non-finite numbers, overflows, `--portable` parsing |
| `render limits` | 1 | Absurd bitmap width is refused instead of allocated |
| `pdf export` | 2 | PDF header, catalog, page objects, xref offset, one- and multi-page output |
| `command palette` | 2 | Filter terms/case/limit; headings, commands and recent files in the palette |
| `link policy fixes` | 3 | Executable links never launch, `file:` resolves via URI, path traversal requires confirmation |
| `sanitize url` | 5 | Control characters in schemes, scheme allow/block lists, data-image allowlist, HTML export drops script href |
| `path guard` | 5 | UNC/network detection, links resolve UNC, local-document UNC image refused, UNC-document relative image allowed, session/recent keep SMB and URLs |
| `parser limits fixes` | 4 | Deep quotes/lists stay text with a diagnostic, 50 000 TeX braces do not crash, 30-level nesting works |
| `image limits fixes` | 3 | Oversized files rejected, huge data-URI rejected, valid images still render |
| `settings robustness` | 2 | Atomic save leaves no temp file, >1 MB settings ignored |
| `drag handle` | 1 | Foreign HWND rejected, own window accepted, zero handle rejected |
| `localization` | 6 | Six interface languages translate core labels, language codes normalize/cycle, Settings exposes saved language, persistence round-trip, MainForm applies language, `--lang` accepts all codes and rejects unknown |
| `fix-08 cli export` | 3 | Export refuses `out == source`, refuses overwrite without `--force`, help documents `--force` |
| `hard-02 file guard` | 2 | 64 MB open limit, SMB allowed and device paths refused, binary head (NUL byte) detection |
| `document source` | 4 | URL/UNC/file-URI normalisation, unsupported schemes and device paths, display name/location, relative web references |
| `charset hints` | 3 | windows-1251 hint, KOI8-R as `Other` with label, BOM wins over a conflicting charset |
| `web fetch` | 5 | Loopback HTTP GET, redirect final URL, 404 error, 64 MB-style byte cap, non-http schemes refused |
| `remote images` | 3 | Absolute http image loads, relative image resolves against document URL, missing URL reported |
| `url documents` | 2 | MainForm opens a redirected URL, decodes a windows-1251 response via charset |
| `export guard` | 1 | `--export` from a URL does not compare paths and still enforces `--force` |
| `source security` | 17 | Credentials/empty-host/over-long URLs rejected; localhost `file:` URIs normalized; URL file names sanitized (device names, length, traversal); private-host classification and DNS resolution; UNC share roots; redirect validation (scheme, credentials, downgrade, loop); external images blocked until allowed; `DocumentImages` detection; MainForm "Allow external images" prompt and consent; private-host image block and redirect block; cross-share SMB image block; per-layout image budget; exported HTML drops UNC/protocol-relative URLs; over-long charset ignored |
| `review link network policy` | 3 | Network flag on resolved targets; local documents refuse UNC links before any probe; SMB documents may link only within their own share |
| `review shell allowlist` | 2 | Only images/PDF pass `IsShellOpenAllowed`; dangerous handler/installer extensions are on the block list |
| `review dns and address policy` | 2 | IPv4-compatible/NAT64/reserved ranges are private; bounded TTL resolver cache; unresolvable hosts fail closed |
| `review image cache hardening` | 4 | Image signatures limited to PNG/JPEG/GIF/WebP; unsupported formats refused before decode; bounded LRU cache; content-addressed data-URI keys |
| `review remote time budget` | 1 | A layout stops fetching remote images once the 10 s time budget is spent |
| `review reload size limit` | 2 | `TextFile` refuses files over 64 MB; F5 reload refuses a file that grew beyond the limit |
| `review export url filter` | 1 | Mixed-slash and UNC URLs are dropped from exported HTML |
| `review cli remote images` | 1 | `--allow-remote-images` is off by default, parsed and documented |
| `ui layout` | 4 | Toolbar controls never overlap (760/820/1024/1280 px), File-menu button is the leftmost first button, language dropdown lists all seven codes, opens/expands the dialog and closes with height restored |
| `markdown objects` | 16 | Structured inline objects (links, images, nested badges), part colours, the object editor dialog and preview, outline navigation in Editor/Source, split-preview history, selection glyph bounds, logical line numbering and container-aware parsing |

The runner prints the per-suite tally at the end of every run, so the numbers above cannot drift
silently from the code.

## Tools in the test runner

```powershell
# structural dump of the parsed document
mdview-tests.exe --report samples\demo.md --width 900 [--deep]

# render a document straight to PNG (no window) — used for visual review
mdview-tests.exe --snapshot samples\demo.md out.png --theme dark --width 900 [--zoom 1.25]

# drive the real window through every mode and theme, verify the captures are not blank
mdview-tests.exe --ui-smoke samples\demo.md --out screenshots

# the same, but as documentation captures for one language
mdview-tests.exe --ui-smoke samples\demo.md --out docs\img --lang en   # rendered-light.png …
mdview-tests.exe --ui-smoke samples\ru-пример.md --out docs\img --lang ru  # …-ru.png
```

`--ui-smoke` opens `MainForm`, switches Rendered/Source/Editor and Light/Dark, captures the client
area with `PrintWindow` (the only reliable way for double-buffered controls) and fails if a capture
is smaller than 400×300 or contains fewer than 20 non-background samples.

`--lang en` writes the plain names (`rendered-light.png`) used by `README.md`, `--lang ru` writes the
`-ru` names used by `README.ru.md`. Both sets are produced by one command:

```powershell
pwsh -File build/doc-shots.ps1      # 12 files in docs/img, both languages
```

**A screenshot must not mix languages.** The English page shows English documents and English
interface text; the Russian page shows Russian ones. The picture and the reader's language are part
of the same claim, and a mismatch is a bug, not a cosmetic detail. The comment diagrams (`mermaid*.png`)
are rendered headless with `--export png`, so they contain the document and nothing else.

## Visual review helpers

Two Python scripts (Pillow) make screenshots checkable without an image viewer:

```powershell
python build\ascii_preview.py docs\img\rendered-light.png 110   # coarse luminance map
python build\probe.py docs\img\rendered-light.png               # colours at named points + ink density
```

`probe.py` prints the colour at the toolbar, sidebar, sheet and status bar, plus the ink ratio of
each region — enough to catch a chrome element that stopped painting or a theme that stopped
applying.

## Manual checks worth doing after a layout change

1. `--ui-smoke` captures: toolbar icons visible, sheet centred with margins, outline present.
2. Open a document with a long table and a code fence; scroll to the bottom — the outline highlight
   must follow, the scrollbar thumb must stay inside the track.
3. `Ctrl+F` in rendered mode: matches are painted, `Enter` scrolls to the current one.
4. Editor: type a list item, press `Enter` twice — the list ends; `Tab`/`Shift+Tab` indent blocks.
5. `--export html` and open the file in a browser: colours, tables and code cards must match.
6. `--export pdf` and open the file in a PDF viewer: every page is present and page breaks do not
   cut a code card in half.
7. `--print` → the built-in preview shows every page, printer choice, page setup, orientation,
   paper size, quality, tray, colour, duplex, copies, collation, page range and print-to-file;
   printing to "Microsoft Print to PDF" must not cut a code card in half or repeat content at a
   page bottom.

## What is not covered

* No golden-image comparison: bitmap diffs are brittle across Windows versions and DPI settings.
  The UI smoke suite checks geometry and ink, not pixel equality.
* Printing is verified through `PrintPageEventArgs` on a bitmap and the preview window, not through a real printer driver.
* PDF output is verified structurally (header, catalog, page objects, xref) — not in a specific
  external viewer; CF_HTML is verified by tests, not in Outlook.
* IME composition and accessibility (screen readers) are not tested.
