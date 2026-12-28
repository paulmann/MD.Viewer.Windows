# Erste Schritte

## Installation

`MD.Viewer-1.11.0-setup.exe` installiert nach `C:\Program Files\Deynekin\MD.Viewer`, legt Eintrag in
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

## Neu in 1.11.0

* **Dropdowns in den Einstellungen** — «Markdown-Kompatibilität» ist jetzt ein echtes Dropdown (vier Profile, Hover, Klick, Tastatur, Schließen außerhalb, immer nur eine Liste offen, korrigierte Hervorhebung); ein neues **Design**-Dropdown (**Windows folgen / Hell / Dunkel**) funktioniert genauso und wird mit OK angewendet.
* **Konfigurierbare Tastenkürzel** — die Liste der änderbaren Aktionen wächst von 8 auf 31; Benutzerbelegungen ersetzen die Standardkürzel, die doppelten fest codierten `ProcessCmdKey`-Handler wurden entfernt, und Menüeinträge zeigen die aktuellen Kürzel.
* **Tastenkürzel-Editor** — `KeyBindingsDialog` zeigt Aktion / Zugewiesen / Standard, Capture über **Zuweisen…**, Doppelklick, Enter oder F2, Esc bricht ab, Konflikte nennen die besitzende Aktion, Zurücksetzen einer Aktion oder aller, geänderte Belegungen werden hervorgehoben; in den Einstellungen öffnet eine Schaltfläche **Tastenkürzel…** den Editor.
* **Lokalisierung** — alle neuen Texte sind in die sechs Oberflächensprachen übersetzt (en/ru/de/es/zh/hi).
* **Prüfungen** — 602 → 608.
