# Tabs und Bildschirme

## Tabs

Jedes Dokument lebt in einem Tab. `Ctrl+Tab` wechselt, `Ctrl+W` schließt, Mittelklick schließt den
Tab unter dem Zeiger. **Datei → Alle Tabs neu laden** (`Shift+F5`) liest alle dateigebundenen Tabs neu.

## Tab ziehen

| Ziel | Ergebnis |
| --- | --- |
| anderer Monitor / Desktop | eigenes Fenster **genau am Ablagepunkt** |
| anderes MD-Viewer-Fenster | wird **Tab dieses Fensters** |
| zurück aufs eigene Fenster | nichts passiert |
| mit ungespeicherten Änderungen | zuerst speichern; schlägt es fehl, bleibt der Tab |

**Sicherheit:** Der Empfänger prüft, ob das Quell-HWND aus der Payload zum aktuellen Prozess gehört
(`WindowIdentity.IsOwnWindow`); fremde/ungültige Handles werden mit `None` abgelehnt, Nicht-Dateien
ignoriert. Ungespeicherte Dokumente lassen sich nicht ziehen.

## Lesebreite und Monitore

Die Schaltfläche neben der Lupe schaltet **100 % → 75 % → 50 %** der freien Fläche um (100 % nach der
Gliederung gemessen); `--width <px>` pinnt eine Breite für die Sitzung. Menüs öffnen auf dem Monitor
des Fensters (File-Menü in Bildschirmkoordinaten geprüft); gespeicherte Fensterpositionen werden gegen
den virtuellen Desktop validiert.
