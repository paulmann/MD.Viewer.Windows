# MD Viewer für Windows

Nativer Markdown-Reader und -Editor für Windows 10/11: eigener CommonMark/GFM-Parser, eigenes Layout,
GDI+-Rendering. **Keine Browser-Engine, keine .NET-Installation, kein CDN, keine Telemetrie** — eine
eigenständige `mdview.exe`.

📥 **[Neueste Version herunterladen](https://github.com/paulmann/MD.Viewer.Windows/releases/latest)** —
Installer 35,5 MB · portable EXE 50.4 MB

| | |
| --- | --- |
| **Modi** | Gerendert (`Ctrl+R`) · Quelle (`Ctrl+U`) · Editor (`Ctrl+E`; `Ctrl+Shift+P` Live-Vorschau) |
| **Kopieren** | Markdown (`Ctrl+Shift+C`), HTML/`CF_HTML` (`Ctrl+Shift+H`), HTML-Fragment (nur Body); Export als HTML, Text, PNG, direktes PDF; Befehlspalette (`Ctrl+K`) |
| **Kodierungen** | BOM (UTF-8/UTF-16LE/BE), striktes UTF-8, Windows-1251; Datei → Kodierung; Speichern erhält Kodierung/BOM |
| **Navigation** | Zuletzt verwendet (10), Verlauf `Alt+←/→`, alle Tabs neu laden (`Shift+F5`), Gliederung, Suche |
| **Werkzeuge** | Dokumentstatistik, externer Editor, Pfad/Name kopieren, portabler Modus (`--portable` / `mdview.portable`) |
| **Sprachen** | Englisch, Russisch, Deutsch, Spanisch, Chinesisch, Hindi (Einstellungen → Sprache, `--lang`) |
| **Formeln/Diagramme** | KaTeX/MathJax (~210 Symbole), Mermaid: flowchart, sequence, pie, class, state, gantt, journey |
| **Sicherheit** | Link-Bestätigung, kein Start von Executables, Geräte-Namespaces gesperrt, SMB/URL auf Anfrage, URL-Sanitizer, Parser-/Bild-/Dateilimits, atomare Speicherung, `--force` |
| **Netzwerk** | Nur auf Anfrage: http/https-URLs (`Ctrl+L`, CLI, Drop) und SMB-Pfade mit relativen Bildern/Links; lokale Dokumente lösen kein SMB aus |

## Wiki-Seiten

* [Erste Schritte](Getting-Started-de) · [Tabs und Bildschirme](Tabs-and-Screens-de) ·
  [Formeln](Formulas-de) · [Markdown-Unterstützung](Markdown-Support-de) ·
  [Kommandozeile](Command-Line-de) · [Build](Building-de) ·
  [Fehlerbehebung](Troubleshooting-de) · [Änderungsprotokoll](Changelog-de).

## Weitere Sprachen

[English](Home) · [Русский](Home-ru) · Deutsch · [Español](Home-es) · [中文](Home-zh) ·
[हिन्दी](Home-hi). READMEs: [English](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.md),
[Русский](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.ru.md),
[Deutsch](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.de.md),
[Español](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.es.md),
[中文](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.zh.md),
[हिन्दी](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.hi.md).

## Lizenz

PolyForm Noncommercial 1.0.0 — siehe [LICENSE](https://github.com/paulmann/MD.Viewer.Windows/blob/main/LICENSE).

## Neu in 1.11.1

* **Dunkle Menüs** — das Hauptmenü und die Kontextmenüs von Dokument und Editor werden mit der Palette des aktiven Designs gezeichnet (Hintergrund, Hover, Text, Pfeile, Häkchen, Trennlinien) statt mit dem hellen Systemmenü.
* **Korrekturen an den Tastenkürzeln** — **Tastenkürzel anpassen…** steht oben im Hauptmenü, die F1-Liste heißt **Tastenkürzel-Übersicht**; Tabelle und Schaltflächen des Editors folgen dem Design, deaktivierte Schaltflächen bleiben in dunklem und hellem Design lesbar, der Dialog erhält eine dunkle Titelleiste, und die Schaltfläche in den Einstellungen passt zur Beschriftung.
* **Tastenkürzel-Übersicht** — der Dialog passt seine Höhe an den Text an, und die OK-Schaltfläche folgt dem Design.
* 611 Prüfungen, 0 Compiler-Warnungen.
