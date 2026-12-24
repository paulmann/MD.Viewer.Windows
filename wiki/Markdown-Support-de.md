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
  `data:text/html`, `file:` und kaputte Schemata (`java<TAB>script:`) → leerer href; relative Pfade
  und `\\server\share\…` werden von der Link-Politik aufgelöst. HTML-Export nutzt dieselbe Politik.
* **Blocktiefe** max. 64 (`MaxBlockDepth`) mit Info-Diagnose `Block nesting limit reached`; tieferer
  Inhalt wird Text. **Mathe-Rekursion** max. 100.
* **Bilder**: max. 64 MB Datei / 10 MB Data-URI / 100 MP / 32 000 px pro Seite; lokale/SMB/data/http(s)-Bilder
  mit `validateImageData: true`; absolute UNC-Bilder in lokalen Dokumenten abgelehnt. **Dateien**:
  > 64 MB abgelehnt, Binärdateien (NUL in ersten 4 KB) fragen; Geräte-Namespaces abgelehnt.
* **Raw HTML wird nie ausgeführt** und als Quelltext gezeigt; Netzwerk nur auf Anfrage (http/https
  Dokumente/Bilder, 5 Redirects, System-Proxy, keine Cookies, 64 MB); nicht unterstützte Mermaid-Typen
  zeigen Quelltext.

## Links

Im Dokumentordner öffnen `.md/.mdown/.txt` im Viewer, `png/jpg/jpeg/gif/webp/pdf` über die
Systemzuordnung. Andere lokale Dateien/Pfade außerhalb fragen nach; Executables starten nie;
Geräte-Namespaces (`\\.\`, `\\?\`) sind gesperrt; SMB/UNC- und http/https-Quellen funktionieren auf
Anfrage; absolute UNC-Bilder in lokalen Dokumenten bleiben gesperrt.

## Profile und neue Diagramme (1.8.0)

* **Profile** — `full` (Standard), `commonmark`, `github`, `obsidian`. CommonMark deaktiviert Tabellen, Strike, Aufgabenlisten, Fußnoten, Definitionslisten, Marks, Emoji, Mathe, Mermaid, Attribute, Front Matter, Typografie und einzelne Zeilenumbrüche; GitHub behält GFM sowie Front Matter und Mermaid; Obsidian behält die Vault-Syntax.
* **Mermaid** — `sankey-beta`, `radar-beta`, `treemap-beta`, `kanban`, `packet-beta`, `requirementDiagram`, `architecture-beta`, C4 (`C4Context`/`Container`/`Component`/`Dynamic`/`Deployment`) und `zenuml` werden nativ geparst und gezeichnet; fehlerhafte Werte und unbekannte Typen fallen sicher auf die Quellkarte zurück.
