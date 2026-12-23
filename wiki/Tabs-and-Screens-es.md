# Pestañas y pantallas

## Pestañas

Cada documento vive en una pestaña. `Ctrl+Tab` cambia, `Ctrl+W` cierra, clic central cierra la pestaña
bajo el puntero. **Archivo → Recargar todas las pestañas** (`Shift+F5`) relee todas las pestañas de
archivo.

## Arrastrar una pestaña

| Destino | Resultado |
| --- | --- |
| otro monitor / escritorio | el documento abre una ventana nueva **en el punto de soltado** |
| otra ventana de MD Viewer | se convierte en **pestaña de esa ventana** |
| de vuelta a su ventana | no cambia nada |
| con cambios sin guardar | se guarda primero; si falla, la pestaña no se mueve |

**Seguridad:** el receptor verifica que el HWND de origen del payload pertenece a este proceso
(`WindowIdentity.IsOwnWindow`); handles ajenos o inválidos se rechazan (`None`) y las soltadas que no
son archivos se ignoran. Un documento sin título no se puede arrastrar.

## Ancho y monitores

El botón junto a la lupa alterna **100 % → 75 % → 50 %** del área libre (100 % medido tras el esquema);
`--width <px>` fija un ancho para la sesión. Los menús abren en el monitor de la ventana (el menú File
se valida en coordenadas de pantalla) y la posición guardada se valida contra el escritorio virtual.
