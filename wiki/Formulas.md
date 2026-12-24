# Formulas

`$inline$` and `$$display$$` are read by the built-in TeX parser and typeset by the built-in layout
engine. The **vocabulary is KaTeX's** — a formula written for KaTeX or MathJax parses here — but
nothing is loaded: no MathJax, no KaTeX, no web fonts, no network. The upright face is Cambria Math,
which ships with Windows.

## Structures

| Construct | Commands |
| --- | --- |
| Fractions | `\frac`, `\dfrac`, `\tfrac`, `\cfrac`, `\genfrac{}{}{}{}{a}{b}`, and the infix `a \over b`, `\atop`, `\above` |
| Binomials | `\binom`, `\dbinom`, `\tbinom`, `n \choose k`, `n \brace k`, `n \brack k` |
| Roots | `\sqrt{x}`, `\sqrt[3]{x}` |
| Scripts | `x_i`, `x^2`, `x_i^j`, `\sum_{i=1}^{n}`, `\lim_{x\to0}` — limits go above and below an operator in display style |
| Fences | `\left( … \middle| … \right)`, every delimiter name, `\big`/`\Big`/`\bigg`/`\Bigg` and their `l`/`r` forms, `\left.` / `\right.` |
| Above and below | `\overset`, `\underset`, `\stackrel`, `\overbrace`/`\underbrace` (+ paren, group, bracket variants), `\substack` |
| Frames and strikes | `\boxed`, `\fbox`, `\cancel`, `\bcancel`, `\xcancel` |
| Spacing | `\quad`, `\qquad`, `\,`, `\;`, `\:`, `\!`, `\enspace`, `\thinspace`, `\medspace`, `\thickspace`, `\negthinspace`, `\negmedspace`, `\negthickspace`, `\hspace{1em}`, `\hspace*`, `\kern`, `\mkern`, `\mskip` |
| Visibility | `\phantom`, `\hphantom`, `\vphantom`, `\smash`, `\llap`, `\rlap`, `\clap`, `\raisebox`, `\rule` |
| Faces | `\text`, `\textrm`, `\textsf`, `\texttt`, `\textbf`, `\textit`, `\textup`, `\textnormal`, `\mathrm`, `\mathbf`, `\mathit`, `\mathtt`, `\mathsf`, `\mathbb`, `\mathcal`, `\mathscr`, `\mathfrak`, `\boldsymbol`, `\bm`, `\pmb`, `\mathbfit` |
| Functions | `\sin` … `\csc`, `\sinh` … `\artanh`, `\log`, `\ln`, `\lg`, `\exp`, `\det`, `\gcd`, `\lim`, `\liminf`, `\limsup`, `\max`, `\min`, `\sup`, `\inf`, `\Pr`, `\sgn`, `\operatorname{sgn}`, `\operatorname*{arg\,min}` |
| Classes | `\mathop`, `\mathbin`, `\mathrel`, `\mathord`, `\mathopen`, `\mathclose`, `\mathpunct` |
| Moduli | `\pmod{n}`, `\bmod`, `\mod`, `\pod` |
| Undoing | `\not=`, `\not\in`, `\not\subset`, … |
| Links | `\href{url}{text}`, `\url{…}` |
| Styles | `\displaystyle`, `\textstyle`, `\scriptstyle`, `\scriptscriptstyle`, `\limits`, `\nolimits` |
| Colours | `\color{red}{…}`, `\textcolor{#2563EB}{…}`, `\colorbox{yellow}{…}` — named colours and `#RGB` / `#RRGGBB` hex |
| Numbering | `\tag{7}` draws `(7)` at the right edge; `\label{eq:e}` binds the tag for `\eqref{eq:e}` anywhere in the document |
| Macros | `\newcommand`, `\renewcommand`, `\providecommand` (with `[n]` arguments) and `\def\name{…}` expanded before parsing |

## Physics, chemistry and units

| Construct | Commands |
| --- | --- |
| Physics symbols | `\ohm` (Ω), `\angstrom` (Å), `\micro` (µ), `\celsius` (°C), `\degree`, `\kelvin` and the rest of the unit names |
| Quantum notation | `\bra{\psi}`, `\ket{\psi}`, `\braket{\phi\|psi}` |
| Derivatives | `\dv{f}{x}` → df/dx, `\pdv{f}{x}` → ∂f/∂x |
| Chemistry (mhchem) | `\ce{2H2O -> 2H2 + O2}`, `\ce{N2 + 3H2 <=> 2NH3}`, charges `Na+`, `Cl-`; arrows `->`, `<-`, `<=>`, `=>`, `<->`; element letters upright, counts as subscripts, charges as superscripts |
| SI units (siunitx) | `\si{\kilo\gram\meter\per\second\squared}` → kg·m/s², `\unit{…}`, `\qty{5}{\milli\volt}` → 5 mV, `\pu{1.5e3 kJ}` |

Prefixes from `yocto` to `yotta` and unit names from `volt` to `molperliter` are recognised; an
unknown unit word is printed as text.

## Symbols

About 210 commands: Greek with variants (`\epsilon`/`\varepsilon`, `\phi`/`\varphi`, `\varkappa`),
the binary operators (`\oplus` … `\curlyvee`), relations (`\leqslant`, `\precsim`, `\vDash`,
`\pitchfork`, `\between`), arrows of every length and direction (`\longrightarrow`,
`\Longleftrightarrow`, `\rightleftharpoons`, `\twoheadrightarrow`, `\rightsquigarrow`), large operators
(`\sum`, `\iiiint`, `\oiint`, `\bigsqcup`), `\hbar`, `\ell`, `\Re`, `\Im`, `\aleph`, `\beth`, `\imath`,
`\jmath`, `\wp`, `\infty`, `\partial`, `\nabla`, `\forall`, `\exists`, `\nexists`, the ellipses
(`\ldots`, `\cdots`, `\vdots`, `\ddots`, `\iddots`), corners, `\checkmark`, `\maltese`, `\pounds`,
`\yen`, `\TeX`, `\LaTeX`.

**Format → Symbols** in the editor inserts these from a palette grouped by category (Greek,
operators, arrows, relations, misc).

## Environments

`matrix`, `pmatrix`, `bmatrix`, `Bmatrix`, `vmatrix`, `Vmatrix`, `smallmatrix` (and the `*` forms),
`array` with a per-column preamble — `\begin{array}{l|cr}` — `darray`, `subarray`, `cases`, `dcases`,
`rcases`, `aligned`, `alignedat`, `align`, `gather`, `gathered`, `split`, `multline`, `equation`,
`eqnarray`, `displaylines`.

Rows break with `\\`, columns with `&`, and `\hline` / `\hdashline` / `\cline{1-2}` draw rules inside
an array.

```markdown
$$
\begin{array}{c|r}
\hline
n & n^2 \\
\hline
1 & 1 \\
2 & 4 \\
\hline
\end{array}
$$
```

## What is not supported

* **`\nonumber` / `\notag`** are accepted and do not cancel a `\tag` of the same formula.
* Anything else — an unknown command, an unknown `\begin{}` environment, broken input — is printed as
  its source, in place, and the rest of the page keeps rendering. **A formula can never throw.**

## Safety

Recursion depth is limited to `MarkdownOptions.MaxMathDepth` (100). Excessively nested braces or
environments mark the formula erroneous and return a safe empty row instead of overflowing the
stack; no input can crash the viewer. A legitimate 30-level nesting is unaffected.

## How it is verified

`math coverage` in the test suite parses 110 formulas covering roughly 900 commands and requires each
one to produce a laid-out box with real metrics and no fallback node. `math extensions` covers the
physics, chemistry, unit, colour, tag and macro commands. A vocabulary regression fails the build; it
cannot reach a document as raw TeX. Depth-limit regressions live in the parser depth suites.

## Exports

The screen, the printer and the PNG export share the same typeset layout. The plain HTML exporter
keeps the TeX source in `<span class="math-inline">` / `<span class="math-display">`, while the
rendered HTML export, PDF, EPUB and SVG embed the typeset formulas as images.

## Editor completion (1.8.0)

Typing a backslash followed by a command prefix in the editor opens the completion list; Enter/Tab inserts the command, Esc closes the list.
