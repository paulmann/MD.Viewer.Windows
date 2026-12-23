# Historial de cambios

La historia canónica está en
[CHANGELOG.md](https://github.com/paulmann/MD.Viewer.Windows/blob/main/CHANGELOG.md).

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
