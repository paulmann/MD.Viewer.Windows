# Soporte Markdown

Núcleo CommonMark más extensiones GFM y MD.Scribe. Contrato completo:
[docs/MARKDOWN.md](https://github.com/paulmann/MD.Viewer.Windows/blob/main/docs/MARKDOWN.md).

| Área | Cubierto |
| --- | --- |
| Títulos | ATX/setext, `{#id}`, numeración |
| Énfasis | bold, italic, strike, `==mark==`, `^sup^`, `~sub~` |
| Código | fenced con `title="…"`, sangría, ~20 familias, botón copiar |
| Tablas | alineación, cebra, glosario de dos columnas |
| Listas | anidadas, ordenadas, tareas con casilla |
| Citas | citas y avisos GitHub (`> [!NOTE]` …) |
| Notas | referencia e inline, al pie |
| Extras | `[TOC]`, front matter YAML, definiciones, emoji (255), tipografía |
| Fórmulas | `$inline$`, `$$display$$` — KaTeX/MathJax, ver [Fórmulas](Formulas-es) |
| Diagramas | Mermaid: flowchart, sequence, pie, class, state, gantt, journey |
| Imágenes | relativas al documento, leyenda alt, marcador si faltan |

## Seguridad y límites

* **Saneador de URL** elimina controles U+0000–U+001F/U+007F; solo permite `http`, `https`, `mailto`,
  `ftp`, rutas relativas y `data:image/png|jpeg|gif|webp`; `javascript:`, `data:text/html`, `file:`,
  UNC y esquemas malformados (`java<TAB>script:`) → href vacío. El export HTML usa la misma política.
* **Profundidad de bloques** 64 (`MaxBlockDepth`) con diagnóstico info `Block nesting limit reached` y
  texto seguro; **recursión matemática** 100.
* **Imágenes** 64 MB archivo / 10 MB data URI / 100 MP / 32 000 px por lado; UNC rechazadas;
  `validateImageData: true`. **Archivos** > 64 MB rechazados; binarios (NUL en primeros 4 KB) confirman.
* **HTML crudo nunca se ejecuta** (se muestra como fuente); sin red (imágenes remotas marcadas); tipos
  Mermaid no soportados muestran su fuente.

## Enlaces

Dentro de la carpeta del documento, `.md/.mdown/.txt` abren en el visor y `png/jpg/jpeg/gif/webp/pdf`
con la asociación del sistema. Otros archivos locales y rutas fuera de la carpeta piden confirmación;
los ejecutables nunca se lanzan; las rutas UNC se ignoran.
