# MD Viewer für Windows

Ein nativer Markdown-Reader und -Editor für Windows 10/11: eigener CommonMark/GFM-Parser, eigenes
Layout, GDI+-Rendering. **Keine Browser-Engine, keine .NET-Installation, kein CDN, keine Telemetrie** —
eine eigenständige `mdview.exe`.

📥 **[Neueste Version herunterladen](https://github.com/paulmann/MD.Viewer.Windows/releases/latest)** —
Installer 35,5 MB · portable EXE 50.4 MB

## Funktionen

* **Modi**: Gerendert (`Ctrl+R`), Quelle (`Ctrl+U`, schreibgeschützt, Syntaxfarben) und Editor
  (`Ctrl+E`; `Ctrl+Shift+P` zeigt eine Live-Vorschau).
* **Kopieren**: „Als Markdown kopieren“ (`Ctrl+Shift+C`), „Als HTML kopieren“ (`Ctrl+Shift+H`) als
  echtes `CF_HTML` (`Version:0.9`, UTF-8-Byte-Offsets, Fragment-Marker) plus `UnicodeText`, und
  „HTML-Fragment kopieren“ nur für den Body. Export als eigenständiges HTML, Text, PNG, direktes
  PDF (eigener minimaler Writer, ohne Druckdialog) und Druck mit eigener Vorschau und
  Druckeinstellungen (Drucker, Seiteneinrichtung, Ausrichtung, Papierformat, Qualität,
  Papierquelle, Farbe, Duplex, Kopien, Sortierung, Seitenbereich, Druck in Datei);
  **Befehlspalette** (`Ctrl+K`) für Befehle, Überschriften und zuletzt verwendete Dateien.
* **Sprachen**: Englisch, Russisch, Deutsch, Spanisch, Chinesisch und Hindi über Einstellungen →
  Sprache oder `--lang` (`auto` = wie Windows).
* **Kodierungen**: BOM (UTF-8/UTF-16LE/BE), striktes UTF-8 und Windows-1251-Fallback; **Datei →
  Kodierung → Neu laden als…**; die Statusleiste zeigt die tatsächliche Kodierung, Speichern erhält
  Kodierung und BOM.
* **Navigation und Werkzeuge**: Zuletzt geöffnete Dateien (10), Verlauf zurück/vor (`Alt+←/→`),
  alle Tabs neu laden (`Shift+F5`), Dokumentstatistik (Wörter, Zeichen, Zeilen, Überschriften,
  Codeblöcke, Bilder, Lesezeit), Öffnen im externen Editor (konfigurierbarer Befehl), Pfad/Name
  kopieren, portabler Modus (`--portable` oder Marker `mdview.portable`).
* **Formeln und Diagramme**: KaTeX/MathJax-Vokabular (~210 Symbole, volle Konstruktionsmenge) mit
  eigenem TeX-Layout; Mermaid nativ (Flowchart, Sequenz, Pie, Klasse, State, Gantt, Journey).
* **Netzwerk nur auf Anfrage**: HTTP(S)-URLs und SMB-Pfade (`\\server\share\…`) werden auf
  ausdrückliche Anfrage geöffnet, samt relativen Bildern/Links; lokale Dokumente lösen kein SMB aus.

## Sicherheit

* Dokumentlinks: nur `http/https/mailto/ftp` und lokale `.md/.mdown/.txt` im Dokumentordner öffnen
  direkt; andere lokale Dateien und Pfade außerhalb des Ordners fragen nach (Standard: Nein).
  Ausführbare Dateien (`.exe`, `.bat`, `.hta`, `.msi`, `.lnk`, …) werden **niemals gestartet** — nur
  im Explorer angezeigt. SMB/UNC-Pfade (`\\server\share\…`, `file://server/...`) lassen sich öffnen;
  Geräte-Namespaces (`\\.\`, `\\?\`) bleiben gesperrt, und ein lokales Dokument öffnet über ein
  absolutes UNC-Bild keine SMB-Verbindung.
* `file:` wird über `Uri` aufgelöst; URL-Sanitizer entfernt Steuerzeichen U+0000–U+001F/007F und
  erlaubt nur die Allowlist plus `data:image/png|jpeg|gif|webp`; `javascript:`, `data:text/html`,
  `file:` und kaputte Schemata (`java<TAB>script:`) werden entfernt.
* Parser-Tiefe: Blöcke max. 64, Mathe-Rekursion max. 100 (Diagnose + sicherer Text-Fallback);
  Bilder max. 64 MB Datei / 10 MB Data-URI / 100 MP / 32 000 px pro Seite; Dokumente über 64 MB
  werden abgelehnt, Binärdateien (NUL in den ersten 4 KB) brauchen Bestätigung.
* Einstellungen max. 1 MB und atomare Speicherung; Tab-Drop prüft die Quell-HWND; `--export`
  verweigert `out == source` (Code 2) und vorhandene Ziele ohne `--force` (Code 3); `-Task publish`
  schreibt SHA-256 nach `artifacts/checksums.txt` (Signierung als TODO in `docs/BUILD.md`).

## Kommandozeile (Auswahl)

| Option | Bedeutung |
| --- | --- |
| `--mode render\|source\|editor`, `--theme light\|dark\|auto` | Modus / Thema |
| `--zoom 1.25\|125%\|+10%`, `--width <px>` | Zoom / Lesebreite |
| `--line <n>`, `--anchor <id>` | Sprung zu Zeile / Anker |
| `--export html\|text\|png\|pdf\|md`, `--out <file>`, `--force` | Headless-Export; ohne `--force` wird ein vorhandenes Ziel nicht überschrieben |
| `--portable`, `--no-session`, `--reset-settings` | Portabel / Sitzung / Standards |
| `--diagnostics`, `--version`, `--help` | Diagnose / Version / Hilfe |
| `--lang auto\|en\|ru\|de\|es\|zh\|hi` | Oberflächensprache (auch in Einstellungen → Sprache; `auto` = wie Windows) |

Exit-Codes: `0` Erfolg, `2` falsche Argumente/fehlende Eingabe/Ziel gleich Quelle, `3` Ziel existiert
ohne `--force`.

## Tastatur

`Ctrl+O` öffnen · `Ctrl+S` speichern · `F5` neu laden · `Shift+F5` alle Tabs neu laden ·
`Ctrl+Shift+C` Markdown kopieren · `Ctrl+Shift+H` HTML kopieren · `Ctrl+K` Befehlspalette · `Alt+←/→` Verlauf ·
`Ctrl+F` suchen · `Ctrl+W/T/Tab` Tabs · `Ctrl+±/0` Zoom · `Ctrl+Shift+M/L` Modus/Thema ·
`Ctrl+,` Einstellungen · `F1` Hilfe.

## Build

Voraussetzung ist das in `global.json` fixierte .NET 11 SDK (`rollForward: latestPatch`), PowerShell 7,
keine NuGet-Pakete (`dotnet list package` bleibt leer). `AllowUnsafeBlocks` ist entfernt; P/Invoke
nutzt `DllImport`.

```powershell
pwsh -File build/build.ps1 -Task test      # 602 Prüfungen
pwsh -File build/build.ps1 -Task publish   # mdview.exe + artifacts/checksums.txt
pwsh -File build/build.ps1 -Task checksum
```

## Weitere Sprachen

English (README.md) · [Русский](README.ru.md) · Deutsch · [Español](README.es.md) ·
[中文](README.zh.md) · [हिन्दी](README.hi.md). Wiki: englische Basis plus lokalisierte Seiten
(`Home-ru`, `Home-de`, `Home-es`, `Home-zh`, `Home-hi`). Langdokumentation: `docs/`
(`ARCHITECTURE`, `BUILD`, `CLI`, `MARKDOWN`, `TESTING`, `DESIGN`, `INSTALLER`).

## Lizenz

PolyForm Noncommercial License 1.0.0 — siehe [LICENSE](LICENSE).

## Neu in 1.10.0

* **Markdown-Objekt-Editor** — ein Doppelklick auf Link, Bild oder verschachteltes Badge in Editor oder Quelle öffnet je Teil ein eigenes Feld (Alt/Text, Bild- oder Linkadresse, Tooltip) mit Live-Vorschau über den Standard-`MarkdownRenderer`; **Datei wählen…** füllt Adressfelder, UNC- und Gerätepfade werden abgelehnt, der Dialog funktioniert in Editor und Quelle.
* **Strukturierte Inline-Objekte** — `InlineObjectParser` zerlegt Links, Bilder und verschachtelte Badges in ihre Teile (Escaping, leere Ziele und Ziele in spitzen Klammern, Titel in Anführungszeichen/Klammern, Quote-/Listen-/Fence-Container); jeder Teil hat eigene Token-Art und Palettenfarbe in hellem und dunklem Theme samt WCAG-Prüfungen.
* **Gliederungsnavigation in Editor und Quelle** — Überschriften in Containern behalten absolute Zeilennummern, die Gliederung springt in Editor, Quelle und Split-Vorschau zum Ziel, große Dokumente parsen die Gliederung im Hintergrund, und der Zurück/Vor-Verlauf der Split-Vorschau wird wiederhergestellt.
* **Auswahl- und Review-Fixes** — Text wird mit `TextFormat.Typographic` gezeichnet, sodass Glyphen im Auswahlrechteck und an der Schreibmarke bleiben; Timer, Watcher, Renderer und Abbruchquellen werden freigegeben, Hintergrundaufgaben sauber abgebrochen, Hintergrundlayouts bleiben in ihrem Tab, Vorschausynchronisierung und Math-Block-Cache sind korrigiert, normalisierter Textvergleich alloziert nicht mehr, und ein Tab nach einem Zitatpräfix funktioniert.
* 602 Prüfungen, 0 Compiler-Warnungen.
