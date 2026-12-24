# Erste Schritte

## Installation

`MD.Viewer-1.6.3-setup.exe` installiert nach `C:\Program Files\Deynekin\MD.Viewer`, legt Eintrag in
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

## Neu in 1.8.0

* **Markdown-Profil** — Einstellungen → Markdown-Profil oder `--profile full|commonmark|github|obsidian`.
* **Slash-Menü** — `/` am Zeilenanfang oder nach einem Leerzeichen im Editor tippen; mit Pfeiltasten wählen, Enter fügt ein.
* **HTML einfügen** — kopierter Rich-Text wird mit `Ctrl+V` im Editor in Markdown umgewandelt, nur sichere URLs bleiben.
* **DOCX** — `mdview notes.md --export docx`; der Importeur prüft ZIP-Limits und lehnt Müllpakete ab.
* **Autospeichern und Tasten** — Entwürfe werden alle 15 s gespeichert und beim Öffnen wiederhergestellt; **Einstellungen → Tastenkürzel** belegt Befehle mit Konfliktprüfung neu.
* **Dateisuche und Links** — `Ctrl+Shift+F` durchsucht einen Ordner; `--check-links notes.md` meldet Anker, lokale Dateien und unsichere Ziele.
