# Kommandozeile

```text
mdview [file.md | http(s)://… | \\server\share\file.md] [more…] [options]
```

Mehrere Quellen (lokale Dateien, SMB/UNC-Pfade, http/https-URLs) öffnen als Tabs; `Ctrl+L` öffnet
eine URL im Fenster. Exit-Codes: `0` Erfolg, `2` falsche Argumente/fehlende Eingabe/Ziel gleich Quelle,
`3` Ziel existiert ohne `--force`.

## Darstellung und Navigation

| Schalter | Bedeutung |
| --- | --- |
| `--mode <render\|source\|editor>` | Startmodus (`raw`, `text`, `preview` akzeptiert) |
| `--theme <light\|dark\|auto>` | Farbthema |
| `--zoom <1.25\|125%\|+10%>` | Zoom; nicht-finite Werte abgelehnt |
| `--width <px>` | Lesebreite 380…2400 |
| `--serif` / `--sans`, `--numbering` / `--no-numbering` | Schrift / Überschriftennummerierung |
| `--toc` / `--no-toc`, `--line-numbers`, `--wrap` | Gliederung, Zeilennummern, Code-Umbruch |
| `--maximized`, `--fullscreen`, `--position <x,y>` | Fenster |
| `--line <n>`, `--anchor <id>` | zu Zeile/Anker springen |

## Ausgabe

| Schalter | Bedeutung |
| --- | --- |
| `--export <html\|text\|png\|pdf\|md>` | Export ohne Fenster (`pdf` schreibt PDF 1.4 über die Layout-Engine) |
| `--out <file>` | Zielpfad |
| `--force` | vorhandenes Ziel überschreiben (Export, Screenshots, Dialog-/Icon-Captures) |
| `--print` | Druckvorschau |

`--export` verweigert `out == source` (Code 2) und vorhandene Ziele ohne `--force` (Code 3). Kodierung:
BOM (UTF-8/UTF-16), striktes UTF-8, dann Windows-1251. Gleicher Parser/Exporter, URL-Sanitizer und
kein Raw-HTML-Ausführen.

## Sonstiges

| Schalter | Bedeutung |
| --- | --- |
| `--watch` / `--no-watch` | bei Dateiänderung neu laden |
| `--lang <auto\|en\|ru\|de\|es\|zh\|hi>` | Oberflächensprache (`auto` = wie Windows; auch in Einstellungen → Sprache) |
| `--no-session`, `--reset-settings` | Sitzung ignorieren / Standards |
| `--portable` | `settings.json` neben der EXE (`mdview.portable` aktiviert automatisch) |
| `--diagnostics` | Version, Runtime, Schriften, DPI, Theme, Einstellungsordner und Quelle (`roaming`/`portable`/`override`) |
| `--version`, `--help` | Version / Hilfe |

Aliase: `-m/--view`, `-l`, `-a`, `--outline`/`--sidebar`, `--max`, `-v`, `-h/-?`.

Entwicklung: `--screenshot <file>` / `--screenshot-delay <ms>`, `--ui-dump`, `--menu-dump`,
`--theme-clicks <n>`, `--width-clicks <n>` (≤1000), `--scroll <px>`, `--prefs-shot <file>`,
`--about-shot <file>`, `--print-preview-shot <file>`, `--save-icon <file>`; vorhandene Dateien brauchen `--force`.

## Neu in 1.8.0

| Schalter | Bedeutung |
| --- | --- |
| `--profile <full\|commonmark\|github\|obsidian>` | Markdown-Kompatibilitätsprofil (Aliasse `gfm`, `common-mark`, `cm`, `strict` erlaubt) |
| `--check-links` | Offline-Linkbericht für eine lokale Markdown-Datei; Exit-Code `0` ok, `1` defekte Links, `2` Argument-/Lesefehler |
| `--export docx` | Minimaler OOXML-DOCX-Export |

## Neu in 1.9.0

| Schalter | Bedeutung |
| --- | --- |
| `--print` | eingebaute Druckvorschau öffnen |
| `--print-preview-shot <file>` | Entwicklung: Druckvorschaufenster aufnehmen und beenden |
