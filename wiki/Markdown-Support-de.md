# Markdown-Unterstützung

CommonMark-Kern plus GFM- und MD.Scribe-Erweiterungen. Vollständiger Vertrag:
[docs/MARKDOWN.md](https://github.com/paulmann/MD.Viewer.Windows/blob/main/docs/MARKDOWN.md).

| Bereich | Abgedeckt |
| --- | --- |
| Überschriften | ATX/setext, `{#id}`, Nummerierung |
| Auszeichnung | bold, italic, strike, `==mark==`, `^sup^`, `~sub~` |
| Code | fenced mit `title="…"`, eingerückt, ~20 Sprachfamilien, Kopierknopf |
| Tabellen | Ausrichtung, Zebra, Glossar aus zwei Spalten |
| Listen | verschachtelt, nummeriert, Aufgaben-Checkboxen |
| Zitate | Zitate und GitHub-Alerts (`> [!NOTE]` …) |
| Fußnoten | Referenz und inline, unten gesammelt |
| Extras | `[TOC]`, YAML-Front-Matter, Definitionslisten, Emoji (255), Typografie |
| Formeln | `$inline$`, `$$display$$` — KaTeX/MathJax, siehe [Formeln](Formulas-de) |
| Diagramme | Mermaid: flowchart, sequence, pie, class, state, gantt, journey |
| Bilder | relativ zum Dokument, Alt-Beschriftung, Platzhalter bei Fehlen |

## Sicherheit und Grenzen

* **URL-Sanitizer** entfernt Steuerzeichen U+0000–U+001F/U+007F; erlaubt sind nur `http`, `https`,
  `mailto`, `ftp`, relative Pfade und `data:image/png|jpeg|gif|webp`; `javascript:`,
  `data:text/html`, `file:`, UNC und kaputte Schemata (`java<TAB>script:`) → leerer href. HTML-Export
  nutzt dieselbe Politik.
* **Blocktiefe** max. 64 (`MaxBlockDepth`) mit Info-Diagnose `Block nesting limit reached`; tieferer
  Inhalt wird Text. **Mathe-Rekursion** max. 100.
* **Bilder**: max. 64 MB Datei / 10 MB Data-URI / 100 MP / 32 000 px pro Seite; UNC abgelehnt;
  `validateImageData: true`. **Dateien**: > 64 MB abgelehnt, Binärdateien (NUL in ersten 4 KB) fragen.
* **Raw HTML wird nie ausgeführt** und als Quelltext gezeigt; kein Netzwerk (entfernte Bilder werden
  nur markiert); nicht unterstützte Mermaid-Typen zeigen Quelltext.

## Links

Im Dokumentordner öffnen `.md/.mdown/.txt` im Viewer, `png/jpg/jpeg/gif/webp/pdf` über die
Systemzuordnung. Andere lokale Dateien/Pfade außerhalb fragen nach; Executables starten nie; UNC wird
ignoriert.
