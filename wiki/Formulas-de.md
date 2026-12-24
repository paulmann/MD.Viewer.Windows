# Formeln

`$inline$` und `$$display$$` werden vom eingebauten TeX-Parser gelesen und vom eigenen Layout-Engine
gesetzt. Die **Vokabeln sind KaTeX/MathJax**: Brüche, Wurzeln, Skripte, `\left…\right`, Über-/Unter-
Setzungen, Rahmen, Abstände, Schriften, Funktionen, Umgebungen (`matrix`, `cases`, `aligned`, `array`…)
und ~210 Symbole. Nichts wird geladen; die aufrechte Schrift ist Cambria Math.

## Grenzen und Sicherheit

* Nummerierung (`\label`, `\tag`) und Farben werden gelesen, aber nicht gezeichnet.
* `\def`/`\newcommand` fehlen; unbekannte Befehle/Umgebungen erscheinen als Quelltext.
* **Eine Formel wirft nie eine Ausnahme:** Die Rekursion ist auf `MarkdownOptions.MaxMathDepth` (100)
  begrenzt; Überlauf markiert die Formel als fehlerhaft und liefert eine leere Zeile. 30 Ebenen
  funktionieren normal.

## Prüfung und Export

`math coverage` prüft 110 Formeln (~900 Befehle) auf ein Layout ohne Fallback-Knoten; die Tiefe deckt
`fix-04 recursion limits` ab. Bildschirm, Druck und PNG teilen das Layout; HTML-Export behält den
TeX-Quelltext in `span.math-inline` / `span.math-display`.

## Editor-Vervollständigung (1.8.0)

Ein Backslash mit Befehlspräfix im Editor öffnet die Vorschlagsliste; Enter/Tab fügt den Befehl ein, Esc schließt die Liste.
