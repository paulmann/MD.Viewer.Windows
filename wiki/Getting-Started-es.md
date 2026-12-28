# Primeros pasos

## Instalación

`MD.Viewer-1.11.0-setup.exe` instala en `C:\Program Files\Deynekin\MD.Viewer`, registra accesos directos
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

## Novedades de la 1.11.0

* **Desplegables en Ajustes** — «Compatibilidad de Markdown» ahora es un desplegable real (cuatro perfiles, hover, clic, teclado, cierre fuera de la lista, solo una lista abierta, resaltado activo corregido); el nuevo desplegable **Tema** (**Seguir a Windows / Claro / Oscuro**) funciona igual y se aplica al pulsar Aceptar.
* **Atajos configurables** — la lista de acciones reasignables crece de 8 a 31; las combinaciones del usuario sustituyen a las predeterminadas, se eliminaron los manejadores `ProcessCmdKey` duplicados y los menús muestran los atajos actuales.
* **Editor de atajos** — `KeyBindingsDialog` muestra Acción / Asignado / Predeterminado, captura con **Asignar…**, doble clic, Enter o F2, Esc cancela, los conflictos nombran la acción propietaria, permite restablecer una acción o todas y resalta las combinaciones modificadas; Ajustes incluye un botón **Atajos…**.
* **Localización** — todas las cadenas nuevas están traducidas a los seis idiomas de la interfaz (en/ru/de/es/zh/hi).
* **Pruebas** — 602 → 608.
