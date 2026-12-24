# Solución de problemas

## «You must install or update .NET to run this application»

Es una **compilación de desarrollo**: `dotnet build` genera `mdview.dll` sin exe. El único `mdview.exe`
del árbol es `artifacts/publish/mdview.exe` (y el de la release); el runtime va dentro y no requiere
instalar .NET.

## Un enlace no abre o pide confirmación

Solo abren directamente `http`/`https`/`mailto`/`ftp` y archivos locales `.md`/`.mdown`/`.txt` dentro
de la carpeta del documento. Otros archivos locales y rutas fuera de la carpeta piden confirmación
(por defecto **No**). Los ejecutables (`.exe`, `.bat`, `.hta`, `.msi`, `.lnk` y la lista de auditoría)
**nunca se lanzan**: solo se ofrece mostrarlos en el Explorador (`explorer.exe /select` vía
`ArgumentList`).

Las rutas SMB/UNC (`\\server\share\…`, `file://server/...`) y las URL http/https se abren bajo
demanda: «Archivo → Abrir URL…» (`Ctrl+L`), CLI o arrastrando al ventana. Las imágenes/enlaces
relativos de un documento SMB/URL se resuelven contra él; un documento local sigue sin abrir una
imagen UNC absoluta. Los espacios de dispositivo (`\\.\`, `\\?\`) se rechazan. Los enlaces a
`png/jpg/jpeg/gif/webp/pdf` dentro de la carpeta abren por asociación del sistema. El HTML exportado
elimina controles y `javascript:`, `data:text/html`, `file:`, `java<TAB>script:` malformado.

## Archivo demasiado grande o binario

`FileGuard` rechaza documentos de más de **64 MB**; un NUL en los primeros 4 KB pregunta «¿Abrir de
todos modos?» (No por defecto). Imágenes: 64 MB archivo / 10 MB data URI / 100 MP / 32 000 px por lado.

## El documento se cuelga o una fórmula desborda

Profundidad de bloques 64 (`MaxBlockDepth`) con diagnóstico info `Block nesting limit reached`;
recursión TeX 100 (`MaxMathDepth`). El exceso pasa a texto o fila vacía.

## Una fórmula se muestra como fuente

Comando/entorno desconocido — ver [Fórmulas](Formulas-es); nunca rompe la página.

## ¿Dónde están los ajustes?

`%APPDATA%\MD.Viewer\settings.json`; con `--portable` o marcador `mdview.portable`, junto al exe.
Escritura atómica, > 1 MB ignorado, `--reset-settings` restaura; `--diagnostics` muestra carpeta y
origen (`roaming`/`portable`/`override`). Los diagnósticos no incluyen texto de documentos.

## Modo o codificación incorrectos

Los archivos abren renderizados; **Ver → Recordar el último modo** restaura el comportamiento.
Codificación: BOM → UTF-8 estricto → Windows-1251; **Archivo → Codificación → Reabrir como…** la fuerza;
guardar conserva codificación y BOM.

## Capturas en blanco

`Control.DrawToBitmap` no captura controles con doble búfer — usar `--screenshot` (`PrintWindow`) o
`-Task shots`; un archivo existente requiere `--force`.

## Diagnóstico

```powershell
mdview.exe --version
mdview.exe --diagnostics
mdview.exe --ui-dump
```

## Notas de la 1.9.1

* **Enlaces pegados desde HTML** — los destinos con esquemas con caracteres de control o barra invertida (`java<TAB>script:x`, `java\script:x`), rutas UNC y rutas con unidad no se conservan como enlaces; los enlaces relativos con dos puntos en la consulta o el fragmento siguen convirtiéndose. El importador DOCX rechaza cualquier declaración DTD/entidad.
* **Vista previa de impresión** — cambiar la impresora en **Configuración de página…** actualiza el panel y es la impresora que recibe el trabajo; una impresora eliminada se sustituye por el dispositivo en esa posición; los errores del controlador muestran un mensaje en lugar de cerrar el diálogo.

## Notas de la 1.9.0

* **«This app doesn't support print preview»** — `Ctrl+P`, **Archivo → Imprimir…** y `--print` abren ahora la ventana de vista previa propia de MD Viewer; el diálogo del sistema de Windows 11 ya no se usa. Elige los ajustes en la vista previa y pulsa **Imprimir** (o `Enter`); `Esc` la cierra.
* Las filas de calidad, bandeja y dúplex solo aparecen si el controlador de la impresora seleccionada informa de esas capacidades. Configuración de página y propiedades de la impresora abren los diálogos del controlador; imprimir en archivo escribe la salida del controlador de la impresora seleccionada.

## Notas de la 1.8.0

* Valor de `--profile` desconocido — la línea de comandos lo rechaza (`unknown profile`); en Ajustes se vuelve a `full`.
* Se restauró un borrador al abrir — existe una instantánea de autoguardado más reciente que el archivo; guarda el documento o descarta el borrador.
* `--check-links` funciona sin conexión solo con archivos locales; informa de esquemas inseguros, rutas UNC/dispositivo y anclas faltantes sin abrir nada.
* La importación DOCX rechaza paquetes de más de 512 entradas o 32 MB descomprimidos y cualquier recorrido de rutas.
