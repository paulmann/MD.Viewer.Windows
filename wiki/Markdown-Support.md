# Markdown support

CommonMark core plus the GFM and MD.Scribe extensions. The contract, including what degrades, is
[docs/MARKDOWN.md](https://github.com/paulmann/MD.Viewer.Windows/blob/main/docs/MARKDOWN.md).

| Area | Covered |
| --- | --- |
| Headings | ATX and multi-line setext, `{#custom-id}`, optional numbering |
| Emphasis | CommonMark delimiter stack: bold, italic, both, rule of three, intraword `_` stays literal, Unicode punctuation flanking; strike, `==mark==`, `^sup^`, `~sub~` |
| Code | fenced with `title="…"`, indented, highlighting for ~20 language families, copy button, line numbers, diff colours (`diff`/`patch`), collapse over 24 lines, copy with line numbers |
| Tables | per-column alignment, zebra rows, glossary tooltips from two-column tables, table editor dialog |
| Lists | nested, ordered with start values, task lists with drawn checkboxes |
| Quotes | quotes and GitHub alerts (`> [!NOTE]` … `> [!CAUTION]`) |
| Safe HTML | `<details>/<summary>` card, `<kbd>` key caps, `<mark>`, `<sub>`, `<sup>`, `<br>`; any other raw HTML is shown as source |
| Footnotes | reference and inline, collected at the bottom |
| Extras | `[TOC]`, YAML front matter, definition lists, emoji shortcodes (255), typographic replacements, ~350 HTML5 named entities + numeric references |
| Formulas | `$inline$`, `$$display$$` — KaTeX/MathJax plus mhchem, siunitx, tags and macros, see [Formulas](Formulas) |
| Diagrams | Mermaid natively: `flowchart`/`graph`, `sequenceDiagram`, `pie`, `classDiagram`, `stateDiagram-v2`, `gantt`, `journey`, `erDiagram`, `gitGraph`, `mindmap`, `timeline`, `quadrantChart`, `xychart`, `block`; DOT, D2 and PlantUML (sequence/class) subsets translated into the same renderer |
| Images | resolved relative to the document, captions from alt text, placeholder when missing |
| Input formats | CSV/TSV, Jupyter `.ipynb`, reStructuredText, AsciiDoc, LaTeX, Rmd/qmd converted to Markdown on open |

## Safety limits

* **URL sanitizer**: control characters U+0000–U+001F/U+007F are removed; only `http`, `https`,
  `mailto`, `ftp`, relative links and `data:image/png|jpeg|gif|webp` survive. `javascript:`,
  `data:text/html`, `file:` and malformed schemes become an empty href; relative paths and
  `\\server\share\…` pass through and are resolved by the link policy; HTML export uses the same
  policy. The test vector with link text `x` and destination `<java<TAB>script:alert(1)>`
  produces `href=""`.
* **Block nesting** is capped at 64 (`MarkdownOptions.MaxBlockDepth`): deeper content becomes text
  with an `info` diagnostic `Block nesting limit reached` in `document.Diagnostics`.
* **Math recursion** is capped at 100 (`MarkdownOptions.MaxMathDepth`): overflow marks the formula
  erroneous and returns a safe empty row; a formula never throws.
* **Images** are capped at 64 MB file, 10 MB data URI, 100 MP and 32 000 px per side; local, SMB,
  `data:` and http/https images load with `validateImageData: true`, while an absolute UNC image in
  a local document is refused. **Files** over 64 MB are refused; binary files (NUL in the first 4 KB)
  need confirmation; device namespaces are refused.

## Deliberate limits

* **Raw HTML is never executed.** Only the safe subset (`<details>/<summary>`, `<kbd>`, `<mark>`,
  `<sub>`, `<sup>`, `<br>`) becomes native nodes; any other inline HTML appears as literal text and
  block HTML is shown in a labelled card — a security decision, not a missing feature.
* **Network access is on demand only.** http/https documents and images load when you open or
  reference them (5 redirects, system proxy, no cookies, 64 MB cap); nothing runs in the background.
* **Math is a vocabulary, not an engine.** The commands are the ones KaTeX/MathJax accept plus the
  mhchem/siunitx extensions; the typesetting is ours, so nothing is downloaded and nothing is
  evaluated.
* Unsupported Mermaid types (`sankey-beta`, `C4…`, `requirementDiagram`, `architecture-beta`,
  `packet-beta`, `kanban`, `radar`, `treemap`, `zenuml`) show a source card with a diagnostic instead
  of breaking the page.
* **Diagram adapters are subsets**: DOT keeps node `label=` attributes; D2 skips nested blocks and
  styling keys; PlantUML covers sequence and class diagrams. A failed conversion falls back to the
  plain code card.

## Links and confirmation

Links to `.md/.mdown/.txt` inside the document folder open in the viewer; `png/jpg/jpeg/gif/webp/pdf`
inside that folder open through the system association. Other local files or paths outside the
folder ask for confirmation (default No). Executables (`.exe`, `.bat`, `.hta`, `.msi`, `.lnk`, …) are
never launched — only revealed in Explorer. SMB/UNC paths and http/https sources work on demand;
device namespaces (`\\.\`, `\\?\`) are refused. A local document's absolute UNC image is refused so
opening it never triggers SMB; relative images/links inside an SMB document resolve on its share.

## Profiles and new diagrams (1.8.0)

* **Profiles** — `full` (default), `commonmark`, `github`, `obsidian`. CommonMark disables tables, strike, task lists, footnotes, definition lists, marks, emoji, math, Mermaid, attributes, front matter, smart punctuation and single-newline breaks; GitHub keeps GFM plus front matter and Mermaid; Obsidian keeps vault syntax.
* **Mermaid** — `sankey-beta`, `radar-beta`, `treemap-beta`, `kanban`, `packet-beta`, `requirementDiagram`, `architecture-beta`, C4 (`C4Context`/`Container`/`Component`/`Dynamic`/`Deployment`) and `zenuml` are parsed and painted natively; malformed values and unknown types fall back safely.
