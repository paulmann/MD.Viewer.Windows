# Fórmulas

`$inline$` y `$$display$$` los lee el parser TeX propio y los compone el motor de maquetación propio.
El **vocabulario es KaTeX/MathJax**: fracciones, raíces, scripts, `\left…\right`, sobre/subíndices,
marcos, espaciados, fuentes, funciones, entornos (`matrix`, `cases`, `aligned`, `array`…) y ~210
símbolos. No se carga nada; la fuente recta es Cambria Math.

## Límites y seguridad

* Numeración (`\label`, `\tag`) y colores se analizan pero no se dibujan.
* `\def`/`\newcommand` no existen; comandos/entornos desconocidos se muestran como fuente.
* **Una fórmula nunca lanza excepción:** la recursión está limitada por `MarkdownOptions.MaxMathDepth`
  (100); al excederla se marca error y se devuelve una fila vacía segura. 30 niveles funcionan.

## Verificación y exportación

`math coverage` analiza 110 fórmulas (~900 comandos) exigiendo cajas con métricas reales sin nodos de
respaldo; `fix-04 recursion limits` cubre la profundidad. Pantalla, impresión y PNG comparten el
layout; HTML conserva el TeX en `span.math-inline` / `span.math-display`.

## Autocompletado en el editor (1.8.0)

Escribir una barra invertida con un prefijo de comando en el editor abre la lista de sugerencias; Enter/Tab inserta el comando, Esc cierra la lista.
