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

## Novedades de la 1.11.1

* **Menús oscuros** — el menú principal y los menús contextuales del documento y del editor se dibujan con la paleta del tema activo (fondo, hover, texto, flechas, marcas, separadores) en lugar del menú claro del sistema.
* **Correcciones de atajos** — **Personalizar atajos…** está arriba en el menú principal y la lista de F1 es **Referencia de atajos**; la tabla y los botones del editor siguen el tema, los botones desactivados siguen siendo legibles en temas claro y oscuro, el diálogo recibe una barra de título oscura y el botón de Ajustes se ajusta a su etiqueta.
* **Referencia de atajos** — el diálogo adapta la altura al texto y su botón Aceptar sigue el tema.
* 611 comprobaciones, 0 advertencias del compilador.
