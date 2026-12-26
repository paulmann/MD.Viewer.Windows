# MD Viewer para Windows

Lector y editor nativo de Markdown para Windows 10/11: parser CommonMark/GFM, maquetación y pintado
GDI+ propios. **Sin motor de navegador, sin instalación de .NET, sin CDN ni telemetría**: un único
`mdview.exe` autocontenido.

📥 **[Descargar la última versión](https://github.com/paulmann/MD.Viewer.Windows/releases/latest)** —
instalador 35,5 MB · exe portátil 50.4 MB

| | |
| --- | --- |
| **Modos** | Renderizado (`Ctrl+R`) · Fuente (`Ctrl+U`) · Editor (`Ctrl+E`; `Ctrl+Shift+P` vista previa) |
| **Copiar** | Markdown (`Ctrl+Shift+C`), HTML/`CF_HTML` (`Ctrl+Shift+H`), fragmento HTML (solo body); exportación a HTML, texto, PNG, PDF directo; paleta de comandos (`Ctrl+K`) |
| **Codificaciones** | BOM (UTF-8/UTF-16LE/BE), UTF-8 estricto, Windows-1251; Archivo → Codificación; guardar conserva BOM |
| **Navegación** | Recientes (10), historial `Alt+←/→`, recargar todas las pestañas (`Shift+F5`), esquema, búsqueda |
| **Herramientas** | Estadísticas del documento, editor externo, copiar ruta/nombre, modo portátil (`--portable` / `mdview.portable`) |
| **Idiomas** | Inglés, ruso, alemán, español, chino e hindi (Ajustes → Idioma, `--lang`) |
| **Fórmulas/diagramas** | KaTeX/MathJax (~210 símbolos), Mermaid: flowchart, sequence, pie, class, state, gantt, journey |
| **Seguridad** | Confirmación de enlaces, sin ejecutar ejecutables, espacios de dispositivo bloqueados, fuentes SMB/URL bajo demanda, saneador de URL, límites de parser/imagen/archivo, guardado atómico, `--force` |
| **Red** | Solo bajo demanda: URL http/https (`Ctrl+L`, CLI, arrastre) y rutas SMB con sus imágenes/enlaces relativos; un documento local no activa SMB |

## Páginas del wiki

* [Primeros pasos](Getting-Started-es) · [Pestañas y pantallas](Tabs-and-Screens-es) ·
  [Fórmulas](Formulas-es) · [Soporte Markdown](Markdown-Support-es) ·
  [Línea de comandos](Command-Line-es) · [Compilación](Building-es) ·
  [Solución de problemas](Troubleshooting-es) · [Historial de cambios](Changelog-es).

## Otros idiomas

[English](Home) · [Русский](Home-ru) · [Deutsch](Home-de) · Español · [中文](Home-zh) ·
[हिन्दी](Home-hi). README: [English](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.md),
[Русский](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.ru.md),
[Deutsch](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.de.md),
[Español](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.es.md),
[中文](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.zh.md),
[हिन्दी](https://github.com/paulmann/MD.Viewer.Windows/blob/main/README.hi.md).

## Licencia

PolyForm Noncommercial 1.0.0 — ver [LICENSE](https://github.com/paulmann/MD.Viewer.Windows/blob/main/LICENSE).

## Novedades de la 1.10.0

* **Editor de objetos Markdown** — doble clic en un enlace, imagen o insignia anidada en Editor o Fuente abre un campo por parte (alt/texto, dirección de imagen o enlace, tooltip) con vista previa en vivo mediante el `MarkdownRenderer` estándar; **Elegir archivo…** rellena las direcciones, se rechazan rutas UNC y de dispositivo, y funciona en Editor y Fuente.
* **Objetos inline estructurados** — `InlineObjectParser` separa enlaces, imágenes e insignias anidadas en sus partes (escapado, destinos vacíos y entre ángulos, títulos entre comillas/paréntesis, contenedores quote/lista/fences); cada parte tiene su propio tipo de token y color de paleta en temas claro y oscuro, con pruebas WCAG.
* **Navegación por el esquema en Editor y Fuente** — los encabezados dentro de contenedores conservan números de línea absolutos, el esquema salta al encabezado en Editor, Fuente y vista previa dividida, los documentos grandes analizan el esquema en segundo plano y se restaura el historial Atrás/Adelante de la vista previa dividida.
* **Correcciones de selección y revisión** — el texto se dibuja con `TextFormat.Typographic` para que los glifos queden dentro del rectángulo de selección y del cursor; temporizadores, watchers, renderizadores y fuentes de cancelación se liberan, las tareas en segundo plano se cancelan correctamente, el diseño en segundo plano no pasa a otra pestaña, se corrigen la sincronización de la vista previa y la caché de bloques math, la comparación normalizada no asigna memoria y un tabulador tras prefijo de cita funciona.
* 602 comprobaciones, 0 advertencias del compilador.
