# Build

Keine Abhängigkeiten, keine NuGet-Pakete, keine Binärdateien: `dotnet list package` bleibt leer.

## Toolchain

* Windows 10/11 x64, **.NET 11 SDK** aus `global.json` (`rollForward: latestPatch`,
  `allowPrerelease: true`; `LangVersion=preview`, C# 15).
* PowerShell 7.
* Kein `AllowUnsafeBlocks`; P/Invoke nutzt `DllImport` (der `LibraryImport`-Generator bräuchte unsafe).

## Aufgaben

```powershell
pwsh -File build/build.ps1 -Task build      # kompilieren
pwsh -File build/build.ps1 -Task test       # 339 Prüfungen
pwsh -File build/build.ps1 -Task publish    # mdview.exe + artifacts/checksums.txt
pwsh -File build/build.ps1 -Task checksum   # SHA-256 der Artefakte
pwsh -File build/build.ps1 -Task installer  # Inno Setup + Checksums
pwsh -File build/build.ps1 -Task shots      # UI-Smoke (Desktop nötig)
```

## Artefakte

| Task | Pfad | Braucht .NET |
| --- | --- | --- |
| `build` | `src/MdViewer.App/bin/Release/net11.0-windows/mdview.dll` | ja (absichtlich keine EXE) |
| `publish` | `artifacts/publish/mdview.exe` (~50,2 MB) | nein |
| `installer` | `artifacts/installer/MD.Viewer-x.y.z-setup.exe` | nein |
| `publish`/`checksum` | `artifacts/checksums.txt` — `<sha256>  <Pfad>` | — |

## Umgebungsfallen

`dotnet` im PATH kann nur Runtime sein (Skript findet SDK); fehlende `APPDATA`/`LOCALAPPDATA` brechen
NuGet; `DOTNET_ROOT` zeigt auf die falsche Runtime; PowerShell wartet nicht auf GUI-Prozesse
(`Start-Process -Wait`); `Control.DrawToBitmap` scheitert bei Double-Buffering — nutze `PrintWindow`.

## Signierung (TODO)

Die Signierung erfolgt nicht in `build.ps1`. Mit `signtool.exe` und Zertifikat in der Release-Umgebung
`mdview.exe` und Installer über Umgebungsvariablen signieren (keine Secrets committen) und
`-Task checksum` wiederholen. Bis dahin deckt `checksums.txt` unsignierte Dateien ab.
