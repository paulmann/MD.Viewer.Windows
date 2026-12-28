# Historial de cambios

La historia canónica está en
[CHANGELOG.md](https://github.com/paulmann/MD.Viewer.Windows/blob/main/CHANGELOG.md).

## 1.11.1 — 2026-12-28

* **Menús oscuros**: el menú principal y los menús contextuales del documento y del editor se dibujan con la paleta del tema activo (fondo, hover, texto, flechas, marcas, separadores) en lugar del menú claro del sistema.
* **Correcciones de atajos**: **Personalizar atajos…** está arriba en el menú principal y la lista de F1 es **Referencia de atajos**; la tabla y los botones del editor siguen el tema, los botones desactivados siguen siendo legibles en temas claro y oscuro, el diálogo recibe una barra de título oscura y el botón de Ajustes se ajusta a su etiqueta.
* **Referencia de atajos**: el diálogo adapta la altura al texto y su botón Aceptar sigue el tema.
* Pruebas: 608 → 611 comprobaciones.

## 1.11.0 — 2026-12-28

* **Desplegables en Ajustes**: «Compatibilidad de Markdown» ahora es un desplegable real (cuatro perfiles, hover, clic, teclado, cierre fuera de la lista, solo una lista abierta, resaltado activo corregido); el nuevo desplegable **Tema** (**Seguir a Windows / Claro / Oscuro**) funciona igual y se aplica al pulsar Aceptar.
* **Atajos configurables**: la lista de acciones reasignables crece de 8 a 31; las combinaciones del usuario sustituyen a las predeterminadas, se eliminaron los manejadores `ProcessCmdKey` duplicados y los menús muestran los atajos actuales.
* **Editor de atajos**: `KeyBindingsDialog` muestra Acción / Asignado / Predeterminado, captura con **Asignar…**, doble clic, Enter o F2, Esc cancela, los conflictos nombran la acción propietaria, permite restablecer una acción o todas y resalta las combinaciones modificadas; Ajustes incluye un botón **Atajos…**.
* **Localización**: todas las cadenas nuevas están traducidas a los seis idiomas de la interfaz (en/ru/de/es/zh/hi).
* Pruebas: 602 → 608 comprobaciones.

## 1.10.1 — 2026-12-28

* **csharp-code-review**: se ejecutó la cadena completa de revisión (StyleCop/Roslynator/SonarAnalyzer y `dotnet format`); los autofixes y correcciones manuales resuelven los hallazgos de producción Bug/Vulnerability/Critical/Blocker, y la tercera pasada no encuentra ninguno. Quedan 22 falsos positivos de pruebas (`Random` determinista, `GC.Collect` intencional, `http://` en pruebas de red) y el backlog de 494 style + 93 reliability (principalmente S1075/SA1401/CA1859/SYSLIB1054), que no se suprimen a propósito.
* **Fiabilidad**: timeouts explícitos en todos los `Regex` de los parsers de diagramas/LaTeX, `InlineParser`, `FindInFiles` y `EpubExporter`; corregidos la entrada duplicada de la tabla de negaciones de MathParser, ramas idénticas, comparación exacta de centinelas float y un `continue` redundante; `CancellationToken` se propaga por `Task.Run`, `ContinueWith`, `WriteAsync` y `FlushAsync`, con escritura asíncrona en `WebFetch` y el servidor de pruebas.
* **Endurecimiento y limpieza**: ruta absoluta de `explorer.exe` para `RevealInExplorer` y los ajustes de impresión; se eliminó el `http://` literal de las pistas en alemán/hindi; se quitaron campos/variables muertos y operadores null-forgiving redundantes; se mejoraron `DefinitionItem`, `CommandNames`, `PaperSizeNames`, bloqueos seguros para hilos, localización y formato.
* Pruebas: 602 comprobaciones, 0 advertencias del compilador.

## 1.10.0 — 2026-12-26

* **Editor de objetos Markdown**: doble clic en un enlace, imagen o insignia anidada en Editor o Fuente abre un campo por parte (alt/texto, dirección de imagen o enlace, tooltip) con vista previa en vivo mediante el `MarkdownRenderer` estándar; **Elegir archivo…** rellena las direcciones, se rechazan rutas UNC y de dispositivo, y funciona en Editor y Fuente.
* **Objetos inline estructurados**: `InlineObjectParser` separa enlaces, imágenes e insignias anidadas en sus partes (escapado, destinos vacíos y entre ángulos, títulos entre comillas/paréntesis, contenedores quote/lista/fences); cada parte tiene su propio tipo de token y color de paleta en temas claro y oscuro, con pruebas WCAG.
* **Navegación por el esquema en Editor y Fuente**: los encabezados dentro de contenedores conservan números de línea absolutos, el esquema salta al encabezado en Editor, Fuente y vista previa dividida, los documentos grandes analizan el esquema en segundo plano y se restaura el historial Atrás/Adelante de la vista previa dividida.
* **Correcciones**: el texto se dibuja con `TextFormat.Typographic` para que los glifos queden dentro del rectángulo de selección y del cursor; temporizadores, watchers, renderizadores y fuentes de cancelación se liberan, las tareas en segundo plano se cancelan correctamente, el diseño en segundo plano no pasa a otra pestaña, se corrigen la sincronización de la vista previa y la caché de bloques math, la comparación normalizada no asigna memoria y un tabulador tras prefijo de cita funciona.
* Pruebas: 584 → 602 comprobaciones.

## 1.9.1 — 2026-12-24

* **Seguridad (MDV-015, MDV-016)**: `HtmlToMarkdown.IsSafeUrl` elimina caracteres de control antes de analizar el esquema (así `java<TAB>script:x` se juzga como `javascript:`), rechaza destinos con barra invertida, UNC o barras mixtas y conserva los enlaces relativos cuyo dos puntos pertenece a la ruta, la consulta o el fragmento (`search?q=a:b`, `docs/page.md#sec:1`); `DocxImporter` lee `word/document.xml` con `DtdProcessing.Prohibit`, sin resolver XML y con límites de entidades y caracteres. Los enlaces y fuentes de imagen del HTML pegado pasan ahora por este filtro (las data-URI raster solo se permiten para imágenes).
* **Vista previa de impresión**: la impresora elegida en **Configuración de página…** se adopta en el panel y se usa al imprimir; al refrescar la lista se aplica la impresora de reserva si la seleccionada desapareció; los fallos del controlador más allá de `InvalidPrinterException`/`Win32Exception` los captura el filtro compartido `IsPrinterFailure`; la ayuda de `--print` dice ahora «open the print preview».
* Pruebas: 581 → 584 comprobaciones.

## 1.9.0 — 2026-12-24

* **Vista previa de impresión**: `Ctrl+P`, el menú y `--print` abren la ventana de vista previa propia de MD Viewer en lugar del diálogo de Windows 11 («This app doesn't support print preview»); las páginas las dibuja el mismo `DocumentPrinter` que imprime.
* **Ajustes de impresión**: selección y actualización de impresoras, propiedades de la impresora, enlace «Agregar impresora…», configuración de página, orientación, tamaño de papel, calidad, bandeja, modo de color, dúplex, copias, intercalado, rango de páginas, imprimir en archivo, navegación por páginas, zoom «Página completa»/«Ancho de página», impresión directa; `--print-preview-shot` captura la ventana para desarrollo.
* **Corregido**: una página que termina antes en un límite de bloque ya no pinta abajo el inicio de la siguiente (`PageSpan`); la geometría de la vista previa vuelve a A4 si el controlador de la impresora lanza una excepción al leer las propiedades de página.
* Pruebas: 575 → 581 comprobaciones.

## 1.8.0 — 2026-12-24

* **Mermaid**: nativos `sankey-beta`, `radar-beta`, `treemap-beta`, `kanban`, `packet-beta`, `requirementDiagram`, `architecture-beta`, C4 y `zenuml` con validación y pruebas.
* **Perfiles**: `full`, `commonmark`, `github`, `obsidian` (`--profile`, alias `gfm`, `common-mark`, `cm`, `strict`).
* **Editor**: comandos de barra, pegado de HTML/CF_HTML como Markdown, autocompletado de anclas/archivos/emoji/TeX.
* **Documentos**: exportación/importación DOCX, autoguardado con 20 instantáneas, búsqueda en archivos (`Ctrl+Shift+F`), comprobador de enlaces (`--check-links`), atajos reasignables.
* **Calidad**: fuzzing, soak, benchmark de 120 KB; 575 comprobaciones, 0 advertencias; corregidos numeración de títulos, reintentos del portapapeles, desbordamiento de gantt, NaN/Infinity en pie y límite de columnas de block.

## 1.7.0 — 2026-12-24

* Experiencia de lectura: selección y menú contextual en vista renderizada; editor: menú de formato, auto-pares, operaciones de línea; fórmulas: física/química/unidades, etiquetas de ecuación, colores, macros; nativos `erDiagram`, `gitGraph`, `mindmap`, `timeline`, `quadrantChart`, `xychart`, `block`; adaptadores DOT/D2/PlantUML; subconjunto HTML seguro; formatos CSV/TSV, ipynb, RST, AsciiDoc, LaTeX, Rmd/qmd; exportación EPUB 3/PDF/SVG; 460 comprobaciones.

## 1.6.3 — 2026-12-23

* **Correcciones de la revisión de seguridad (MDV-001…009)**: los enlaces UNC se comprueban antes de
  cualquier sondeo SMB (los documentos locales los rechazan, los documentos SMB permanecen en su
  recurso compartido y la confirmación precede a `File.Exists`); ShellExecute usa una lista blanca
  de imágenes/PDF; redirecciones e imágenes fijan la IP validada (sin rebinding), la caché del
  resolutor tiene TTL y falla cerrada; la caché de imágenes es un LRU acotado con reducción de
  escala y claves SHA-256 para data-URI; solo las firmas PNG/JPEG/GIF/WebP llegan a GDI+; la
  exportación headless requiere `--allow-remote-images`; soltar pestañas exige un HWND propio vivo;
  las imágenes remotas tienen 10 s por composición; recargar respeta el límite de 64 MB.
  322 → 339 comprobaciones.

## 1.6.2 — 2026-12-23

* **Consentimiento para imágenes externas**: las imágenes http/https externas están bloqueadas por
  defecto; si el documento abierto las usa, aparece una barra con **Permitir imágenes externas**
  para ese documento/pestaña y vuelve a maquetar. Entrada en la paleta, seis idiomas, detección
  `DocumentImages` por AST; exportación sin ventana e impresión siguen cargando imágenes. 319 → 322.

## 1.6.1 — 2026-12-23

* **Seguridad de la capa de fuentes**: se rechazan URL con credenciales, host vacío o más de 8 192
  caracteres; las redirecciones se validan salto a salto (solo http/https con host, máx. 5, sin
  https → http ni public → private); las imágenes remotas en hosts loopback/privados/link-local se
  bloquean salvo que el documento esté en el mismo host; un documento https no carga imágenes http;
  las imágenes SMB permanecen en el recurso del documento; 24 peticiones remotas por maquetación y
  8 s de timeout; el HTML exportado elimina URL UNC y protocolo-relativas; los nombres de archivo
  derivados de URL se sanean. 305 → 319 comprobaciones (`source security`).

## 1.6.0 — 2026-12-23

* **Fuentes URL y SMB**: apertura de URL http/https («Archivo → Abrir URL…», `Ctrl+L`, CLI,
  arrastre, recientes, sesión) y rutas `\\server\share\…`; imágenes/enlaces relativos se resuelven
  contra la URL/recurso, imágenes remotas con límites de 64 MB / 100 MP / 32 000 px, `--export`
  acepta URL y los documentos URL se guardan con Guardar como. Se respeta el `Content-Type charset`;
  los espacios de dispositivo siguen bloqueados; un documento local no activa SMB por una imagen UNC.
* **Posición del menú**: el botón `…` es el primero en la esquina izquierda; los submenús permanecen
  en su monitor (`--menu-dump` los informa); 305 comprobaciones.

## 1.5.0 — 2026-12-23

* **Interfaz e instalador**: el título de la barra no se superpone a los botones de copiar; el selector de idioma es una lista desplegable; los textos de Acerca de/Ajustes/FindBar caben en los seis idiomas; el instalador está localizado en los seis idiomas de la interfaz.
* **Copiar**: como Markdown (`Ctrl+Shift+C`), como HTML (`Ctrl+Shift+H`) en `CF_HTML` real
  (`Version:0.9`, desplazamientos UTF-8, marcadores) + `UnicodeText`, y fragmento HTML (solo body).
* **Codificaciones**: BOM (UTF-8/UTF-16LE/BE), UTF-8 estricto, Windows-1251; Archivo → Codificación;
  la barra de estado muestra la codificación real; guardar conserva codificación y BOM.
* **Navegación/herramientas**: recientes (10), historial (`Alt+←/→`, profundidad 100), estadísticas,
  editor externo configurable, copiar ruta/nombre, recargar todas las pestañas (`Shift+F5`), modo
  portátil (`--portable` / `mdview.portable`).
* **Seguridad (VULN-01…08, HARD-01/02)**: política de enlaces con confirmación y sin lanzar ejecutables,
  `file:` por `Uri`, bloqueo UNC, saneador de URL con eliminación de controles, límites de recursión
  64/100, límites de imagen 64 MB/10 MB/100 MP/32 000 px, ajustes atómicos con límite 1 MB, verificación
  de HWND al soltar pestañas, `--force` en CLI, límite de 64 MB y confirmación binaria, `DllImport` sin
  `AllowUnsafeBlocks`, `latestPatch`, `artifacts/checksums.txt`.
* **Documentación**: docs, ambos README y wiki inglesa actualizados; README y conjuntos wiki localizados
  (`-ru`, `-de`, `-es`, `-zh`, `-hi`).
* **PDF y paleta de comandos**: exportación directa a PDF 1.4 («Archivo → Exportar → PDF…»,
  `--export pdf`) mediante el motor de maquetación; paleta de comandos (`Ctrl+K`) para comandos,
  títulos y recientes; seis idiomas de interfaz (Ajustes → Idioma, `--lang`).
* **Fórmulas**: vocabulario KaTeX/MathJax (~210 símbolos), `math coverage`; 221 → 282 comprobaciones.

## 1.4.1 — 2026-11-24

* Corregido: el menú File podía abrir en otro monitor; arrastre de pestañas, `--position`, `--menu-dump`.

## 1.4.0 — 2026-11-24

* Corregido: el texto de tablas salía del borde; fórmulas, ancho 100/75/50 %, diálogo de ajustes y
  varios archivos en la línea de comandos.
