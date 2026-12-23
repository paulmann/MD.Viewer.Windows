# Markdown support

CommonMark core plus the GFM and MD.Scribe extensions. The contract, including what degrades, is
[docs/MARKDOWN.md](https://github.com/paulmann/MD.Viewer.Windows/blob/main/docs/MARKDOWN.md).

| Area | Covered |
| --- | --- |
| Headings | ATX and setext, `{#custom-id}`, optional numbering |
| Emphasis | bold, italic, both, strike, `==mark==`, `^sup^`, `~sub~` |
| Code | fenced with `title="…"`, indented, highlighting for ~20 language families, copy button |
| Tables | per-column alignment, zebra rows, glossary tooltips from two-column tables |
| Lists | nested, ordered with start values, task lists with drawn checkboxes |
| Quotes | quotes and GitHub alerts (`> [!NOTE]` … `> [!CAUTION]`) |
| Footnotes | reference and inline, collected at the bottom |
| Extras | `[TOC]`, YAML front matter, definition lists, emoji shortcodes (255), typographic replacements |
| Formulas | `$inline$`, `$$display$$` — the KaTeX/MathJax vocabulary, see [Formulas](Formulas) |
| Diagrams | Mermaid: `flowchart`/`graph`, `sequenceDiagram`, `pie`, `classDiagram`, `stateDiagram-v2`, `gantt`, `journey` |
| Images | resolved relative to the document, captions from alt text, placeholder when missing |

## Safety limits

* **URL sanitizer**: control characters U+0000–U+001F/U+007F are removed; only `http`, `https`,
  `mailto`, `ftp`, relative links and `data:image/png|jpeg|gif|webp` survive. `javascript:`,
  `data:text/html`, `file:`, UNC and malformed schemes become an empty href; HTML export uses the
  same policy. Test vector `[x](<java<TAB>script:alert(1)>)` produces `href=""`.
* **Block nesting** is capped at 64 (`MarkdownOptions.MaxBlockDepth`): deeper content becomes text
  with an `info` diagnostic `Block nesting limit reached` in `document.Diagnostics`.
* **Math recursion** is capped at 100 (`MarkdownOptions.MaxMathDepth`): overflow marks the formula
  erroneous and returns a safe empty row; a formula never throws.
* **Images** are capped at 64 MB file, 10 MB data URI, 100 MP and 32 000 px per side; UNC paths are
  rejected and image data is validated. **Files** over 64 MB are refused; binary files (NUL in the
  first 4 KB) need confirmation.

## Deliberate limits

* **Raw HTML is never executed.** It is shown as source in a labelled card — a security decision, not
  a missing feature.
* **Nothing is fetched from the network.** Remote images are marked as not loaded; the application
  makes no requests at all.
* **Math is a vocabulary, not an engine.** The commands are the ones KaTeX/MathJax accept; the
  typesetting is ours, so nothing is downloaded and nothing is evaluated. Numbering and colours are
  parsed but not drawn.
* Unsupported Mermaid types (`erDiagram`, `gitGraph`, `mindmap`, `timeline`, `quadrantChart`,
  `sankey`, `xychart`, `C4`, `block`) show a source card with a diagnostic instead of breaking the
  page.

## Links and confirmation

Links to `.md/.mdown/.txt` inside the document folder open in the viewer; `png/jpg/jpeg/gif/webp/pdf`
inside that folder open through the system association. Other local files or paths outside the
folder ask for confirmation (default No). Executables (`.exe`, `.bat`, `.hta`, `.msi`, `.lnk`, …) are
never launched — only revealed in Explorer. UNC/network paths are ignored everywhere.
