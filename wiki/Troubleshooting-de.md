# Fehlerbehebung

## „You must install or update .NET to run this application“

Das ist eine **Entwicklungs-Build**: `dotnet build` erzeugt `mdview.dll` ohne EXE. Die einzige
`mdview.exe` im Baum ist `artifacts/publish/mdview.exe` (und die Release-Datei); die Runtime steckt
darin, eine .NET-Installation ist nicht nötig.

## Link öffnet nicht oder fragt nach Bestätigung

Direkt öffnen nur `http`/`https`/`mailto`/`ftp` und lokale `.md`/`.mdown`/`.txt` im Dokumentordner.
Andere lokale Dateien und Pfade außerhalb des Ordners fragen nach (Standard **Nein**). Executables
(`.exe`, `.bat`, `.hta`, `.msi`, `.lnk` und die Audit-Liste) werden **nie gestartet** — angeboten wird
nur „Im Explorer anzeigen“ (`explorer.exe /select` über `ArgumentList`).

SMB/UNC-Pfade (`\\server\share\…`, `file://server/...`) und http/https-URLs öffnen auf Anfrage:
„Datei → URL öffnen…“ (`Ctrl+L`), CLI oder Datei/URL ins Fenster ziehen. Relative Bilder/Links in
SMB-/URL-Dokumenten lösen sich gegen dieses Dokument auf; ein lokales Dokument öffnet weiterhin kein
absolutes UNC-Bild. Geräte-Namespaces (`\\.\`, `\\?\`) sind gesperrt. Links auf
`png/jpg/jpeg/gif/webp/pdf` im Ordner öffnen über die Systemzuordnung. HTML-Export entfernt
Steuerzeichen sowie `javascript:`, `data:text/html`, `file:` und kaputte `java<TAB>script:`.

## Datei zu groß oder binär

`FileGuard` lehnt Dokumente über **64 MB** ab; NUL in den ersten 4 KB fragt „Trotzdem öffnen?“ (Standard
Nein). Bilder: max. 64 MB Datei / 10 MB Data-URI / 100 MP / 32 000 px pro Seite.

## Dokument hängt oder Formel überläuft

Blocktiefe max. 64 (`MaxBlockDepth`) mit Info-Diagnose `Block nesting limit reached`; TeX-Rekursion max.
100 (`MaxMathDepth`). Überschuss wird Text bzw. leere Formelzeile.

## Formel erscheint als Quelltext

Unbekannter Befehl/Umgebung — siehe [Formeln](Formulas-de); eine Formel bricht die Seite nie.

## Wo sind die Einstellungen?

`%APPDATA%\MD.Viewer\settings.json`; mit `--portable` oder Marker `mdview.portable` neben der EXE.
Atomare Speicherung, Dateien > 1 MB werden ignoriert, `--reset-settings` setzt zurück; `--diagnostics`
zeigt Ordner und Quelle (`roaming`/`portable`/`override`). Diagnose enthält keinen Dokumenttext.

## Falscher Modus oder falsche Kodierung

Dateien öffnen immer gerendert; **Ansicht → Letzten Modus merken** aktiviert den alten Zustand.
Kodierung: BOM → striktes UTF-8 → Windows-1251; **Datei → Kodierung → Neu laden als…** erzwingt sie;
Speichern behält Kodierung/BOM.

## Screenshots leer

`Control.DrawToBitmap` funktioniert bei Double-Buffering nicht — `--screenshot` (`PrintWindow`) oder
`-Task shots` nutzen; vorhandene Dateien brauchen `--force`.

## Diagnose

```powershell
mdview.exe --version
mdview.exe --diagnostics
mdview.exe --ui-dump
```

## Hinweise 1.9.1

* **Eingefügte HTML-Links** — Ziele mit Steuerzeichen oder Backslash-Schemata (`java<TAB>script:x`, `java\script:x`), UNC-Ziele und Laufwerkpfade werden nicht als Linkziel übernommen; relative Links mit Doppelpunkt in Query oder Fragment werden weiter umgewandelt. Der DOCX-Import lehnt jede DTD-/Entitätsdeklaration ab.
* **Druckvorschau** — Ein Druckerwechsel in **Seiteneinrichtung…** aktualisiert die Leiste und an diesen Drucker geht der Auftrag; ein entferntes Gerät wird durch das Gerät an derselben Position ersetzt; Treiberfehler zeigen eine Meldung, statt den Dialog zu schließen.

## Hinweise 1.9.0

* **„This app doesn't support print preview“** — `Ctrl+P`, **Datei → Drucken…** und `--print` öffnen jetzt das eigene Vorschaufenster von MD Viewer; der Systemdialog von Windows 11 wird nicht mehr verwendet. Einstellungen im Vorschaufenster wählen und **Drucken** (oder `Enter`) drücken; `Esc` schließt es.
* Zeilen für Qualität, Papierquelle und Duplex erscheinen nur, wenn der Treiber des gewählten Druckers diese Fähigkeiten meldet. Seiteneinrichtung und Druckereigenschaften öffnen die Dialoge des Treibers; Druck in Datei schreibt die Treiberausgabe des gewählten Druckers.

## Hinweise 1.8.0

* Unbekannter `--profile`-Wert — die Kommandozeile lehnt ihn ab (`unknown profile`); in den Einstellungen gilt `full`.
* Beim Öffnen wurde ein Entwurf wiederhergestellt — ein Autosave-Schnappschuss ist neuer als die Datei; speichern oder Entwurf verwerfen.
* `--check-links` arbeitet offline nur für lokale Dateien; es meldet unsichere Schemata, UNC-/Gerätepfade und fehlende Anker, ohne etwas zu öffnen.
* Der DOCX-Import lehnt Pakete über 512 Einträge oder 32 MB entpackt sowie jeden Pfad-Traversal ab.
