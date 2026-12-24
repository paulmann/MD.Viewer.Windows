# Línea de comandos

```text
mdview [file.md | http(s)://… | \\server\share\file.md] [more…] [options]
```

Varias fuentes (archivos locales, rutas SMB/UNC, URL http/https) abren como pestañas; `Ctrl+L` abre
una URL en la ventana. Códigos: `0` éxito, `2` argumentos incorrectos/entrada ausente/destino igual a
la fuente, `3` destino existente sin `--force`.

## Apariencia y navegación

| Opción | Significado |
| --- | --- |
| `--mode <render\|source\|editor>` | modo inicial (`raw`, `text`, `preview` aceptados) |
| `--theme <light\|dark\|auto>` | tema |
| `--zoom <1.25\|125%\|+10%>` | zoom; valores no finitos rechazados |
| `--width <px>` | ancho de lectura 380…2400 |
| `--serif` / `--sans`, `--numbering` / `--no-numbering` | fuente / numeración de títulos |
| `--toc` / `--no-toc`, `--line-numbers`, `--wrap` | esquema, números de línea, ajuste de código |
| `--maximized`, `--fullscreen`, `--position <x,y>` | ventana |
| `--line <n>`, `--anchor <id>` | ir a línea/ancla |

## Salida

| Opción | Significado |
| --- | --- |
| `--export <html\|text\|png\|pdf\|md>` | exportar sin ventana (`pdf` escribe PDF 1.4 con el motor de maquetación) |
| `--out <file>` | destino de salida |
| `--force` | sobrescribir un destino existente (exportación, capturas, icono/diálogos) |
| `--print` | vista previa de impresión |

`--export` rechaza `out == source` (código 2) y destinos existentes sin `--force` (código 3). Codificación:
BOM (UTF-8/UTF-16), UTF-8 estricto y Windows-1251. Mismo parser/exportador, saneador de URL y sin
ejecutar HTML crudo.

## Otros

| Opción | Significado |
| --- | --- |
| `--watch` / `--no-watch` | recargar al cambiar el archivo |
| `--lang <auto\|en\|ru\|de\|es\|zh\|hi>` | idioma de la interfaz (`auto` sigue Windows; también en Ajustes → Idioma) |
| `--no-session`, `--reset-settings` | ignorar sesión / restaurar valores |
| `--portable` | `settings.json` junto al exe (`mdview.portable` lo activa automáticamente) |
| `--diagnostics` | versión, runtime, fuentes, DPI, tema, carpeta de ajustes y origen (`roaming`/`portable`/`override`) |
| `--version`, `--help` | versión / ayuda |

Alias: `-m/--view`, `-l`, `-a`, `--outline`/`--sidebar`, `--max`, `-v`, `-h/-?`.

Desarrollo: `--screenshot <file>` / `--screenshot-delay <ms>`, `--ui-dump`, `--menu-dump`,
`--theme-clicks <n>`, `--width-clicks <n>` (≤1000), `--scroll <px>`, `--prefs-shot <file>`,
`--about-shot <file>`, `--print-preview-shot <file>`, `--save-icon <file>`; un archivo existente requiere `--force`.

## Novedades de la 1.8.0

| Opción | Significado |
| --- | --- |
| `--profile <full\|commonmark\|github\|obsidian>` | Perfil de compatibilidad Markdown (se aceptan alias `gfm`, `common-mark`, `cm`, `strict`) |
| `--check-links` | Informe offline de enlaces de un Markdown local; código `0` correcto, `1` enlaces rotos, `2` error de uso/lectura |
| `--export docx` | Exportación DOCX OOXML mínima |

## Novedades de la 1.9.0

| Opción | Significado |
| --- | --- |
| `--print` | abrir la vista previa de impresión integrada |
| `--print-preview-shot <file>` | desarrollo: capturar la ventana de vista previa y salir |
