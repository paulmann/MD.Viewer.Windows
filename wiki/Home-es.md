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

## Novedades de la 1.11.0

* **Desplegables en Ajustes** — «Compatibilidad de Markdown» ahora es un desplegable real (cuatro perfiles, hover, clic, teclado, cierre fuera de la lista, solo una lista abierta, resaltado activo corregido); el nuevo desplegable **Tema** (**Seguir a Windows / Claro / Oscuro**) funciona igual y se aplica al pulsar Aceptar.
* **Atajos configurables** — la lista de acciones reasignables crece de 8 a 31; las combinaciones del usuario sustituyen a las predeterminadas, se eliminaron los manejadores `ProcessCmdKey` duplicados y los menús muestran los atajos actuales.
* **Editor de atajos** — `KeyBindingsDialog` muestra Acción / Asignado / Predeterminado, captura con **Asignar…**, doble clic, Enter o F2, Esc cancela, los conflictos nombran la acción propietaria, permite restablecer una acción o todas y resalta las combinaciones modificadas; Ajustes incluye un botón **Atajos…**.
* **Localización** — todas las cadenas nuevas están traducidas a los seis idiomas de la interfaz (en/ru/de/es/zh/hi).
* 608 comprobaciones, 0 advertencias del compilador.
