# Compilación

Cero dependencias, sin paquetes NuGet ni binarios: `dotnet list package` debe quedar vacío.

## Herramientas

* Windows 10/11 x64, **SDK de .NET 11** fijado en `global.json` (`rollForward: latestPatch`,
  `allowPrerelease: true`; `LangVersion=preview`, C# 15).
* PowerShell 7.
* Sin `AllowUnsafeBlocks`; P/Invoke usa `DllImport` (el generador `LibraryImport` requiere unsafe).

## Tareas

```powershell
pwsh -File build/build.ps1 -Task build      # compilar
pwsh -File build/build.ps1 -Task test       # 322 comprobaciones
pwsh -File build/build.ps1 -Task publish    # mdview.exe + artifacts/checksums.txt
pwsh -File build/build.ps1 -Task checksum   # SHA-256 de los artefactos
pwsh -File build/build.ps1 -Task installer  # Inno Setup + checksums
pwsh -File build/build.ps1 -Task shots      # smoke UI (requiere escritorio)
```

## Artefactos

| Tarea | Ruta | ¿Necesita .NET? |
| --- | --- | --- |
| `build` | `src/MdViewer.App/bin/Release/net11.0-windows/mdview.dll` | sí (sin exe a propósito) |
| `publish` | `artifacts/publish/mdview.exe` (~50,2 MB) | no |
| `installer` | `artifacts/installer/MD.Viewer-x.y.z-setup.exe` | no |
| `publish`/`checksum` | `artifacts/checksums.txt` — `<sha256>  <ruta>` | — |

## Trampas del entorno

`dotnet` en PATH puede ser solo runtime (el script busca el SDK); faltar `APPDATA`/`LOCALAPPDATA` rompe
NuGet; `DOTNET_ROOT` apunta a otro runtime; PowerShell no espera procesos GUI (`Start-Process -Wait`);
`Control.DrawToBitmap` no captura controles con doble búfer — usar `PrintWindow`.

## Firma (TODO)

La firma no se ejecuta en `build.ps1`. Con `signtool.exe` y certificado en el entorno de release,
firmar `mdview.exe` e instalador usando variables de entorno (nunca secretos en el repo) y repetir
`-Task checksum`. Hasta entonces `checksums.txt` cubre binarios sin firmar.
