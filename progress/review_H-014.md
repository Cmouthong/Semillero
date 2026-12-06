# H-014 — Revisión independiente

**Veredicto tras la segunda revisión: `aprobado`. Recomendación: `done`.** Las etiquetas de ejes globales ya se alinean con sus selectores a 32:9. Siguen pasando la separación de controles en Captura y la deselección de ambos CSV, con precarga, cancelación y sustitución de homónimos.

## Evidencia ejecutada

- `.\init.ps1 -RequireUnity` pasó al iniciar y al cerrar la segunda revisión: dos suites PowerShell, preflight estático de Unity y una única feature `in_progress` (H-014).
- `.\tests\run_perfil_ejercicio.ps1 -PythonPath "$env:LOCALAPPDATA\Temp\opencode\H006-c3e644ed\python"` (800 s de timeout de shell): Unity 6000.5.8f1 importó y compiló una nueva copia aislada. Resultado: `PASS perfiles` y `PASS reinicio`. Logs independientes en `%LOCALAPPDATA%\Temp\opencode\H009-6eab97dd`: `importar.log`; `perfiles.log:1921,1937,1953,1969` para el layout de Captura y `:1997` para `submit`; `:2018,2124` para deselección y navegación; `:2343,2359,2375,2391` para los ejes globales; `:3168` y `reinicio.log:740` para los resultados finales. Los centros X/Y/Z coinciden con los del implementador (`H009-651edfcf\perfiles.log:2344,2360,2376,2392`). La excepción conocida del indexador `UnityEditor.Search.SearchDatabase` reapareció y no impidió las pruebas.
- Repetí `python .\tests\verificar_analizador.py` con ese directorio en `PYTHONPATH` y `MPLBACKEND=Agg`: `PASS` en DTW de perfiles y ejemplos, CSV legado, gráficas, JSON y errores de entrada.
- Pruebas en la copia del banco con telemetría sintética y PlayerPrefs propios; sin intervenir el Editor abierto, abrir COM, probar el sensor #4 ni generar un build.

## Captura y navegación

**Expand** afecta al canvas completo de `EscenaCapturaMoCap.unity:8205–8212`. El factor de escala anterior era `ancho/1920`; el nuevo es `min(ancho/1920, alto/1080)`. A 640 × 480 y 1536 × 864 ambos modos dan, respectivamente, 1/3 y 0,8. A 3840 × 1080 baja de 2 a 1.

Los intervalos verticales son píxeles desde el borde inferior. El banco verifica que los cuatro rectángulos principales estén enteros en pantalla y separados entre sí, y que **Comparar esta sesión** esté dentro del resumen y fuera del texto de estado.

| Resolución | Reiniciar | Grabar | Cambiar EJES | Resumen | Comparar esta sesión |
|---|---:|---:|---:|---:|---:|
| 640 × 480 | 427,55–467,12 | 370,88–410,45 | 262,22–301,78 | 167,67–252,33 | 172,33–191,00 |
| 1536 × 864 | 738,12–833,08 | 602,12–697,08 | 485,32–580,28 | 258,40–461,60 | 269,60–314,40 |
| 3840 × 1080 | 922,65–1041,35 | 752,65–871,35 | 606,65–725,35 | 323,00–577,00 | 337,00–393,00 |

- **Interacción a 640 × 480.** En Game View, los raycasts al centro alcanzan los cuatro botones; **Comparar esta sesión** recibe foco y un `submit` de `EventSystem` abre Comparación. El resto de la navegación se prueba invocando los eventos de botones activos e interactuables (`tests/VerificarPerfilEjercicio.cs:311–329,484–517,555–583,867–874`).
- **Geometría a 1536 × 864 y 3840 × 1080.** Se proyectan los anclajes y offsets de los `RectTransform`; no se ejecutan raycasts ni pulsaciones a estas dos resoluciones. A 32:9 quedan 29,65 px entre el resumen y el botón más cercano (**Cambiar EJES**), frente a los ~189 px de intersección con **Grabar** registrados en H-013.
- **Otros controles de la escena.** Proyecté los rectángulos de Preparación, Captura y Cambio de ejes a partir de `EscenaCapturaMoCap.unity`: a 32:9 el campo COM queda en `y=920,22–1037,78`, separado del título de Preparación (`1038–1076`) y del listado (`149,09–885,69`); **Guardar e iniciar** y **Volver al menú principal** quedan en `y=23–129,17`, con 49,69 px de separación horizontal. En Captura, el control de sensibilidad queda en `x=1840–2000`, fuera de la columna derecha (`x≈3323–3799`). En Cambio de ejes, el listado queda en `y=137,12–704,75` y **Guardar ejes y volver** en `y=36,38–119,19`. Con la escala anterior el listado de ejes empezaba en `y≈−266`; con Expand el listado y la salida quedan dentro de pantalla y separados. Los dropdowns globales y **Aplicar a todos** quedan en pantalla. En las dos resoluciones menores el cambio de modo no altera la escala de esos controles. Estas comprobaciones adicionales son geométricas, sin raycast.

## Selección de CSV

- **Precarga y deselección.** El banco parte del enlace de Captura, cambia el perfil global antes de navegar y confirma la ruta absoluta del evaluado y la referencia del perfil que realmente grabó. Cancela ambos selectores y conserva la precarga. Borra el evaluado y cancela: **Iniciar** pide «un CSV evaluado», deja la referencia y su aviso sintético, y quita «CSV de origen». Recupera el evaluado por el selector, deja solo espacios en la referencia y cancela: **Iniciar** pide «un CSV de referencia», conserva el evaluado exacto y quita el aviso sintético. Con ambos campos vacíos pide «los CSV de referencia y evaluado». En los casos individuales no aparecen resultados. Por código, el retorno de `EjecutarComparacion` ocurre antes de preparar archivos e iniciar la corrutina; el campo vacío llega a `""` y no toma el valor anterior (`ComparadorSesionesMoCap.cs:94–127,235–307`; `tests/VerificarPerfilEjercicio.cs:333–387`).
- **Reselección y homónimos.** Al reescribir el nombre de la referencia del perfil vuelve el aviso sintético y DTW analiza la captura exacta; el resultado indica «Referencia sintética de demostración». El banco elige otros CSV con los mismos nombres desde una carpeta distinta y vuelve a cancelar ambos selectores: persisten las rutas absolutas. El DTW de esos sustitutos da 100 % solo en codo, sin aviso sintético. Escribir después solo el nombre del evaluado usa el CSV de `Registros_MoCap` y cambia el resultado. Recargar Comparación y entrar desde Inicio tampoco recupera la captura anterior (`tests/VerificarPerfilEjercicio.cs:390–455`).
- **Límite de interacción.** La prueba cambia `TMP_InputField.text`, ejecuta el `onClick` normal de los botones y simula solo el resultado del selector (ruta o cancelación) en la copia aislada. No automatiza el teclado del campo ni abre la ventana nativa. El DTW con archivos válidos sí usa el subproceso de Python.

## Hallazgo resuelto: etiquetas X/Y/Z en Cambio de ejes

El delta de escena frente a la revisión inicial cambia solo los anclajes y posiciones de los tres rótulos de `HeaderGlobal` (`EscenaCapturaMoCap.unity:6472–6479,6858–6865,8520–8527`). Cada etiqueta usa ahora el mismo anclaje que su desplegable y su mismo centro X. Con `y=51,6943` para el rótulo y `y=−28` para el control, el espacio entre ambos queda fijo en unidades de canvas. Se mantienen **Expand**, los tamaños, los selectores y las acciones.

| Resolución | Centros X/Y/Z de etiquetas y desplegables (px) | Separación vertical (px) |
|---|---:|---:|
| 640 × 480 | 93,67 / 247,67 / 401,67 | 1,25 |
| 1536 × 864 | 224,80 / 594,40 / 964,00 | 2,99 |
| 3840 × 1080 | 281,00 / 743,00 / 1205,00 | 3,74 |

Recalculé la geometría con los valores serializados, incluida la escala local de 2,75 de los desplegables: su ancho en 32:9 es 440 px (160 es el `sizeDelta`). En las tres resoluciones el título queda encima de las etiquetas y el listado queda debajo de los desplegables, con separación. El banco verifica que cada rótulo quede centrado y dentro del intervalo horizontal de su selector y que los siete rectángulos (tres rótulos, tres selectores y **Aplicar a todos**) queden dentro de la pantalla y sin solapamientos. A 640 × 480 lo verifica también con los rectángulos reales del Game View y el raycast alcanza los cuatro controles activos e interactuables. A 1536 × 864 y 3840 × 1080 la evidencia de accesibilidad es geométrica (`tests/VerificarPerfilEjercicio.cs:519–601,615–627`).

## Hallazgo previo fuera de alcance

- **Baja, previa — Los dos botones «Elegir CSV» se cruzan en Comparación a 32:9.** En `EscenaComparacion.unity:434–453,567–586,717–735`, el propio canvas ya usaba Expand en H-013. A 3840 × 1080, el selector de evaluado ocupa `x=1307–1883`, el de referencia `x=1623–2189`, ambos en `y≈749–830`: se cruzan unos 261 px. Las zonas no compartidas y los centros quedan separados; los campos de texto tampoco se cruzan. Es una proyección, no una prueba de clic, y la escena es idéntica a la de la revisión de H-013.

## Alcance del diff

Comparé con la copia de la revisión independiente de H-013 (`%LOCALAPPDATA%\Temp\opencode\H009-bbd70b78\Proyecto MoCap`) y con la revisión inicial de H-014 (`H009-5cc80533\Proyecto MoCap`). El botón y el resumen, la transferencia del perfil y las otras escenas pertenecen a H-013. El cambio a Expand, los anclajes de las tres etiquetas, la lógica de selección, la documentación y las ampliaciones del banco corresponden a H-014. En el ajuste tras la revisión solo cambian los tres `RectTransform` de la escena y la prueba de layout; los scripts de navegación y comparación conservan el comportamiento ya revisado. Los cambios locales de URP (espacios finales) y Quality (`antiAliasing` de 2 a 0) ya estaban en la copia de H-013. `BorradorSesion.unity` y su `.meta` son locales y el banco los excluye. `git diff --check` pasó al excluir los dos archivos locales con modificaciones; no hay cambios en firmware ni en el gestor de presets.
