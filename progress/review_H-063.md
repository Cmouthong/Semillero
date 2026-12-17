# H-063 · Revisión independiente R3

## Veredicto final: aprobado

La evidencia de la [verificación final del líder](impl_H-063.md#verificación-final-del-líder) satisface la condición pendiente de la revisión. El banco aislado de Unity 6000.5.8f1 devolvió 0 y la suite `python -B tests/verificar_analizador.py --ejecutable <candidato>` pasó según el informe del líder.

Se cotejaron los artefactos en `%LOCALAPPDATA%\Temp\opencode\H009-592abe63`:

- `trabajo-comparacion.log:333,472`: pasan el lector H-063 (incluida la salida ausente o dañada) y el respaldo Python. Los logs de Comparación tienen el marcador de la vista en 640×480, 1536×864 y 3840×1080.
- `comparacion-640x480.log:1458,1487,1515`: pasan Resultados con Python y con el auxiliar actual, incluido el informe desplazable, y la compatibilidad con el auxiliar anterior H-062.
- `movimiento-h063-actual.txt` y `movimiento-h063-python.txt` muestran DTW de 38.77 %, pausa de 0.250 s, amplitud de 40° en ambos codos, diferencia bilateral de 7° con cobertura `5/5` y cadera no disponible `0/5`. Identifican el CSV evaluado y el alcance descriptivo. `auxiliar-anterior/informe-con-tempo.txt` conserva DTW y pausa y avisa que las métricas H-063 no están disponibles.

Se recomienda el cierre de H-063. Los dos jobs de CI del cambio final siguen siendo requisito de fusión. No se repitió el banco; no se acreditan montaje, mediciones físicas ni instalador.

## Revisión de las correcciones · Antecedente

**Correcciones aprobadas. Veredicto de entrega: rechazado por evidencia pendiente.** Quedan resueltos los dos hallazgos residuales y no se encontraron regresiones en el alcance revisado. Para cerrar H-063 solo falta incorporar la evidencia del líder: importación y compilación, banco aislado de Resultados con respaldo Python y auxiliares anterior y actual, y suite del ejecutable candidato. La última adenda de `progress/impl_H-063.md` aún registra esas pruebas como pendientes.

| Comprobación | Evidencia |
|---|---|
| Diferencia nula incompatible | `MovimientoSesion.cs:166–179` conserva la separación mínima de intervalos y añade como cota el mayor desfase entre extremos correspondientes dividido por las filas. Las regresiones .NET descartan 0° con rangos `[10,50]` y `[17,57]`, y cuando difiere solo el mínimo o solo el máximo. Cualquiera de esos extremos observados obliga a una diferencia positiva en al menos una fila. La tolerancia sigue siendo `1e-9°`. |
| Metadato `__type` inesperado | `MovimientoSesion.cs:77–83` verifica los atributos XML de la raíz y todos los descendientes. El banco descarta `__type` en la raíz y dentro de una serie; una prueba independiente también lo descartó en un par con la clave escapada. Las claves canónicas con nombre directo (`Codo`) o mapeado mediante `item` (`Codo_Der(deg)`) siguieron resolviendo. |
| Casos factibles y conservación de H-062/DTW | Pasó `dotnet run --project tests/ContinuidadToma.csproj --artifacts-path <temporal>` con SDK 11.0.100. Aceptó simetría de 0°, diferencia válida con rangos disjuntos, redondeo binario y cuatro filas con pausa de 0.250 s. Una segunda prueba enlazada a las fuentes reales calculó los extremos, amplitudes y medias de 729 combinaciones de tres filas (`0.1`, `0.3` y `0.6` en ambos lados) y las aceptó todas. Los descartes conservaron exactamente el informe previo, DTW, importancias y fases H-062. |

Pasaron `.\init.ps1 -RequireUnity` y `git diff --check` acotado a H-063. Se contrastó la última adenda con las fuentes y el diff; la corrección se aplica solo al lector H-063 y no modifica el analizador Python ni el lector H-062. Para cálculo, cobertura y compatibilidad CSV se conserva la evidencia Python de las revisiones anteriores. Se eliminaron los temporales propios .NET. No se repitieron el Editor ni los auxiliares. Mantener `in_progress` hasta registrar esa evidencia; los dos jobs de CI del cambio final siguen siendo requisito de fusión.

## Segunda revisión · Antecedente

**Rechazado.** Los cuatro casos que motivaron la revisión inicial ya se descartan. La cota bilateral aún permite publicar 0° con rangos incompatibles con una diferencia nula. Este hallazgo es independiente del banco de Unity y los auxiliares a cargo del líder.

### Correcciones comprobadas

- Pasaron `.\init.ps1 -RequireUnity`, `git diff --check` acotado a H-063 y `dotnet run --project tests/ContinuidadToma.csproj --artifacts-path <temporal>` con SDK 11.0.100. Los casos nuevos de la suite rechazan la coma final en objeto y arreglo, un segundo objeto, un cero inicial y un separador no JSON. Aceptan escapes, exponentes y espacios válidos. La validación sintáctica solo se aplica a la línea H-063.
- El validador sintáctico coincidió con `System.Text.Json.JsonDocument` en 25.007 casos en .NET: cinco controles, 25.000 mutaciones deterministas con profundidad acotada y dos cadenas de 48.000 caracteres, una truncada.
- En una prueba independiente, un proyecto .NET temporal enlazado a las fuentes reales llamó a `SalidaAnalizadorDtw.Interpretar`. Rechazó la coma final, el objeto adicional, la diferencia de 180° con máximo de 47°, la diferencia de 7° con rangos `[10,50]` y `[60,100]`, y cuatro límites de fase en tres filas. En cada rechazo quedaron iguales el informe previo, DTW (80 %), importancias y fases. El control con cuatro filas y pausa de 0.250 s conservó tres fases y publicó 7°. La suite también pasó el caso de redondeo binario cerca de la cota.
- Pasaron `python -B tests/verificar_repeticiones.py`, `python -B tests/verificar_contrato.py` y `python -B tests/verificar_analizador.py`, con datos y dependencias de prueba aislados. En otra prueba, el lector .NET aceptó 100 cargas generadas por `analizar_sesion` desde CSV sintéticos con distintos ángulos y coberturas; 50 tenían pausa y cuatro filas inclusivas. Todas conservaron el DTW y el número esperado de fases.

### Hallazgos de la segunda revisión

1. **Media · Falsa diferencia nula.** En `Tesis Unity/Assets/Scripts/MovimientoSesion.cs:164–171`, la cota inferior cae a cero cuando se solapan los rangos, aunque sus extremos observados difieran. Reproducción: usar el control válido de tres filas y rangos `[10,50]` y `[17,57]`; cambiar únicamente `"diferencia_media":7` por `"diferencia_media":0`. El lector acepta el bloque y muestra 0.00°. La fila que dio 10° a la izquierda tuvo al menos 17° a la derecha, por lo que ya aporta 7° a la suma y la media no puede ser inferior a `7/3°`. Se puede reforzar la cota conservadora usando las diferencias entre mínimos y entre máximos observados, divididas por el número de filas. Conservar un control simétrico con extremos iguales y construir el caso de redondeo a partir de filas realizables: el ejemplo actual con `[10.1,50.1]` y `[60.2,100.2]` tampoco puede promediar 10.1° en tres filas, pues la fila con 10.1° a la izquierda aporta por sí sola al menos 50.1°.
2. **Baja · El lector acepta un campo fuera del esquema.** En `Tesis Unity/Assets/Scripts/ResultadoComparacion.cs:151–154,169–175` y `MovimientoSesion.cs:87–95`, anteponer `"__type":"extra",` al objeto H-063 válido sigue produciendo `TieneInformeMovimiento == true`. `JsonReaderWriterFactory` convierte ese miembro en atributo XML y el recuento de elementos no lo detecta. El resultado nominal no cambia; queda una excepción al contrato que enumera los campos de cada estado.

Mantener H-063 en curso y repetir la revisión negativa. La validación del Editor y de los auxiliares se dejó al líder; no se ejecutaron ni el Editor ni el empaquetado en esta revisión. Se eliminaron los temporales .NET, Python y Matplotlib.

## Revisión inicial · Antecedente

**Veredicto: rechazado.** La segmentación, los cálculos y la ruta compatible pasan las pruebas de fuente. El lector de Resultados admite cargas H-063 mal formadas y valores incompatibles con el propio ciclo. No falta solo el banco: también hay que corregir el lector y volver a revisar.

Alcance: `feat/H-063-rom-simetria` desde `79dd350`, contrastada con los criterios originales de `feature_list.json`, `progress/impl_H-063.md`, el diff sin preparar (índice vacío) y los archivos nuevos `MovimientoSesion.cs` y su `.meta`. Se excluyeron render, `QualitySettings`, `BorradorSesion.unity` y su `.meta`, `.agents/skills` y `skills-lock.json`. Los criterios de aceptación no cambiaron.

### Evidencia por criterio

| Criterio original | Resultado y límite |
|---|---|
| ROM por repetición, diferencia bilateral y series ausentes sin inventar valores | En `analizar_repeticiones.py`, el mismo índice de retorno de H-062 cierra el ciclo; `slice(base, indice + 1)` incluye ambas filas de borde. Las series se leen junto al tiempo y la principal, y cada par cruza los dos lados por fila. En una prueba diferencial independiente de 200 sesiones sintéticas se cotejaron 3.071 ciclos contra H-062 en `79dd350` y un cálculo directo con `inicio <= tiempo <= fin`: tempo, recuentos, extremos y diferencias coincidieron. La suite verifica dato inválido en el límite, dato inválido fuera del ciclo, columnas duplicadas, filas cortas, no finitos y fuera de dominio. La cadera publicada conserva su ROM propio y ninguna cadera agregada sustituye un lado. |
| Simétrico, asimétrico, unilateral y DTW intacto | `python -B tests/verificar_analizador.py` pasó con diferencia de 0° en simetría, 7° con ambas amplitudes de 40°, unilateral con cobertura `0/3` del par, e instantes irregulares sin ponderación por tiempo. Con el mismo par, activar la integración conserva similitud e importancias; cambiar la referencia modifica DTW y no el bloque H-063. El caso de 40 ciclos conserva el tempo aunque se omita H-063 por presupuesto. Sin integración siguen las cuatro claves H-061. `verificar_repeticiones.py` y `verificar_contrato.py` pasaron con los cinco perfiles H-062, cuatro CSV emitidos por C# y CSV legados. |
| Reporte y Resultados descriptivos, con procedencia y cobertura | La suite verifica el texto de consola. El recorrido estático muestra que `ComparadorSesionesMoCap` añade el nombre y la procedencia del CSV evaluado al informe desplazable y avisa cuando falta H-063. La suite .NET confirma la reconstrucción del texto, unidades, motivos, cobertura y límites descriptivos; conserva informe, tempo y DTW en los casos inválidos probados y lee salidas anteriores. Las pruebas adicionales de abajo muestran que el descarte no cubre todas las cargas inválidas. La presentación y el desplazamiento a 640 × 480 aún necesitan evidencia del Editor. |

### Hallazgos

1. **Media · Se muestra H-063 con JSON mal formado.** `Tesis Unity/Assets/Scripts/ResultadoComparacion.cs:151–152,167–179` usa el lector JSON/XML, que en .NET 11 acepta una coma final y puede dejar otro objeto sin leer. Con una línea H-063 válida como control, sustituir su `}` final por `,}` o añadir `{}` al objeto completo mantiene `TieneInformeMovimiento == true`. Se reprodujo llamando a `SalidaAnalizadorDtw.Interpretar` desde un proyecto temporal enlazado a las fuentes reales, con un `__JSON_DATA__` válido e independiente. En ambos casos siguieron disponibles el DTW de 80 y el tempo de dos fases, pero también se mostró un ROM que el contrato exige descartar. La prueba existente con `{` sí pasa. Validar una única carga JSON completa antes de interpretar su esquema y fijar ambos casos en la regresión.
2. **Media · Se muestran métricas incompatibles con las series o con H-062.** En `Tesis Unity/Assets/Scripts/MovimientoSesion.cs:51–57,94–107` pasan dos mutaciones del mismo ensayo .NET: (a) cambiar de 7° a 180° la diferencia del codo con rangos completos `[10,50]` y `[17,57]`; ninguna fila puede diferir más de 47°, pero el informe muestra 180°; (b) dejar `muestras: 3` y usar tempo válido con ida `0–0.125 s`, pausa `0.125–0.375 s` y vuelta `0.375–0.500 s`; esos cuatro límites distintos son muestras observadas de H-062 y no caben en tres filas inclusivas. Ambas cargas mantienen `TieneInformeMovimiento == true`. Contrastar la diferencia publicada con los extremos posibles de ambos lados y el mínimo de filas con los límites de fase, sin recalcular ni alterar H-062 o DTW.

### Checkpoints y recomendación

- Pasaron `.\preparar_desarrollo.ps1 -DryRun` (avatar original presente), `.\init.ps1 -RequireUnity` al inicio y al cierre (cinco pruebas y preflight), `dotnet run --project tests/ContinuidadToma.csproj --artifacts-path <temporal>` con SDK 11.0.100, las cinco suites Python (`verificar_analizador`, `verificar_repeticiones`, `verificar_contrato`, `verificar_wiki`, `verificar_referencias`), el análisis sintáctico de `tests/run_perfil_ejercicio.ps1` y `git diff --check` acotado a H-063. Se revisaron los archivos nuevos fuera del diff, las referencias y el alcance; se eliminaron los temporales propios de .NET, Python y Matplotlib. Las advertencias de hardware del preflight no afectan esta prueba sintética.
- Pendiente en el líder: importar y compilar en Unity, ejecutar el banco aislado de Resultados con respaldo Python y auxiliares anterior y nuevo, y verificar la suite `--ejecutable` del candidato. Esta revisión no abrió el Editor ni empaquetó binarios. No se hicieron mediciones físicas; los resultados describen ángulos del avatar.
- Mantener H-063 `in_progress` hasta corregir y repetir la revisión negativa y aportar la evidencia del banco y de ambos auxiliares. Los dos jobs de CI del cambio final quedan para la PR antes de fusionar.
