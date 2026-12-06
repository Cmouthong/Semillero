# H-014 — Captura ultrapanorámica y deselección de CSV

## Cambios

- `Tesis Unity/Assets/Scenes/EscenaCapturaMoCap.unity`: el `CanvasScaler` usa **Expand**, que aplica el menor factor de escala entre ancho y alto. En 32:9 limita la escala por alto y mantiene el espacio vertical entre **Reiniciar**, **Grabar**, **Cambiar EJES** y el resumen; en 1536 × 864 y 640 × 480 conserva la escala previa. Se mantienen los anclajes y el diseño de la escena.
- `Tesis Unity/Assets/Scripts/ComparadorSesionesMoCap.cs`: el campo visible determina la selección. Al borrarlo, se limpia su valor de ejecución; **Iniciar** identifica el campo faltante (o ambos) antes de preparar archivos o lanzar DTW. Cancelar **Elegir CSV** conserva ambas selecciones. La ruta absoluta sigue distinguiendo CSV homónimos, y el aviso sintético se actualiza al quitar, sustituir o volver a elegir la referencia del perfil.
- `Tesis Unity/Documentacion/Perfiles de ejercicio.md`: documenta borrar el texto del campo y cancelar el selector.
- `tests/VerificarPerfilEjercicio.cs` y `tests/run_perfil_ejercicio.ps1`: el banco verifica los controles en pantalla, solapamientos y raycasts, y comprueba deselección, cancelación, reselección y reemplazo. Inyecta el retorno del selector en la copia aislada para probar los callbacks reales de escena sin abrir el diálogo modal. Excluye las escenas locales de borrador de la copia.

## Verificación

- `.\init.ps1 -RequireUnity`: preflight inicial y de cierre verdes, con ambas suites PowerShell.
- `git diff --check` pasó en los archivos de la tarea.
- Banco `.\tests\run_perfil_ejercicio.ps1 -PythonPath "$env:LOCALAPPDATA\Temp\opencode\H006-c3e644ed\python"` (límite de 700 s, Unity 6000.5.8f1, importación y compilación en copia aislada): **PASS perfiles** y **PASS reinicio**. Logs en `%LOCALAPPDATA%\Temp\opencode\H009-5a59b83d`: layout en `perfiles.log:1921,1936,1951`, deselección y reselección en `perfiles.log:1999`, resultados finales en `perfiles.log:3085` y `reinicio.log:739`. Se conservó la indicación de elegir una referencia al venir de una captura manual; la prueba de perfil inválido comprueba el nuevo mensaje de ambos campos vacíos y después el de solo la referencia.
- Proyección de los rectángulos de Captura, coordenadas verticales en píxeles desde el borde inferior:

  | Resolución | Reiniciar | Grabar | Cambiar EJES | Resumen |
  |---|---:|---:|---:|---:|
  | 640 × 480 | 427,55–467,12 | 370,88–410,45 | 262,22–301,78 | 167,67–252,33 |
  | 1536 × 864 | 738,12–833,08 | 602,12–697,08 | 485,32–580,28 | 258,40–461,60 |
  | 3840 × 1080 | 922,65–1041,35 | 752,65–871,35 | 606,65–725,35 | 323,00–577,00 |

- `python .\tests\verificar_analizador.py` con `PYTHONPATH` en `%LOCALAPPDATA%\Temp\opencode\H006-c3e644ed\python` y `MPLBACKEND=Agg`: `PASS` (DTW de perfiles y ejemplos, CSV legado, gráficas, JSON y errores de entrada).

La comprobación de Game View fue a 640 × 480: los cuatro botones recibieron el puntero y **Comparar esta sesión** recibió el foco y abrió Comparación mediante `submit`. Las otras dos resoluciones se comprobaron por proyección de los `RectTransform` y del `CanvasScaler`. En Comparación se ejecutó DTW con los archivos seleccionados; para cancelar y elegir se simuló únicamente el retorno del selector nativo. Sin build ni hardware.

## Ajuste de los ejes globales después de la revisión

- `Tesis Unity/Assets/Scenes/EscenaCapturaMoCap.unity`: las etiquetas **EJE X/Y/Z** comparten el anclaje y el centro horizontal de sus desplegables en `HeaderGlobal`. La separación vertical es fija y conserva la altura del diseño a 1920 × 1080. Se mantienen la resolución de referencia, las dimensiones de etiquetas y desplegables, la escala y las acciones.
- `tests/VerificarPerfilEjercicio.cs`: proyecta los rectángulos a 640 × 480, 1536 × 864 y 3840 × 1080, incluida la escala local de cada desplegable. Verifica que cada etiqueta esté centrada sobre su selector, que todos estén en pantalla y que sus rectángulos y el de **Aplicar a todos** no se solapen. En Game View a 640 × 480, el raycast alcanza los tres desplegables y **Aplicar a todos**.
- Banco de perfiles con el mismo `PythonPath` y 800 s de timeout: **PASS perfiles** y **PASS reinicio**. En `%LOCALAPPDATA%\Temp\opencode\H009-651edfcf`, `perfiles.log:2344,2360,2376,2392` registra los centros X/Y/Z coincidentes en Game View y en las tres proyecciones; a 3840 × 1080 son `281/743/1205 px`. Resultados finales en `perfiles.log:3169` y `reinicio.log:740`. Preflight inicial y de cierre (`.\init.ps1 -RequireUnity`) y `git diff --check` verdes.
