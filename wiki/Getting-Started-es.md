# Primeros pasos

## Instalación

`MD.Viewer-1.10.0-setup.exe` instala en `C:\Program Files\Deynekin\MD.Viewer`, registra accesos directos
y la asociación `.md` (detalles en `docs/INSTALLER.md`). **Portátil:** `mdview.exe` en cualquier sitio;
el runtime .NET va dentro. `--portable` o el marcador `mdview.portable` junto al exe guardan
`settings.json` allí.

## Modos

Renderizado (`Ctrl+R`), Fuente (`Ctrl+U`, solo lectura) y Editor (`Ctrl+E`); `Ctrl+Shift+M` alterna,
`Ctrl+Shift+P` muestra vista previa. Sin argumentos se restaura la sesión (hasta 8 pestañas);
`--no-session` abre vacío.

## Novedades

* **Edición → Copiar como Markdown** (`Ctrl+Shift+C`), **Copiar como HTML** (`Ctrl+Shift+H`) en
  `CF_HTML` real (desplazamientos de bytes, marcadores de fragmento) más `UnicodeText`; **Copiar
  fragmento HTML** solo del body.
* **Archivo → Codificación → Reabrir como…** (UTF-8/UTF-16/Windows-1251); la barra de estado muestra
  la codificación real; guardar conserva codificación y BOM.
* **Archivo → Recientes** (10), **Ver → Atrás/Adelante** (`Alt+←/→`), **Ver → Estadísticas**, **Abrir
  en editor externo** (comando configurable), copiar ruta/nombre, **Recargar todas las pestañas**
  (`Shift+F5`).

## Seguridad

Los ejecutables nunca se lanzan (solo se ofrecen en el Explorador); otros archivos locales y rutas
fuera de la carpeta piden confirmación (por defecto No); las rutas UNC/SMB y URL http/https se pueden abrir; archivos > 64 MB
se rechazan y los binarios piden confirmación. Ver [Solución de problemas](Troubleshooting-es) y
[Línea de comandos](Command-Line-es).

## Teclado

`Ctrl+O` abrir · `Ctrl+S` guardar · `F5`/`Shift+F5` recargar · `Ctrl+Shift+C/H` copiar Markdown/HTML ·
`Alt+←/→` historial · `Ctrl+F` buscar · `Ctrl+W/T/Tab` pestañas · `Ctrl+±/0` zoom ·
`Ctrl+Shift+M/L` modo/tema · `Ctrl+,` ajustes · `F1` ayuda.

## Ajustes

`%APPDATA%\MD.Viewer\settings.json` (o junto al exe en modo portátil); escritura atómica; archivos
mayores de 1 MB se ignoran.

## Novedades de la 1.10.0

* **Editor de objetos Markdown** — doble clic en un enlace, imagen o insignia anidada en Editor o Fuente abre un campo por parte (alt/texto, dirección de imagen o enlace, tooltip) con vista previa en vivo mediante el `MarkdownRenderer` estándar; **Elegir archivo…** rellena las direcciones, se rechazan rutas UNC y de dispositivo, y funciona en Editor y Fuente.
* **Objetos inline estructurados** — `InlineObjectParser` separa enlaces, imágenes e insignias anidadas en sus partes (escapado, destinos vacíos y entre ángulos, títulos entre comillas/paréntesis, contenedores quote/lista/fences); cada parte tiene su propio tipo de token y color de paleta en temas claro y oscuro, con pruebas WCAG.
* **Navegación por el esquema en Editor y Fuente** — los encabezados dentro de contenedores conservan números de línea absolutos, el esquema salta al encabezado en Editor, Fuente y vista previa dividida, los documentos grandes analizan el esquema en segundo plano y se restaura el historial Atrás/Adelante de la vista previa dividida.
* **Correcciones de selección y revisión** — el texto se dibuja con `TextFormat.Typographic` para que los glifos queden dentro del rectángulo de selección y del cursor; temporizadores, watchers, renderizadores y fuentes de cancelación se liberan, las tareas en segundo plano se cancelan correctamente, el diseño en segundo plano no pasa a otra pestaña, se corrigen la sincronización de la vista previa y la caché de bloques math, la comparación normalizada no asigna memoria y un tabulador tras prefijo de cita funciona.
* **Pruebas** — 584 → 602.
