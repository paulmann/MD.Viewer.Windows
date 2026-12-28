# Erste Schritte

## Installation

`MD.Viewer-1.10.1-setup.exe` installiert nach `C:\Program Files\Deynekin\MD.Viewer`, legt Eintrag in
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

## Neu in 1.10.1

* **csharp-code-review** — Die vollständige Prüfkette (StyleCop/Roslynator/SonarAnalyzer und `dotnet format`) wurde ausgeführt; Analyzer-Autofixes und manuelle Korrekturen beheben die Production-Funde Bug/Vulnerability/Critical/Blocker, der dritte Kontrolllauf meldet keine mehr.
* **Zuverlässigkeit** — explizite Timeouts für alle `Regex` in den Diagramm-/LaTeX-Parsern, `InlineParser`, `FindInFiles` und `EpubExporter`; doppelter Eintrag in der MathParser-Negationstabelle, identische Zweige, Float-Sentinel-Vergleich und überflüssiges `continue` behoben; `CancellationToken` wird durch `Task.Run`, `ContinueWith`, `WriteAsync` und `FlushAsync` gereicht, asynchrones Schreiben in `WebFetch` und im Testserver.
* **Härtung und Aufräumen** — `RevealInExplorer` und Druckeinstellungen nutzen den absoluten `explorer.exe`-Pfad; wörtliches `http://` aus den deutschen/hindi Hinweisen entfernt; tote Felder, lokale Variablen und überflüssige Null-Forgiving-Operatoren entfernt; `DefinitionItem`, `CommandNames`, `PaperSizeNames`, threadsichere Sperren, Lokalisierung und Formatierung verbessert.
* **Prüfungen** — 602.
