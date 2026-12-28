# Änderungsprotokoll

Die vollständige Historie steht in
[CHANGELOG.md](https://github.com/paulmann/MD.Viewer.Windows/blob/main/CHANGELOG.md).

## 1.11.1 — 2026-12-28

* **Dunkle Menüs**: Das Hauptmenü und die Kontextmenüs von Dokument und Editor werden mit der Palette des aktiven Designs gezeichnet (Hintergrund, Hover, Text, Pfeile, Häkchen, Trennlinien) statt mit dem hellen Systemmenü.
* **Korrekturen an den Tastenkürzeln**: **Tastenkürzel anpassen…** steht oben im Hauptmenü, die F1-Liste heißt **Tastenkürzel-Übersicht**; Tabelle und Schaltflächen des Editors folgen dem Design, deaktivierte Schaltflächen bleiben in dunklem und hellem Design lesbar, der Dialog erhält eine dunkle Titelleiste, und die Schaltfläche in den Einstellungen passt zur Beschriftung.
* **Tastenkürzel-Übersicht**: Der Dialog passt seine Höhe an den Text an, und die OK-Schaltfläche folgt dem Design.
* Tests: 608 → 611 Prüfungen.

## 1.11.0 — 2026-12-28

* **Dropdowns in den Einstellungen**: «Markdown-Kompatibilität» ist jetzt ein echtes Dropdown (vier Profile, Hover, Klick, Tastatur, Schließen außerhalb, immer nur eine Liste offen, korrigierte Hervorhebung); ein neues **Design**-Dropdown (**Windows folgen / Hell / Dunkel**) funktioniert genauso und wird mit OK angewendet.
* **Konfigurierbare Tastenkürzel**: die Liste der änderbaren Aktionen wächst von 8 auf 31; Benutzerbelegungen ersetzen die Standardkürzel, die doppelten fest codierten `ProcessCmdKey`-Handler wurden entfernt, und Menüeinträge zeigen die aktuellen Kürzel.
* **Tastenkürzel-Editor**: `KeyBindingsDialog` zeigt Aktion / Zugewiesen / Standard, Capture über **Zuweisen…**, Doppelklick, Enter oder F2, Esc bricht ab, Konflikte nennen die besitzende Aktion, Zurücksetzen einer Aktion oder aller, geänderte Belegungen werden hervorgehoben; in den Einstellungen öffnet eine Schaltfläche **Tastenkürzel…** den Editor.
* **Lokalisierung**: alle neuen Texte sind in die sechs Oberflächensprachen übersetzt (en/ru/de/es/zh/hi).
* Tests: 602 → 608 Prüfungen.

## 1.10.1 — 2026-12-28

* **csharp-code-review**: Die vollständige Prüfkette (StyleCop/Roslynator/SonarAnalyzer und `dotnet format`) wurde ausgeführt; Analyzer-Autofixes und manuelle Korrekturen beheben die Production-Funde Bug/Vulnerability/Critical/Blocker, der dritte Kontrolllauf meldet keine mehr. Verblieben sind 22 Test-Fehlalarme (deterministisches `Random`, absichtliches `GC.Collect`, `http://` in Netzwerktests) und der Backlog aus 494 Style- + 93 Reliability-Funden (vor allem S1075/SA1401/CA1859/SYSLIB1054), die bewusst nicht unterdrückt werden.
* **Zuverlässigkeit**: explizite Timeouts für alle `Regex` in den Diagramm-/LaTeX-Parsern, `InlineParser`, `FindInFiles` und `EpubExporter`; doppelter Eintrag in der MathParser-Negationstabelle, identische Zweige, Float-Sentinel-Vergleich und überflüssiges `continue` behoben; `CancellationToken` wird durch `Task.Run`, `ContinueWith`, `WriteAsync` und `FlushAsync` gereicht, asynchrones Schreiben in `WebFetch` und im Testserver.
* **Härtung und Aufräumen**: absoluter `explorer.exe`-Pfad für `RevealInExplorer` und Druckeinstellungen; wörtliches `http://` aus den deutschen/hindi Hinweisen entfernt; tote Felder, lokale Variablen und überflüssige Null-Forgiving-Operatoren entfernt; `DefinitionItem`, `CommandNames`, `PaperSizeNames`, threadsichere Sperren, Lokalisierung und Formatierung verbessert.
* Tests: 602 Prüfungen, 0 Compiler-Warnungen.

## 1.10.0 — 2026-12-26

* **Markdown-Objekt-Editor**: ein Doppelklick auf Link, Bild oder verschachteltes Badge in Editor oder Quelle öffnet je Teil ein eigenes Feld (Alt/Text, Bild- oder Linkadresse, Tooltip) mit Live-Vorschau über den Standard-`MarkdownRenderer`; **Datei wählen…** füllt Adressfelder, UNC- und Gerätepfade werden abgelehnt, der Dialog funktioniert in Editor und Quelle.
* **Strukturierte Inline-Objekte**: `InlineObjectParser` zerlegt Links, Bilder und verschachtelte Badges in ihre Teile (Escaping, leere Ziele und Ziele in spitzen Klammern, Titel in Anführungszeichen/Klammern, Quote-/Listen-/Fence-Container); jeder Teil hat eigene Token-Art und Palettenfarbe in hellem und dunklem Theme samt WCAG-Prüfungen.
* **Gliederungsnavigation in Editor und Quelle**: Überschriften in Containern behalten absolute Zeilennummern, die Gliederung springt in Editor, Quelle und Split-Vorschau zum Ziel, große Dokumente parsen die Gliederung im Hintergrund, und der Zurück/Vor-Verlauf der Split-Vorschau wird wiederhergestellt.
* **Fixes**: Text wird mit `TextFormat.Typographic` gezeichnet, sodass Glyphen im Auswahlrechteck und an der Schreibmarke bleiben; Timer, Watcher, Renderer und Abbruchquellen werden freigegeben, Hintergrundaufgaben sauber abgebrochen, Hintergrundlayouts bleiben in ihrem Tab, Vorschausynchronisierung und Math-Block-Cache sind korrigiert, normalisierter Textvergleich alloziert nicht mehr, und ein Tab nach einem Zitatpräfix funktioniert.
* Tests: 584 → 602 Prüfungen.

## 1.9.1 — 2026-12-24

* **Sicherheit (MDV-015, MDV-016)**: `HtmlToMarkdown.IsSafeUrl` entfernt Steuerzeichen vor der Schema-Prüfung (so gilt `java<TAB>script:x` als `javascript:`), lehnt Backslash-, UNC- und Misch-Slash-Ziele ab und behält relative Links, deren Doppelpunkt zu Pfad, Query oder Fragment gehört (`search?q=a:b`, `docs/page.md#sec:1`); `DocxImporter` liest `word/document.xml` mit `DtdProcessing.Prohibit`, ohne XML-Resolver und mit begrenzten Entitäts- und Dokumentzeichen. Links und Bildquellen aus eingefügtem HTML laufen jetzt durch diesen Filter (Raster-Data-URIs bleiben nur für Bilder erlaubt).
* **Druckvorschau**: Der in **Seiteneinrichtung…** gewählte Drucker wird von der Leiste übernommen und zum Drucken verwendet; nach dem Aktualisieren der Druckerliste wird der Ersatzdrucker angewendet, wenn der gewählte Drucker verschwunden ist; Treiberfehler über `InvalidPrinterException`/`Win32Exception` hinaus fängt ein gemeinsamer `IsPrinterFailure`-Filter ab; die `--print`-Hilfe lautet jetzt „open the print preview“.
* Tests: 581 → 584 Prüfungen.

## 1.9.0 — 2026-12-24

* **Druckvorschau**: `Ctrl+P`, Menü und `--print` öffnen das eigene Vorschaufenster von MD Viewer statt des Windows-11-Dialogs („This app doesn't support print preview“); Seiten zeichnet derselbe `DocumentPrinter` wie beim Drucken.
* **Druckeinstellungen**: Druckerauswahl und Aktualisieren, Druckereigenschaften, „Drucker hinzufügen…“, Seiteneinrichtung, Ausrichtung, Papierformat, Qualität, Papierquelle, Farbmodus, Duplex, Kopien, Sortierung, Seitenbereich, Druck in Datei, Seitennavigation, Zoom „Ganze Seite“/„Seitenbreite“, direkter Druck; `--print-preview-shot` nimmt das Fenster für die Entwicklung auf.
* **Behoben**: Eine Seite, die an einer Blockgrenze früh endet, zeichnet unten nicht mehr den Anfang der nächsten Seite (`PageSpan`-Schnitt); die Vorschau-Geometrie fällt auf A4 zurück, wenn der Druckertreiber beim Lesen der Seiteneigenschaften eine Ausnahme wirft.
* Tests: 575 → 581 Prüfungen.

## 1.8.0 — 2026-12-24

* **Mermaid**: nativ `sankey-beta`, `radar-beta`, `treemap-beta`, `kanban`, `packet-beta`, `requirementDiagram`, `architecture-beta`, C4 und `zenuml` mit Validierung und Tests.
* **Profile**: `full`, `commonmark`, `github`, `obsidian` (`--profile`, Aliasse `gfm`, `common-mark`, `cm`, `strict`).
* **Editor**: Slash-Befehle, HTML/CF_HTML-Einfügen als Markdown, Vervollständigung für Anker/Dateien/Emoji/TeX.
* **Dokumente**: DOCX-Export/-Import, Entwurfs-Autospeichern mit 20 Schnappschüssen, Dateisuche (`Ctrl+Shift+F`), Linkprüfung (`--check-links`), umbelegbare Tastenkürzel.
* **Qualität**: Fuzzing, Soak, 120-KB-Benchmark; 575 Prüfungen, 0 Warnungen; behoben: Überschriftennummerierung, Clipboard-Wiederholungen, Gantt-Überlauf, Pie-NaN/Infinity und Block-Spaltenlimit.

## 1.7.0 — 2026-12-24

* Leseerlebnis: Auswahl/Kontextmenü in der gerenderten Ansicht; Editor: Format-Menü, Auto-Paare, Zeilenoperationen; Formeln: Physik/Chemie/Einheiten, Gleichungsnummern, Farben, Makros; native `erDiagram`, `gitGraph`, `mindmap`, `timeline`, `quadrantChart`, `xychart`, `block`; DOT/D2/PlantUML-Adapter; sicheres HTML-Subset; Eingabeformate CSV/TSV, ipynb, RST, AsciiDoc, LaTeX, Rmd/qmd; Export EPUB 3/PDF/SVG; 460 Prüfungen.

## 1.6.3 — 2026-12-23

* **Fixes aus dem Sicherheitsreview (MDV-001…009)**: UNC-Links werden vor jeder SMB-Anfrage geprüft
  (lokale Dokumente lehnen sie ab, SMB-Dokumente bleiben auf ihrer Freigabe, Bestätigung vor
  `File.Exists`); ShellExecute nutzt eine Bild/PDF-Allowlist; Weiterleitungen und Bilder binden die
  geprüfte DNS-Adresse (kein Rebinding), der Resolver-Cache hat TTL und schlägt geschlossen fehl; der
  Bild-Cache ist ein begrenzter LRU mit Skalierung und SHA-256-Data-URI-Schlüsseln; nur
  PNG/JPEG/GIF/WebP-Signaturen erreichen GDI+; Headless-Exporte brauchen `--allow-remote-images`;
  Tab-Drops brauchen ein lebendes eigenes HWND; Remote-Bilder haben 10 s Budget pro Layout;
  Neuladen hält das 64-MB-Limit ein. 322 → 339 Prüfungen.

## 1.6.2 — 2026-12-23

* **Zustimmung für externe Bilder**: externe http/https-Bilder sind standardmäßig blockiert; nutzt
  das geöffnete Dokument solche Bilder, erscheint eine Leiste mit **Externe Bilder erlauben** für
  dieses Dokument/Tab und ordnet die Seite neu an. Befehl in der Palette, sechs Sprachen,
  `DocumentImages`-AST-Erkennung, Headless-Export und Druck laden Bilder weiterhin. 319 → 322 Prüfungen.

## 1.6.1 — 2026-12-23

* **Sicherheit der Quellschicht**: URLs mit Zugangsdaten, leerem Host oder über 8 192 Zeichen werden
  abgelehnt; Weiterleitungen werden pro Schritt geprüft (nur http/https mit Host, max. 5, kein
  https → http, kein public → private); entfernte Bilder auf Loopback-/privaten/Link-Local-Hosts
  sind gesperrt, außer das Dokument liegt auf demselben Host; https-Dokumente laden keine
  http-Bilder; SMB-Bilder bleiben auf der Freigabe des Dokuments; 24 Remote-Anfragen pro Layout und
  8 s Timeout; HTML-Export entfernt UNC- und protokollrelative URLs; Dateinamen aus URLs werden
  bereinigt. 305 → 319 Prüfungen (`source security`).

## 1.6.0 — 2026-12-23

* **URL- und SMB-Quellen**: http/https-URLs (`Datei → URL öffnen…`, `Ctrl+L`, CLI, Drag-and-drop,
  Zuletzt, Sitzung) und `\\server\share\…`-Pfade; relative Bilder/Links lösen sich gegen URL/Freigabe
  auf, entfernte Bilder mit 64 MB / 100 MP / 32 000 px, `--export` akzeptiert URLs, URL-Dokumente
  speichern über „Speichern unter“. HTTP-`Content-Type charset` wird beachtet; Geräte-Namespaces
  bleiben gesperrt; lokale Dokumente lösen kein SMB über ein absolutes UNC-Bild aus.
* **Menüplatzierung**: die `…`-Dateimenü-Schaltfläche ist die erste Schaltfläche links oben;
  Untermenüs bleiben auf ihrem Monitor (`--menu-dump` meldet Untermenüs); 305 Prüfungen.

## 1.5.0 — 2026-12-23

* **Oberfläche und Installer**: der Werkzeugleisten-Titel überlappt nicht mehr die Kopierknöpfe; die Sprachauswahl ist eine Dropdown-Liste; About/Einstellungen/FindBar-Texte passen in alle sechs Sprachen; der Installer ist für alle sechs Oberflächensprachen lokalisiert.
* **Kopieren**: als Markdown (`Ctrl+Shift+C`), als HTML (`Ctrl+Shift+H`) in echtem `CF_HTML`
  (`Version:0.9`, UTF-8-Byte-Offsets, Marker) + `UnicodeText`, HTML-Fragment (nur Body).
* **Kodierungen**: BOM (UTF-8/UTF-16LE/BE), striktes UTF-8, Windows-1251; Datei → Kodierung;
  Statusleiste zeigt echte Kodierung; Speichern erhält Kodierung und BOM.
* **Navigation/Werkzeuge**: Zuletzt verwendet (10), Verlauf (`Alt+←/→`, Tiefe 100), Statistik,
  externer Editor mit konfigurierbarem Befehl, Pfad/Name kopieren, alle Tabs neu laden (`Shift+F5`),
  portabler Modus (`--portable` / `mdview.portable`).
* **Sicherheit (VULN-01…08, HARD-01/02)**: Link-Bestätigung und kein Executable-Start, `file:` per
  `Uri`, UNC-Block, URL-Sanitizer mit Steuerzeichenbereinigung, Rekursionslimits 64/100, Bildlimits
  64 MB/10 MB/100 MP/32 000 px, atomare Einstellungen mit 1-MB-Limit, HWND-Prüfung beim Tab-Drop,
  CLI-`--force`, 64-MB-Dateilimit und Binärbestätigung, `DllImport` ohne `AllowUnsafeBlocks`,
  `latestPatch`, `artifacts/checksums.txt`.
* **Doku**: docs, beide READMEs und englische Wiki aktualisiert; lokalisierte READMEs und Wiki-Sätze
  (`-ru`, `-de`, `-es`, `-zh`, `-hi`) ergänzt.
* **PDF und Befehlspalette**: direkter PDF-1.4-Export („Datei → Export → PDF…“, `--export pdf`) über
  die Layout-Engine; Befehlspalette (`Ctrl+K`) für Befehle, Überschriften und zuletzt verwendete
  Dateien; sechs Oberflächensprachen (Einstellungen → Sprache, `--lang`).
* **Formeln**: KaTeX/MathJax-Vokabular (~210 Symbole), `math coverage`; 221 → 282 Prüfungen.

## 1.4.1 — 2026-11-24

* Fix: File-Menü konnte auf einem anderen Monitor öffnen; Tab-Dragging, `--position`, `--menu-dump`.

## 1.4.0 — 2026-11-24

* Fix: Tabellentext lief über den Rand; Formeln, 100/75/50-%-Breite, Einstellungsdialog, mehrere
  Dateien auf der Kommandozeile.
