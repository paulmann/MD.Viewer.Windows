# MD Viewer para Windows

Un lector y editor nativo de Markdown para Windows 10/11: parser CommonMark/GFM propio, motor de
maquetación propio y pintado con GDI+. **Sin motor de navegador, sin instalación de .NET, sin CDN,
sin telemetría**: un único `mdview.exe` autocontenido.

📥 **[Descargar la última versión](https://github.com/paulmann/MD.Viewer.Windows/releases/latest)** —
instalador 35,2 MB · exe portátil 50.4 MB

## Funciones

* **Modos**: Renderizado (`Ctrl+R`), Fuente (`Ctrl+U`, solo lectura, con resaltado) y Editor
  (`Ctrl+E`; `Ctrl+Shift+P` muestra una vista previa en vivo).
* **Copiar**: «Copiar como Markdown» (`Ctrl+Shift+C`), «Copiar como HTML» (`Ctrl+Shift+H`) con
  `CF_HTML` real (`Version:0.9`, desplazamientos UTF-8, marcadores de fragmento) y `UnicodeText`, y
  «Copiar fragmento HTML» solo del cuerpo. Exportación a HTML autónomo, texto, PNG, PDF directo
  (escritor mínimo propio, sin diálogo de impresión) e impresión; **paleta de comandos** (`Ctrl+K`)
  para comandos, títulos y archivos recientes.
* **Idiomas**: inglés, ruso, alemán, español, chino e hindi en Ajustes → Idioma o `--lang`
  (`auto` sigue Windows).
* **Codificaciones**: detección por BOM (UTF-8/UTF-16LE/BE), UTF-8 estricto y Windows-1251;
  **Archivo → Codificación → Reabrir como…**; la barra de estado muestra la codificación real y
  guardar conserva codificación y BOM.
* **Navegación y herramientas**: archivos recientes (10), historial atrás/adelante (`Alt+←/→`),
  recargar todas las pestañas (`Shift+F5`), estadísticas del documento (palabras, caracteres, líneas,
  títulos, bloques de código, imágenes, tiempo de lectura), abrir en editor externo (comando
  configurable), copiar ruta/nombre y modo portátil (`--portable` o marcador `mdview.portable`).
* **Fórmulas y diagramas**: vocabulario KaTeX/MathJax (~210 símbolos y todo el conjunto de
  construcciones) con maquetación TeX propia; Mermaid nativo (flowchart, secuencia, pie, clase,
  estado, gantt, journey).
* **Red bajo demanda**: las URL HTTP(S) y rutas SMB (`\\server\share\…`) se abren solo de forma
  explícita, con sus imágenes y enlaces relativos; un documento local no activa SMB.

## Seguridad

* Enlaces del documento: solo `http/https/mailto/ftp` y archivos locales `.md/.mdown/.txt` dentro de
  la carpeta del documento se abren directamente; otros archivos locales y rutas fuera de la carpeta
  piden confirmación (por defecto No). Los ejecutables (`.exe`, `.bat`, `.hta`, `.msi`, `.lnk`, …)
  **nunca se ejecutan**: solo se ofrece mostrarlos en el Explorador. Las rutas SMB/UNC
  (`\\server\share\…`, `file://server/...`) se pueden abrir; los espacios de dispositivo (`\\.\`,
  `\\?\`) siguen bloqueados y un documento local no abre SMB por una imagen UNC absoluta.
* `file:` se resuelve con `Uri`; el saneador de URL elimina caracteres de control U+0000–U+001F/007F
  y permite solo la lista blanca más `data:image/png|jpeg|gif|webp`; `javascript:`,
  `data:text/html`, `file:` y esquemas malformados (`java<TAB>script:`) se vacían.
* Límites: anidamiento de bloques 64, recursión TeX 100 (diagnóstico + texto seguro); imágenes
  64 MB archivo / 10 MB data URI / 100 MP / 32 000 px por lado; documentos > 64 MB rechazados;
  archivos binarios (NUL en los primeros 4 KB) requieren confirmación.
* Ajustes con límite de 1 MB y escritura atómica; arrastre de pestañas verifica el HWND de origen;
  `--export` rechaza `out == source` (código 2) y destinos existentes sin `--force` (código 3);
  `-Task publish` escribe SHA-256 en `artifacts/checksums.txt` (firma como TODO en `docs/BUILD.md`).

## Línea de comandos (selección)

| Opción | Significado |
| --- | --- |
| `--mode render\|source\|editor`, `--theme light\|dark\|auto` | Modo / tema |
| `--zoom 1.25\|125%\|+10%`, `--width <px>` | Zoom / ancho de lectura |
| `--line <n>`, `--anchor <id>` | Ir a línea / ancla |
| `--export html\|text\|png\|pdf\|md`, `--out <file>`, `--force` | Exportación sin ventana; sin `--force` no sobrescribe un destino existente |
| `--portable`, `--no-session`, `--reset-settings` | Portátil / sesión / valores por defecto |
| `--diagnostics`, `--version`, `--help` | Diagnóstico / versión / ayuda |
| `--lang auto\|en\|ru\|de\|es\|zh\|hi` | Idioma de la interfaz (también en Ajustes → Idioma; `auto` sigue Windows) |

Códigos de salida: `0` éxito, `2` argumentos incorrectos/entrada ausente/destino igual a la fuente,
`3` el destino existe sin `--force`.

## Teclado

`Ctrl+O` abrir · `Ctrl+S` guardar · `F5` recargar · `Shift+F5` recargar todas ·
`Ctrl+Shift+C` copiar Markdown · `Ctrl+Shift+H` copiar HTML · `Ctrl+K` paleta de comandos · `Alt+←/→` historial ·
`Ctrl+F` buscar · `Ctrl+W/T/Tab` pestañas · `Ctrl+±/0` zoom · `Ctrl+Shift+M/L` modo/tema ·
`Ctrl+,` ajustes · `F1` ayuda.

## Compilación

Requiere el SDK de .NET 11 fijado en `global.json` (`rollForward: latestPatch`), PowerShell 7 y cero
paquetes NuGet (`dotnet list package` vacío). `AllowUnsafeBlocks` está eliminado; P/Invoke usa
`DllImport`.

```powershell
pwsh -File build/build.ps1 -Task test      # 575 comprobaciones
pwsh -File build/build.ps1 -Task publish   # mdview.exe + artifacts/checksums.txt
pwsh -File build/build.ps1 -Task checksum
```

## Otros idiomas

English (README.md) · [Русский](README.ru.md) · [Deutsch](README.de.md) · Español ·
[中文](README.zh.md) · [हिन्दी](README.hi.md). Wiki: base inglesa más páginas localizadas
(`Home-ru`, `Home-de`, `Home-es`, `Home-zh`, `Home-hi`). Documentación extensa: `docs/`
(`ARCHITECTURE`, `BUILD`, `CLI`, `MARKDOWN`, `TESTING`, `DESIGN`, `INSTALLER`).

## Licencia

PolyForm Noncommercial License 1.0.0 — ver [LICENSE](LICENSE).

## Novedades de la 1.8.0

* **Perfiles de compatibilidad**: `full` (predeterminado), `commonmark`, `github` y `obsidian` — en Ajustes o con `--profile <nombre>` (alias `gfm`, `common-mark`, `cm`, `strict`).
* **Mermaid**: dibujo nativo de `sankey-beta`, `radar-beta`, `treemap-beta`, `kanban`, `packet-beta`, `requirementDiagram`, `architecture-beta`, C4 (`C4Context`/`Container`/`Component`/`Dynamic`/`Deployment`) y `zenuml`; los tipos desconocidos siguen mostrando una tarjeta de código con diagnóstico.
* **Editor**: comandos de barra (`/` — título, lista, tabla con selector de tamaño, código, enlace, cita), pegado de HTML/CF_HTML como Markdown con URLs seguras y autocompletado de anclas, archivos, emoji y comandos TeX.
* **DOCX y autoguardado**: exportación `--export docx` e importación OOXML con límites ZIP; autoguardado de borradores y hasta 20 instantáneas de historial.
* **Búsqueda en archivos** (`Ctrl+Shift+F`), **comprobador de enlaces** `--check-links` (sin conexión, códigos 0/1/2) y **atajos reasignables** con diálogo y restablecimiento.
* **Calidad y seguridad**: fuzzing, soak y benchmark de 120 KB; 575 comprobaciones, 0 advertencias del compilador; corregidos numeración de títulos, reintentos del portapapeles, desbordamiento de gantt y NaN/Infinity en pie.
