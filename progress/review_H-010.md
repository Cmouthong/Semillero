# H-010 — Revisión independiente

## Revisión final — lectura de ángulos como texto

**Veredicto final:** `aprobado`. **Recomendación:** `done`. Los dos hallazgos históricos quedaron resueltos; no quedan hallazgos abiertos para H-010.

- **Regresión de 32 769 muestras, pandas 2.3.0.** Repetí el archivo de 22 columnas descrito abajo. La fuente anterior (`H010-bool-47378ee3`) volvió a emitir código 0 y `100 %` falso en cadera y rodilla. La fuente actual devuelve código 1, diagnóstico de ángulos no numéricos o no finitos y ningún JSON, en ambos órdenes. Si la cadera no se usa, el mismo archivo da `100 %` con solo la rodilla. En `comparar_sesiones.py:58–66,89–102`, `dtype=str` se aplica a los encabezados angulares reconocidos, y `pd.to_numeric` se aplica únicamente a los canales que realmente alimentan la comparación.
- **Compatibilidad.** El caso válido volvió a dar `100 %` en ambos órdenes, con un solo canal de cadera y las dos rodillas. Los casos mixtos y parciales conservaron el agregado, ambos lados o solo el lado común según correspondía, incluso con booleanos o valores no finitos en canales sin usar. Dos legados, uno sin tiempo y el otro con metadatos, conservaron `0`, `1` y notación científica como valores válidos. Los CSV de entrada quedaron idénticos byte a byte. En una lectura instrumentada, `Tiempo(s)`, `SinCargaExterna`, Euler, texto auxiliar y un encabezado `(deg)` no reconocido conservaron los valores y tipos inferidos por pandas sin `dtype`; las gráficas conservaron el tiempo numérico en el eje horizontal.
- **Datos inválidos.** `True`, `NaN`, `inf`, `-Infinity` y una celda vacía en el agregado seleccionado dieron código 1, diagnóstico y ningún JSON. Un infinito en un lado que alimenta el promedio también se rechazó. La suite pasó las pruebas de comparación bilateral, booleanos en dos muestras, archivos legados y la transición de bloque.
- **Verificación.** `python -B .\tests\verificar_analizador.py` con `PYTHONPATH=%LOCALAPPDATA%\Temp\opencode\H006-c3e644ed\python` y pandas 2.3.0: `PASS`. `.\init.ps1 -RequireUnity`: código 0 al inicio y al cierre, dos suites PowerShell y preflight verdes, una feature `in_progress`; solo advertencias de entorno.
- **Auxiliar nuevo.** `%LOCALAPPDATA%\Temp\opencode\H010-texto-714416c7\codigos python\analizador_mocap_dtw.exe`, SHA-256 `791B1DC2745F3B9F45FB686B678A7D62D18C002E0315246DF7873FD799E28681`. En copia aislada, sin `PYTHONPATH`, el caso original numérico dio código 0, `100 %`, un agregado y dos rodillas, y cuatro PNG. El caso largo con cadera usada dio código 1, diagnóstico y ningún JSON; con solo la rodilla común dio código 0, `100 %` y únicamente la rodilla. La suite completa se verificó en fuente; las pruebas del auxiliar fueron focalizadas.
- **Unity.** No se repitió la prueba anterior de las barras: la escena, el comparador, el gráfico, el asset y la referencia de Peso muerto conservan los mismos hashes de la copia que pasó la integración. La fuente actual conserva las claves JSON y el aviso del promedio comprobados allí. Sin pruebas de hardware ni build distribuible.

## Segunda revisión — evidencia histórica

**Veredicto de esa revisión:** `rechazado`. **Recomendación de entonces:** `blocked`. La corrección cerraba el caso original de dos filas, pero un CSV suficientemente largo todavía podía convertir los mismos valores no numéricos en un `100 %` falso.

**Media — La inferencia por bloques puede convertir `True` en el entero `1` antes de que se validen los ángulos.** `comparar_sesiones.py` lee ambos CSV con `pd.read_csv` y luego `convertir_angulos` inspecciona los tipos ya inferidos. Con pandas 2.3.0, el primer bloque booleano y el siguiente numérico pueden dejar la columna con `dtype=object` y enteros en ambos bloques. En ese punto `isinstance(valor, (bool, np.bool_))` ya no distingue un `True` del CSV de un `1` legítimo. Para reproducir:

1. Generar un CSV bilateral de 22 columnas y 32 769 muestras: `Tiempo(s),Cadera_Izq(deg),Cadera_Der(deg),Rodilla_Izq(deg)` más 18 columnas Euler con `0`. Usar `True` para la cadera izquierda en las primeras 32 768 muestras y `15` en la última; cadera derecha `30` y rodilla `40` en todas. A 60 Hz equivale a unos nueve minutos.
2. Compararlo con un CSV con los mismos tiempos y rodilla, y `Cadera(deg)` de `15.5` en las primeras 32 768 muestras y `22.5` en la última.
3. `python comparar_sesiones.py bilateral.csv promedio.csv` con pandas 2.3.0 lee como `1` de tipo `int` la primera muestra de cadera izquierda y como `15` la última, con un `DtypeWarning`. Tanto la fuente anterior como la corregida devolvieron código 0 y JSON con `100 %` global, de cadera y de rodilla. El auxiliar nuevo sí devolvió código 1 y el diagnóstico esperado, sin JSON.

En una comprobación aislada con pandas 2.3.0, leer con `low_memory=False` conservó `'True'` como texto y el analizador devolvió el diagnóstico esperado, sin JSON. Conviene evitar la pérdida de los valores originales al leer el CSV y cubrir esta transición de bloque con una regresión. El fallo afecta al recorrido que invoca `python.exe` cuando no hay auxiliar.

### Verificaciones repetidas

- Con la fuente anterior a la corrección (`H009-ad4d4063`), el caso histórico de dos filas volvió a dar código 0 y `100 %` falso. Con la actual, ambos órdenes y cualquiera de los dos lados booleanos dan código 1 con «no numéricos o no finitos», sin JSON ni traceback. También se rechazó un booleano usado directamente como lado o como `Cadera(deg)`. La conversión aislada de una serie `object` rechazó `bool`, `np.bool_` y texto booleano, y conservó `0`, `1` y texto numérico.
- La fuente actual dio `100 %` en ambos órdenes del caso válido, con un solo promedio y dos rodillas. Un booleano en una cadera no seleccionada dejó comparar la rodilla sola o el lado opuesto común; un promedio booleano no utilizado dejó comparar ambos lados. Dos CSV legados, con y sin `SinCargaExterna`, dieron `100 %` con una sola cadera y la rodilla común. Se comprobó que los CSV quedaran idénticos byte a byte.
- `python .\tests\verificar_analizador.py` con `PYTHONPATH=%LOCALAPPDATA%\Temp\opencode\H006-c3e644ed\python`: `PASS` (pandas 2.3.0). `.\init.ps1 -RequireUnity`: código 0, dos suites PowerShell y preflight verdes, una feature `in_progress` y solo advertencias de entorno.
- Auxiliar nuevo `%LOCALAPPDATA%\Temp\opencode\H010-bool-47378ee3\codigos python\analizador_mocap_dtw.exe`, SHA-256 `D9420E5ED2E6947E879B22AEB0BAB09D55F9C4C0D2E2ED94E959BB5F172D5799`: en copia aislada y sin `PYTHONPATH`, el caso numérico dio `100 %`, tres claves y cuatro PNG; el booleano de dos filas devolvió código 1 con diagnóstico y sin JSON. No se repitió la suite completa con este binario.
- Se conserva la comprobación anterior de Unity: la escena, el comparador, el gráfico, el asset y el CSV de Peso muerto son idénticos byte a byte a la copia que pasó la prueba de barras. En la fuente corregida, los dos órdenes válidos conservaron las claves del contrato JSON y el aviso del promedio. No se repitió Unity, no se usaron puertos ni el sensor #4 y no se generó un build distribuible.

## Primera revisión — evidencia histórica

**Veredicto anterior:** `rechazado`. **Recomendación anterior:** `blocked` hasta que el promedio derivado rechace valores booleanos como ángulos. El caso original, la selección de canales y la compatibilidad con CSV numéricos pasaron.

### Hallazgo original

**Media — El nuevo promedio convierte ángulos booleanos en valores numéricos y emite una similitud normal.** En `Tesis Unity/codigos python/comparar_sesiones.py:64–71`, `pd.read_csv` infiere una columna con `True`/`False` como booleana, `pd.to_numeric` conserva ese tipo y la división convierte los valores en `0.5` y `0`. La comprobación de finitud de las líneas 90–98 recibe un promedio ya numérico. Se reproduce con estos dos CSV:

```csv
Tiempo(s),Cadera_Izq(deg),Cadera_Der(deg),Rodilla_Izq(deg)
0,True,50,40
1,False,60,70
```

```csv
Tiempo(s),Cadera(deg),Rodilla_Izq(deg)
0,25.5,40
1,30,70
```

`python comparar_sesiones.py bilateral.csv promedio.csv` y `analizador_mocap_dtw.exe bilateral.csv promedio.csv` devuelven código 0, gráficas y `100 %` tanto global como para cadera y rodilla. La versión previa salía con código 1 sin puntuación (fallaba en `np.isfinite`). La guía operativa promete rechazar los ángulos no numéricos. Validar los dos lados que alimentan el promedio antes de operar, incluyendo el tipo booleano inferido, y exigir código 1 con el mismo diagnóstico que para texto o `NaN` y sin JSON.

### Evidencia funcional

- **Caso original de H-009.** Referencia: cadera izquierda `10,20` y derecha `50,60`; evaluación: `Cadera(deg)` `30,40`; ambas rodillas, `40,70` en ambos archivos. La fuente previa, de `%LOCALAPPDATA%\Temp\opencode\H009-a6257dbc\Proyecto\codigos python`, reprodujo `50 %` global (`0 %` por lado y `100 %` por rodilla). La fuente actual dio `100 %` en ambos órdenes: el JSON contiene exactamente `Cadera(deg)`, `Rodilla_Izq(deg)` y `Rodilla_Der(deg)`. Se generan tres PNG individuales y el consolidado; el reporte indica que no hay resultado por lado. Al evaluar `50,60` como promedio en vez de `30,40`, dio `0 %` en cadera y `66,67 %` global, confirmando que cadera pesa una vez.
- **Bilateral y legado.** Con ambos lados disponibles se conservaron los dos resultados incluso con una columna agregada adicional sin datos válidos: al cambiar solo la cadera derecha, izquierda dio `100 %`, derecha `0 %` y ambas rodillas `100 %` (`75 %` global). Dos CSV antiguos con `Cadera(deg)` conservaron un solo resultado de cadera. La prueba comprobó que los archivos quedaran idénticos byte a byte.
- **Parciales y mixtos.** Con un solo lado común y sin promedio comparable, se conserva ese lado; con lados opuestos o con agregado frente a un único lado, solo se comparan las otras articulaciones realmente comunes. Sin ninguna columna comparable, el analizador da el diagnóstico correspondiente, sin JSON. Si ambos archivos ofrecen promedio explícito, se usa una vez aunque cada uno traiga un lado distinto. También se elige el promedio cuando un archivo lo declara junto a un lado y el otro aporta ambos lados; si el otro solo aporta ese mismo lado, se compara el lado común.
- **Datos inválidos ordinarios.** Sin muestras, `NaN` en un canal comparado, texto o infinito en un lado utilizado para derivar el promedio, e infinito en un lado bilateral seleccionado se rechazan sin JSON. Un valor inválido en un canal no comparado no impide la comparación de los canales válidos comunes. El hallazgo anterior es una excepción a este comportamiento.

### Alcance y verificación

- `.\init.ps1 -RequireUnity`: preflight y dos suites PowerShell verdes al iniciar y al cerrar; el hardware ausente solo produjo advertencias. Hubo como máximo una tarea `in_progress`. No hay cambios en firmware, presets ni referencias históricas.
- `python .\tests\verificar_analizador.py` con `PYTHONPATH=%LOCALAPPDATA%\Temp\opencode\H006-c3e644ed\python`: `PASS`. La suite incluye el catálogo bilateral, ambos órdenes del caso agregado, CSV legados, errores, JSON y PNG. Las variantes adicionales de esta revisión se ejecutaron con CSV temporales.
- `%LOCALAPPDATA%\Temp\opencode\H010-aux-3203e35c\analizador_mocap_dtw.exe` (SHA-256 `575C5C31C9A54198F913C50CB0065D062574F7978E5258957C35CD5CDF6B82E8`): la suite completa con `--ejecutable` se interrumpió al alcanzar 480 s, sin resultado final. Ambas invocaciones directas del caso original dieron código 0, `100 %` global y solo el agregado de cadera y las dos rodillas. El mismo binario reprodujo el hallazgo de booleanos.
- Comparado con la copia de H-009, `GraficoSimilitudMoCap.cs` ya tenía la fila `Cadera` y muestra solo las filas con puntuación. `ComparadorSesionesMoCap.cs:379–383` entrega las claves del JSON y los destacados del perfil. El cambio de `Peso muerto.asset:51–54` añade `Cadera(deg)` al destacado y conserva los dos lados y el enlace al CSV bilateral. También se documentó el promedio en `Tesis Unity/Documentacion/manual_calculo_angulos_y_ia.md`.
- **Unity 6000.5.8f1:** `PASS` y código 0 en una copia limpia, en modo por lotes (`%LOCALAPPDATA%\Temp\opencode\H010-review-unity-8c57020f\h010.log`). Se abrió `EscenaComparacion`, se precargó la referencia del asset de Peso muerto y se ejecutó la corrutina del comparador, con el subproceso Python real. Contra el CSV agregado equivalente, apareció una sola barra dorada `Cadera` con `100 %`, se ocultaron ambas laterales y el reporte mostró el aviso. Contra el CSV bilateral aparecieron las dos barras laterales doradas y se ocultó la agregada. La prueba comprobó el estado de la UI en el Editor sin inspección visual, sin abrir puertos, sin usar el sensor #4 y sin generar un build distribuible.
- El cambio de los dos codos del CSV de banca plana y su aserción pertenecen a H-011. Los cambios de recencia en `Conexion.cs`, `GrabadorDatosCSV.cs`, `Mostrar_dato.cs` y las pruebas de pérdida de telemetría pertenecen a H-012. Se verificaron esos límites comparando las copias de H-009 y las sucesivas copias de implementación; quedaron fuera del veredicto de H-010.
