# Erste Schritte

## Installation

`MD.Viewer-1.10.0-setup.exe` installiert nach `C:\Program Files\Deynekin\MD.Viewer`, legt Eintrag in
„Installierte Apps“, Verknüpfungen und `.md`-Zuordnung an (Details: `docs/INSTALLER.md`).
**Portabel:** `mdview.exe` beliebig ablegen — die .NET-Runtime ist eingebettet. `--portable` oder die
Markerdatei `mdview.portable` neben der EXE hält `settings.json` dort.

## Modi

Gerendert (`Ctrl+R`), Quelle (`Ctrl+U`, schreibgeschützt), Editor (`Ctrl+E`); `Ctrl+Shift+M` wechselt,
`Ctrl+Shift+P` zeigt die Live-Vorschau. Ohne Argumente wird die Sitzung (bis 8 Tabs) wiederhergestellt,
`--no-session` startet leer.

## Neue Funktionen

* **Bearbeiten → Als Markdown kopieren** (`Ctrl+Shift+C`), **Als HTML kopieren** (`Ctrl+Shift+H`) als
  echtes `CF_HTML` (Byte-Offsets, Fragment-Marker) plus `UnicodeText`, **HTML-Fragment kopieren**.
* **Datei → Kodierung → Neu laden als…** (UTF-8/UTF-16/Windows-1251); Statusleiste zeigt die echte
  Kodierung; Speichern erhält Kodierung und BOM.
* **Datei → Zuletzt verwendet** (10), **Ansicht → Zurück/Vorwärts** (`Alt+←/→`), **Ansicht →
  Statistik**, **Im externen Editor öffnen** (konfigurierbar), Pfad/Name kopieren, **Alle Tabs neu
  laden** (`Shift+F5`).

## Sicherheit

Ausführbare Dateien werden nie gestartet (nur im Explorer anzeigen); andere lokale Dateien und Pfade
außerhalb des Dokumentordners fragen nach (Standard Nein); UNC/SMB-Pfade und http/https-URLs lassen sich öffnen; Dateien
über 64 MB werden abgelehnt, Binärdateien brauchen Bestätigung. Siehe
[Fehlerbehebung](Troubleshooting-de) und [Kommandozeile](Command-Line-de).

## Tastatur

`Ctrl+O` öffnen · `Ctrl+S` speichern · `F5`/`Shift+F5` neu laden · `Ctrl+Shift+C/H` Markdown/HTML
kopieren · `Alt+←/→` Verlauf · `Ctrl+F` suchen · `Ctrl+W/T/Tab` Tabs · `Ctrl+±/0` Zoom ·
`Ctrl+Shift+M/L` Modus/Design · `Ctrl+,` Einstellungen · `F1` Hilfe.

## Einstellungen

`%APPDATA%\MD.Viewer\settings.json` (oder neben der EXE im portablen Modus); atomare Speicherung,
Dateien über 1 MB werden ignoriert.

## Neu in 1.10.0

* **Markdown-Objekt-Editor** — ein Doppelklick auf Link, Bild oder verschachteltes Badge in Editor oder Quelle öffnet je Teil ein eigenes Feld (Alt/Text, Bild- oder Linkadresse, Tooltip) mit Live-Vorschau über den Standard-`MarkdownRenderer`; **Datei wählen…** füllt Adressfelder, UNC- und Gerätepfade werden abgelehnt, der Dialog funktioniert in Editor und Quelle.
* **Strukturierte Inline-Objekte** — `InlineObjectParser` zerlegt Links, Bilder und verschachtelte Badges in ihre Teile (Escaping, leere Ziele und Ziele in spitzen Klammern, Titel in Anführungszeichen/Klammern, Quote-/Listen-/Fence-Container); jeder Teil hat eigene Token-Art und Palettenfarbe in hellem und dunklem Theme samt WCAG-Prüfungen.
* **Gliederungsnavigation in Editor und Quelle** — Überschriften in Containern behalten absolute Zeilennummern, die Gliederung springt in Editor, Quelle und Split-Vorschau zum Ziel, große Dokumente parsen die Gliederung im Hintergrund, und der Zurück/Vor-Verlauf der Split-Vorschau wird wiederhergestellt.
* **Auswahl- und Review-Fixes** — Text wird mit `TextFormat.Typographic` gezeichnet, sodass Glyphen im Auswahlrechteck und an der Schreibmarke bleiben; Timer, Watcher, Renderer und Abbruchquellen werden freigegeben, Hintergrundaufgaben sauber abgebrochen, Hintergrundlayouts bleiben in ihrem Tab, Vorschausynchronisierung und Math-Block-Cache sind korrigiert, normalisierter Textvergleich alloziert nicht mehr, und ein Tab nach einem Zitatpräfix funktioniert.
* **Prüfungen** — 584 → 602.
