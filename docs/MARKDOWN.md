# Markdown support

*English · [Русский](MARKDOWN.ru.md) · [Deutsch](MARKDOWN.de.md) · [Español](MARKDOWN.es.md) · [中文](MARKDOWN.zh.md) · [हिन्दी](MARKDOWN.hi.md)*

What the viewer understands, what it does with the rest, and where the code lives.

Legend: **full** — rendered as you would expect; **graceful** — rendered differently but never
broken; **source** — shown as text in a labelled card.

## Blocks

| Syntax | Result | Status |
| --- | --- | --- |
| `# H1` … `###### H6` | Heading with slug id, optional `{#custom-id}`, optional numbering | full |
| `Title` + `=====` / `-----` | Setext H1/H2; the text may span several lines, the underline ignores text length | full |
| Paragraphs | Shaped with word wrap, 1.62 line height | full |
| &#96;&#96;&#96;lang title="file" fences | Code card: header, highlighting, copy button, optional line numbers, diff colours (`diff`/`patch`), collapse bar for blocks over 24 lines, optional wrap | full |
| Indented code (4 spaces) | Code card without header | full |
| `> quote` | Quote with bar and soft background | full |
| `> [!NOTE]` `TIP` `IMPORTANT` `WARNING` `CAUTION` | Alert card with icon, title and tint | full |
| `- a` / `1. a` / nested | Lists, ordered start values, tight/loose spacing | full |
| `- [ ]` / `- [x]` | Task list with drawn checkboxes | full |
| `\| a \| b \|` + delimiter row | Table, per-column alignment, zebra rows | full |
| `---` / `***` / `___` | Thematic break | full |
| `![alt](path "title")` alone | Figure with caption, width attribute honoured | full |
| `Term` + `: Definition` | Definition list; several terms may share one definition | full |
| `[TOC]` | Inline table of contents built from headings | full |
| `$$ … $$` | Display math typeset by the built-in engine | full |
| &#96;&#96;&#96;mermaid with `graph` / `flowchart` | Native flowchart: boxes, diamonds, arrows, edge labels | full |
| &#96;&#96;&#96;mermaid with `sequenceDiagram` | Participants, lifelines, solid/dashed arrows, self-messages, notes, `loop`/`alt` frames, `autonumber` | full |
| &#96;&#96;&#96;mermaid with `pie` | Pie chart with legend, percentages, optional `showData` values | full |
| &#96;&#96;&#96;mermaid with `classDiagram` | Class boxes with annotation, members, typed relations, cardinalities | full |
| &#96;&#96;&#96;mermaid with `stateDiagram-v2` | States, transitions with labels, `[*]` start/end dots | full |
| &#96;&#96;&#96;mermaid with `gantt` | Sections, bars, milestones, `after` dependencies, date axis | full |
| &#96;&#96;&#96;mermaid with `journey` | Sections, tasks, 1…5 score dots, actors | full |
| &#96;&#96;&#96;mermaid with `erDiagram` | Entities with attribute blocks, relationships and cardinalities | full |
| &#96;&#96;&#96;mermaid with `gitGraph` | Commits, branches, merge/checkout | full |
| &#96;&#96;&#96;mermaid with `mindmap` | Indented tree with root shapes | full |
| &#96;&#96;&#96;mermaid with `timeline` | Periods, events | full |
| &#96;&#96;&#96;mermaid with `quadrantChart` / `xychart` | Point quadrant and x/y chart | full |
| &#96;&#96;&#96;mermaid with `block` (beta) | Block grid | full |
| &#96;&#96;&#96;mermaid with `sankey-beta`, `C4…`, `requirementDiagram`, `architecture-beta`, `packet-beta`, `kanban`, `radar`, `treemap`, `zenuml` | Native diagram visual | full |
| &#96;&#96;&#96;mermaid with an unknown type | Source card with the parser's reason | graceful |
| &#96;&#96;&#96;mermaid that fails to parse | Source card with the parser's reason | graceful |
| &#96;&#96;&#96;dot / `graphviz` | Graphviz `digraph`/`graph` subset (nodes with labels, `->`/`--` edges) translated to the flowchart renderer | full (subset) |
| &#96;&#96;&#96;d2 | D2 nodes, labels and `->` connections translated to the flowchart renderer | full (subset) |
| &#96;&#96;&#96;plantuml / `puml` | PlantUML sequence (`->`, `-->`, notes, frames) or class (`<|--`, `*--`, `-->`) subset translated to the native renderers | full (subset) |
| `<details><summary>…</summary>` … `</details>` | Native collapsible card | full |
| `<div>…</div>` and other raw HTML | Labelled "RAW HTML · NOT RENDERED" card | source |
| YAML front matter | Parsed into title/description/tags/author/date/draft/toc/numbering | full (not drawn as a block) |
| Footnotes `[^1]: …` | Collected at the bottom with numbers | full |

## Inlines

| Syntax | Result | Status |
| --- | --- | --- |
| `**bold**`, `*italic*`, `***both***` | Styled runs; CommonMark delimiter stack with the rule of three, intraword `_` stays literal, Unicode punctuation flanking | full |
| `~~strike~~`, `~sub~`, `^sup^`, `==mark==` | Styled runs | full |
| `<kbd>Ctrl</kbd>`, `<mark>hi</mark>`, `H<sub>2</sub>O`, `x<sup>2</sup>`, `a<br>b` | Native key cap / highlight / scripts / line break | full |
| `` `code` `` | Mono pill with tinted background | full |
| `[text](url "title")` | Link, hover underline, click opens | full |
| `[text][ref]`, `[ref][]`, `[ref]` | Reference links via `[ref]: url` | full |
| `<https://…>`, bare `https://…`, `www.…` | Autolinked | full |
| `[x](javascript:…)` | Neutralised: link text kept, href dropped | graceful |
| `[x](<java<TAB>script:…>)` | Control characters stripped before scheme check; unsafe schemes dropped | graceful |
| `![](data:image/png;base64,…)` | Image data URI allowed for png/jpeg/gif/webp only | full |
| `:rocket:` and ~255 common shortcodes | Emoji | full |
| `:not_a_code:` | Literal text | graceful |
| `$e^{i\pi}+1=0$` | Inline math typeset by the built-in engine | full |
| `$5 and $10` | Stays prose (currency rule) | full |
| `\*escaped\*` | Literal characters | full |
| `&amp;`, `&#8594;`, `&hellip;`, `&Alpha;`, `&rarr;` | Decoded HTML5 entities (~350 named names plus numeric references; NUL, surrogates and out-of-range values become U+FFFD) | full |
| `(A) --> [rel] --> (B)` in a code span | Chain graphic | full |
| Other inline HTML (`<span>`, `<b>`, `<a>`) | Literal text (never parsed as HTML) | source |

## Text layout rules

* Word wrap is greedy at spaces; a single token longer than the column is split by characters.
* Lines are broken after a hard break (two spaces, `\`, or a single newline — MD.Viewer legacy
  behaviour, on by default).
* Code blocks wrap by characters when "Wrap code" is on, keeping the card width fixed.
* Tables measure intrinsic column widths, then distribute the available width; a table never
  exceeds the reading column.

## Code highlighting

Language families recognised (aliases in parentheses):

* **C-like**: c, cpp, cs, java, js, ts, jsx, tsx, go, rust, php, swift, kotlin, scala, dart
* **Python**: py, python, python3
* **Shell**: sh, bash, zsh, console · **PowerShell**: ps1, powershell, pwsh
* **SQL**: sql, mysql, postgresql, sqlite, tsql
* **Data**: json, json5, yaml, yml, toml, ini, conf, env, properties
* **Markup**: html, xml, xaml, svg, vue, csproj · **CSS**: css, scss, less
* **Other**: markdown, diff, patch, gitignore, editorconfig

Anything else renders as plain monospace text — never an error.

## Glossary tooltips

Any two-column table is a glossary source, exactly like MD.Scribe: the first column is a term, the
second its definition, and `Term (ABBR)` registers the abbreviation, the long form and the combined
form. Hovering the term anywhere in the body shows a floating definition card; nothing is
duplicated in the document.

```markdown
| Term | Definition |
| ---- | ---------- |
| CSP (Content Security Policy) | A browser policy header that restricts sources. |
```

## Typography and line breaks

Two switches in **View**:

* **Single Enter breaks the line** (on by default — MD.Viewer legacy). Turn it off for classic
  CommonMark paragraph flow; two trailing spaces and a trailing `\` still break the line.
* **Typographic replacements** (off by default): `---` → —, `--` → –, `...` → …, `(c)/(r)/(tm)`,
  `!=` → ≠, `<=` → ≤, `>=` → ≥, `+-` → ±. Code spans and code blocks are never touched, and
  straight quotes stay straight because documentation is full of paths and measurements.

## Safety limits and diagnostics

* **URL sanitizer**: `InlineParser.SanitizeUrl` removes U+0000–U+001F and U+007F from the whole URL
  (and the returned value), then allows only `http:`, `https:`, `mailto:`, `ftp:`, relative paths
  (no colon before `/`, `?`, `#`) and `data:image/(png|jpeg|gif|webp);…`. `javascript:`, `vbscript:`,
  `data:text/html`, `file:`, unknown/malformed schemes and UNC prefixes become an empty href.
  Link reference definitions pass through the same sanitizer; `HtmlExporter.SafeUrl` uses it too.
* **Block nesting**: `MarkdownOptions.MaxBlockDepth` defaults to 64. Beyond the limit the remaining
  block content is emitted as a paragraph and a `MarkdownDiagnostic` with severity `info` and message
  `Block nesting limit reached` is added to `MarkdownDocument.Diagnostics`.
* **Math nesting**: `MarkdownOptions.MaxMathDepth` defaults to 100 and `MathParser.Parse` accepts an
  explicit `maxDepth`; reaching the limit marks the formula as erroneous and returns a safe empty
  row instead of overflowing the stack. `MathParser` never throws.
* **Image safety**: `ImageCache` loads local, SMB-relative, `data:` and http/https images with a
  64 MB file cap, 10 MB data URI cap, 100 megapixels / 32 000 px per side, and always calls
  `Image.FromStream(..., validateImageData: true)`. A local document's absolute UNC or `//host`
  image is refused so rendering never triggers an SMB probe; an SMB document's images must stay on
  its own server/share. External http/https images are blocked by default in the window — when a
  document uses them, a bar offers **Allow external images** for that document. After consent,
  remote images on loopback/private/link-local hosts remain blocked unless the document is an
  http(s) document on the same host; https documents cannot load http images; remote requests are
  capped at 24 per layout with an 8 s timeout.
* **File safety**: `FileGuard` refuses documents over 64 MB, asks before opening a binary file
  (NUL in the first 4 KB), and refuses device namespaces (`\\.\`, `\\?\`). Local files, SMB/UNC
  paths and http/https URLs are valid document sources; http(s) fetches are capped at 64 MB with a
  timeout and 5 redirects.
* **Diagnostics** live on `MarkdownDocument.Diagnostics`; unknown constructs degrade to source text
  or an info diagnostic rather than throwing.

## Rendering profiles

MarkdownOptions is selected by a named profile (Settings → Rendering profile or --profile <name>):

* **full** — every extension on (default).
* **commonmark** — strict CommonMark: tables, strikethrough, task lists, footnotes, definition lists, sub/sup, ==mark==, emoji shortcodes, math, Mermaid, attribute syntax, front matter, single-newline breaks, typography and pattern/glossary helpers off.
* **github** — GFM plus footnotes, math, Mermaid and front matter; MD-only syntax (definition lists, sub/sup, marks, emoji, attributes, single-newline breaks) off.
* **obsidian** — GFM-like set plus definition lists, ==mark==, emoji, attributes and smart punctuation; sub/sup and single-newline breaks off.

## Known gaps

What is **not** implemented, so you can plan around it:

* **Inline HTML is never executed or styled.** Only the safe subset — `<details>/<summary>`,
  `<kbd>`, `<mark>`, `<sub>`, `<sup>`, `<br>` — is mapped to native nodes; any other inline HTML
  appears as literal text and block HTML is shown in a labelled card. This is deliberate:
  documents cannot run or style anything.
* **Remote images are fetched on demand**, not in the background: http/https images (from a URL
  document or an absolute URL) load with the limits above and are cached per URL for the session.
* **URL documents are read-only on disk**: Save goes through Save As; there is no upload/PUT.
* **Entities cover ~350 HTML5 names plus numeric references**, not all 2200 HTML5 names; an
  unknown name stays verbatim.
* **Definition lists** accept up to eight term lines per block.
* **Mermaid**: an unknown diagram type shows its source (labelled card); all types listed above,
  including `sankey-beta`, `C4…`, `requirementDiagram`, `architecture-beta`, `packet-beta`, `kanban`,
  `radar`, `treemap` and `zenuml`, are drawn natively. Frames (`loop`/`alt`/`opt`) are labelled
  bands; `activate`/`deactivate` are ignored.
* **Diagram adapters are subsets**: DOT ignores attributes other than node `label=` and edge
  direction styles; D2 skips nested blocks (`{ … }`) and styling keys; PlantUML covers sequence
  and class diagrams only. A failed conversion falls back to the plain code card.
* **Formulas use the KaTeX/MathJax vocabulary**, read by our own parser and typesetter — no
  MathJax, no KaTeX, no web fonts. `docs/img`-level detail:
  * **Atoms**: ~210 symbol commands (Greek with variants, binary operators, relations, arrows of all
    four lengths and directions, large operators incl. `\oiint`/`\iiiint`, `\hbar`/`\ell`/`\Re`/`\Im`,
    `\aleph`/`\beth`, `\forall`/`\exists`/`\nexists`, ellipses, `\checkmark`, corners, `\TeX`/`\LaTeX`).
  * **Structures**: `\frac`/`\dfrac`/`\tfrac`/`\cfrac`, `\binom` family, the infix `a \over b`,
    `\atop`, `\choose`, `\brace`, `\brack`, `\above`, `\genfrac{}{}{}{}{}{}`, `\sqrt[n]{}`,
    scripts (also stacked), `\left…\middle…\right` with every fence, `\big`…`\Bigg` in all four sizes,
    `\overset`/`\underset`/`\stackrel`, `\overbrace`/`\underbrace` (and paren/group/bracket variants),
    `\boxed`/`\fbox`, `\cancel`/`\bcancel`/`\xcancel`, `\rule`, `\raisebox`, `\llap`/`\rlap`/`\clap`,
    `\phantom`/`\hphantom`/`\vphantom`, `\substack`/`\subarray`, `\boldsymbol`/`\bm`/`\pmb`/`\mathbfit`,
    `\mathop`/`\mathbin`/`\mathrel`/`\mathord`/`\mathopen`/`\mathclose`/`\mathpunct`,
    `\text`/`\textrm`/`\textsf`/`\texttt`/`\textbf`/`\textit`/`\textup`/`\textnormal`,
    `\mathrm`/`\mathbf`/`\mathit`/`\mathtt`/`\mathsf`/`\mathbb`/`\mathcal`/`\mathfrak`,
    `\operatorname`/`\operatorname*`, `\pmod`/`\bmod`/`\mod`/`\pod`, `\not`, `\href`/`\url`,
    the full spacing set (`\!` … `\negthickspace`, `\hspace{1em}`, `\kern`, `\mkern`, `\mskip`) and
    `\displaystyle`/`\textstyle`/`\scriptstyle`/`\scriptscriptstyle`.
  * **Extensions**: `\color`/`\textcolor`/`\colorbox` (named colours and `#RGB`/`#RRGGBB` hex),
    `\tag` (drawn as `(n)` at the right edge), `\label` + `\eqref` (document-wide references,
    `(??)` for an unknown label), `\newcommand`/`\renewcommand`/`\providecommand`/`\def` macros
    expanded before parsing, mhchem chemistry (`\ce`, `\pu`; upright elements, subscript counts,
    superscript charges, reaction arrows), siunitx units (`\si`, `\unit`, `\qty`), physics symbols
    (`\ohm`, `\angstrom`, `\micro`, `\celsius`), bra-ket (`\bra`, `\ket`, `\braket`) and derivatives
    (`\dv`, `\pdv`).
  * **Environments**: `matrix`, `pmatrix`, `bmatrix`, `Bmatrix`, `vmatrix`, `Vmatrix`, `smallmatrix`
    (and their `*` forms), `array` with a per-column preamble (`{lcr}`, `|`), `darray`, `subarray`,
    `cases`, `dcases`, `rcases`, `aligned`, `alignedat`, `align`, `gather`, `gathered`, `split`,
    `multline`, `equation`, `eqnarray`, `displaylines`, with `\\` rows, `&` columns and `\hline`
    rules (`\cline` is parsed, the partial span is drawn across the row).
  * **Tests**: every one of these is checked by `math coverage` — 110 formulas, ~900 commands — and
    `math extensions` (physics, chemistry, units, colours, tags, macros), so a regression in the
    vocabulary fails the build instead of showing up as raw TeX on screen.
  * **Not supported**: an unknown command or environment prints its source; `\nonumber`/`\notag`
    are accepted without cancelling a `\tag`. A formula never throws — bad input degrades to text.
  * The screen, the printer and the PNG export share the same typeset layout; the plain HTML export
    keeps the TeX source (`<span class="math-inline">`), while the rendered HTML export, PDF, EPUB
    and SVG embed the typeset formulas as images.

## Where it lives

| Concern | File |
| --- | --- |
| Blocks, inlines, AST | `src/MdViewer.Core/Markdown/BlockParser.cs`, `InlineParser.cs`, `Ast.cs` |
| Front matter, slugs, emoji, entities | `src/MdViewer.Core/Markdown/FrontMatter.cs`, `Slugger.cs`, `Emoji.cs`, `Entities.cs` |
| Glossary and statistics | `src/MdViewer.Core/Markdown/MarkdownParser.cs` |
| Typographic replacements | `src/MdViewer.Core/Markdown/Typography.cs` (`SmartTypography`) |
| Code highlighting | `src/MdViewer.Core/Highlighting/SyntaxHighlighter.cs` |
| Diagrams | `src/MdViewer.Core/Diagrams/*` (incl. `DiagramAdapters.cs` for DOT/D2/PlantUML), painters in `src/MdViewer.Render/Layout` (`ExtraDiagramVisuals.cs`) |
| Table model (editor, round-trip) | `src/MdViewer.Core/Markdown/MarkdownTableModel.cs` |
| Input format conversion (CSV, .ipynb, rst, adoc, TeX, Rmd) | `src/MdViewer.Core/Formats/InputFormats.cs` |
| HTML and text export | `src/MdViewer.Core/Export/HtmlExporter.cs` |
| CF_HTML clipboard payload | `src/MdViewer.Core/Export/CfHtml.cs` |
| Path safety | `src/MdViewer.Core/PathGuard.cs`, `src/MdViewer.App/LinkPolicy.cs` |

Front matter is available to the application (title, statistics, TOC flag) but is not drawn as a
card of its own.
