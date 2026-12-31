# Contrato de sesión y análisis — versión 1

**Versión actual: 1.** Este contrato describe qué publica Captura, cuándo dos CSV se pueden comparar mediante DTW y qué devuelve el analizador a Unity. Los valores canónicos viven en [ContratoSesion.cs](../Tesis%20Unity/Assets/Scripts/ContratoSesion.cs) y en [calcular_dtw.py](../Tesis%20Unity/codigos%20python/calcular_dtw.py). La [prueba C#–Python](../tests/verificar_contrato.py) verifica tanto un par interoperable como CSV válidos de Captura que no se pueden comparar entre sí.

Este documento no cambia fórmulas de ángulos, DTW, captura ni la publicación de archivos. Los cálculos geométricos 3D siguen en [GrabadorDatosCSV.cs](../Tesis%20Unity/Assets/Scripts/GrabadorDatosCSV.cs); el significado de las métricas y los límites científicos están en el [manual de cálculo y análisis](../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md).

## Archivo CSV de Captura

- Codificación UTF-8, separador coma, decimal con punto y cultura invariante. La primera línea es la cabecera y cada línea siguiente registra un instante de la toma.
- Columnas en este orden: `Tiempo(s)`, columnas angulares previstas, tres columnas Euler por sensor asignado, `SinCargaExterna` si corresponde, `IdContinuidad` y `ContinuidadV1` en las tomas nuevas.
- `Tiempo(s)` es relativo al inicio de la toma, en segundos, con formato `F3` (tres decimales). Los valores numéricos usan formato `F2` (dos decimales).
- Las columnas se fijan al iniciar según las asignaciones, incluso para los módulos que todavía no transmiten. Una celda vacía en una toma `ContinuidadV1` significa que no hay una medida nueva que respalde el valor. Los Euler requieren una trama nueva que haya producido un cuaternión válido; cada ángulo requiere nuevas orientaciones aplicables en todos los segmentos de los que depende. La trama original se guarda aparte.
- Con señal suficiente para guardar y sin ángulos activos, Captura publica un CSV válido de solo telemetría. Para comparar hacen falta [series angulares comparables en el par](#requisitos-del-par-para-dtw-y-csv-legados).

### Columnas angulares reconocidas

El orden canónico del catálogo es:

1. `Cadera(deg)`
2. `Cadera_Izq(deg)`
3. `Cadera_Der(deg)`
4. `Rodilla_Izq(deg)`
5. `Tobillo_Izq(deg)`
6. `Rodilla_Der(deg)`
7. `Tobillo_Der(deg)`
8. `Hombro_Izq(deg)`
9. `Codo_Izq(deg)`
10. `Hombro_Der(deg)`
11. `Codo_Der(deg)`

Una toma concreta no contiene necesariamente las once: la planificación pura de [EsquemaAngulos](../Tesis%20Unity/Assets/Scripts/ContratoSesion.cs) decide cuáles se escriben según las asignaciones y los huesos existentes:

- Cada lado de la cadera exige señal en pelvis y muslo de ese lado, y que existan los huesos auxiliares de espalda y pierna de ese lado. Si ambos lados cumplen, se escribe el promedio `Cadera(deg)`; si solo cumple uno, se escribe `Cadera_Izq(deg)` o `Cadera_Der(deg)`.
- La rodilla exige señal en muslo y pierna y existencia de pie. El tobillo exige señal en pierna y pie; los dedos no bloquean la columna (si faltan, el cálculo usa la dirección del pie).
- El hombro exige señal en pelvis y brazo y existencia de espalda y antebrazo. El codo exige señal en brazo y antebrazo y existencia de mano.
- Los ángulos son del avatar, en grados. Las fórmulas no forman parte de esta versión extraída.

### Columnas Euler de sensores

Cada sensor incluido aporta un bloque de tres columnas:

```text
<Nombre>Saneado_EulerX(deg),<Nombre>Saneado_EulerY(deg),<Nombre>Saneado_EulerZ(deg)
```

El saneado del nombre es `Trim()`, seguido de sustituir cada espacio por `_` y eliminar cada coma. Las columnas Euler documentan la orientación del sensor y no se usan para DTW. Un cero puede ser una medida real o un relleno heredado; el lector admite archivos antiguos con o sin estas columnas.

### SinCargaExterna

`SinCargaExterna` es una marca opcional; cuando está activa tiene valor `1` en cada fila. Los archivos sin esa columna son válidos. La marca identifica una condición de la sesión; no interviene en el cálculo de DTW ni modifica las fórmulas.

### Continuidad y tramas originales (`.continuidad.tsv`)

`ContinuidadV1` vale `1` en cada fila del CSV nuevo. `IdContinuidad` es un identificador aleatorio de 32 hexadecimales en minúscula, igual en todas las filas. El nombre del compañero es `<base del CSV>.<IdContinuidad>.continuidad.tsv`; su columna `idContinuidad` debe coincidir. Un CSV que no declara ese ID no referencia ningún compañero con este formato. Historial y DTW también admiten un CSV marcado sin ID, como los archivos de prueba tempranos o los CSV que se exportan sin un compañero. Para `ContinuidadV1`, ambos lectores exigen cabecera sin duplicados, ancho exacto, reloj finito, no negativo y no decreciente; las medidas declaradas (ángulos y Euler) deben ser numéricas y finitas o exactamente vacías. Las marcas presentes valen `1`. El legado conserva sus reglas.

El TSV es UTF-8 delimitado por tabuladores, con comillas dobles escapadas por duplicación. Registros: `version` (`1`), `tipo`, `slot`, `mac`, `inicio(s)`, `fin(s)`, `receptor(ms)`, `trama`, `receptorFin(ms)`, `motivo` e `idContinuidad`. Los tiempos del PC son monotónicos, relativos al inicio de la toma, con seis decimales. Los campos no aplicables quedan vacíos.

| Tipo | Contenido |
|---|---|
| `modulo` | Una fila por módulo asignado, aunque no llegue a emitir. |
| `trama` | Una fila por línea decodificable de un módulo asignado que completó el lector entre iniciar y detener; se conserva aun si quedó pendiente o la cola de pose la descartó. Incluye la línea original sin `LF`, la fecha del bloque en que llegó su final y el reloj de receptor cuando existe (incluido cero). Las líneas del mismo bloque comparten la misma fecha de PC. |
| `sin_tramas` | Intervalo de recepción sin entregas del módulo: demora hasta la primera trama, separación de al menos 250 ms entre entregas o pérdida de al menos 250 ms abierta al detener. Los límites se apoyan en las entregas del PC, sin ajustar fechas previas. |
| `corte_receptor` | Inferencia entre dos tramas consecutivas de un módulo en el mismo intento de apertura, cuando el delta `uint` del receptor es de al menos 250 ms y menor de media vuelta del contador. Incluye ambos timestamps de receptor y ambos sellos observados de PC, que pueden ser iguales. No estima instantes dentro del bloque; el contador puede saltar o reiniciarse y no identifica por sí solo la causa de la brecha. |
| `pausa_proceso` | Intervalo de al menos 250 ms entre fotogramas de Captura. Si el lector sigue sondeando, una caída que ocurre durante la pausa permanece como `sin_tramas`. |
| `sin_lectura` / `sin_observacion` | Intervalo de al menos 250 ms entre sondeos del lector, y su intersección con una brecha del módulo, respectivamente. Sin sondeo no se atribuye ese tramo a falta de señal. |
| `omitida_pose` | La línea válida se conserva como `trama`, pero salió de la cola de pose (`saturacion`, `reinicio`, `cierre`) o seguía pendiente cuando se detuvo (`pendiente_al_detener`). No añade otra muestra ni constituye por sí misma un hueco del módulo. |

La telemetría representa lo observado por el Player: un hueco no identifica su origen. El inicio, el último bloque incluido y la detención se ordenan con el mismo bloqueo del lector. Captura prepara ambos archivos, cierra el TSV antes de publicar el CSV y no reemplaza destinos existentes. Si un proceso externo gana el nombre del CSV y mantiene bloqueado el TSV, puede quedar ese TSV huérfano, pero el CSV ajeno no contiene su ID y no puede reclamarlo. El reintento publica un par con otro nombre. Guarda ambos para conservar la telemetría; si renombras el CSV, conserva el patrón del compañero y su ID. El CSV angular por sí solo se puede comparar.

## Diagnóstico de la toma (`.diagnostico.json`)

Archivo auxiliar publicado al lado del CSV con el mismo nombre base y extensión `.diagnostico.json`. Su esquema es **versión 1** (`ContratoSesion.VersionDiagnostico`). Un fallo al escribir el diagnóstico no invalida el CSV ya publicado.

Campos:

- `versionEsquema`: entero `1`.
- `csv`: nombre del archivo CSV, sin carpeta.
- `versionSinco`: versión de la aplicación (`Application.version`).
- `versionUnity`: versión del motor (`Application.unityVersion`), también en el Player.
- `puertoAlInicio`: puerto observado al iniciar la toma.
- `motivoCorte`: `Normal` en tomas nuevas. En diagnósticos anteriores puede indicar falta de señal, pausa o pérdida de orientación.
- `alcance`: texto de límites de la observación.
- `duracionObservadaSegundos`: duración de la ventana monotónica del proceso.
- `filasPublicadas`, `filasRecortadas`: filas escritas y filas descartadas por el recorte; en tomas nuevas no se recorta.
- `descartesPlayer`: objeto con estos ocho contadores enteros, calculados como la diferencia entre el final y el inicio de la ventana:
  - `lineasExcedidas`: líneas que superaron el límite de longitud.
  - `fragmentosAlCerrar`: fragmentos pendientes de una línea al cerrar.
  - `lineasPorSaturacion`: líneas eliminadas al saturarse la cola.
  - `lineasPorReinicio`: líneas retiradas de la cola al reiniciar la lectura.
  - `lineasAlCerrar`: líneas pendientes retiradas de la cola al cerrar.
  - `rechazosDecodificador`: tramas rechazadas por el decodificador.
  - `rechazosCuaternion`: tramas cuyo cuaternión mapeado se rechazó por norma nula o no finita.
  - `excepcionesProcesamiento`: excepciones al procesar tramas.
- `sensores`: lista de `{slot, mac, tramasAceptadas}`.

El diagnóstico es auxiliar: el analizador consume el CSV. Las tramas aceptadas no equivalen a filas del CSV y los descartes del Player no miden pérdidas de radio, firmware, USB ni driver. Detalle de evidencia en [H-053](../progress/impl_H-053.md).

## Salida JSON del analizador

Unity pasa el modo `--continuidad-v1 <ruta-sentinela-inexistente> <referencia> <evaluada>` si alguno de los CSV declara `ContinuidadV1`. El auxiliar compatible confirma `__SINCO_CONTINUIDAD_V1__` en la primera línea antes de emitir resultado o error de datos. Sin confirmación, Unity puede probar su respaldo Python; si ninguno responde con esa capacidad, indica que hace falta actualizar el analizador. El legado sigue invocando ambos auxiliares con sus dos rutas ordinarias.

En una comparación exitosa el analizador imprime una línea con el prefijo `__JSON_DATA__:` seguida de un objeto JSON con cuatro claves base (en este orden de emisión):

1. `similitud`: similitud angular global, número entre 0 y 100.
2. `nombre_sesion`: nombre de la carpeta de gráficas generada.
3. `carpeta_graficos`: ruta de la carpeta de gráficas.
4. `importancias`: objeto que asocia cada columna angular comparada con su similitud entre 0 y 100.

`comparar_sesiones.py` conserva estas cuatro claves. `ResultadoComparacion` y `SalidaAnalizadorDtw` interpretan el JSON y el texto del informe. El porcentaje no evalúa ritmo, precisión física ni seguridad.

### Repeticiones y tempo (extensión H-062)

Unity pasa `SINCO_PERFIL_REPETICIONES` al entorno de su proceso auxiliar, tanto al `.exe` preferente como al respaldo Python. El valor es un objeto JSON con `columnaPrincipal`, `sentido` (`1` para aumento angular en la ida, `-1` para disminución), `anguloBase`, `toleranciaBase`, `excursionMinima` (en grados), `faseIda` y `faseVuelta`. Un perfil ausente o sin definición se envía como `{}`. En una llamada directa sin la variable, se conservan las cuatro claves base. El auxiliar anterior ignora la variable sin cambiar los argumentos ni el resultado; Resultados muestra «métricas no disponibles» si falta la extensión o es inválida.

Con la variable presente, la CLI añade una única clave `repeticiones` y la sección de informe **Repeticiones y tempo (sesión evaluada)**, antes de `__JSON_DATA__:`. El objeto de la extensión tiene `estado`, `principal` (columna declarada o `null`) y `origen`: `columna` si se usa la columna exacta, `promedio_bilateral` si se derivó de ambas laterales de cadera, o `null` si no se pudo resolver. Los otros campos dependen del estado:

- `disponible`: `parcial_inicial` y `parcial_final` (booleanos), y `repeticiones` (lista ordenada; vacía si se observaron **cero** ciclos completos). Cada ciclo contiene `inicio`, `fin`, `duracion` (segundos) y `fases`. Cada fase contiene los mismos tiempos, `tipo` (`ida`, `pausa` opcional, `vuelta`) y `etiqueta`. Los límites contiguos comparten una muestra; la duración se calcula como `fin - inicio`. El tempo son las duraciones por fase en ese orden. El informe muestra tres decimales salvo si alguna fase dura menos de 0.001 s: en ese caso conserva la precisión de los límites y de las duraciones de ese ciclo.
- `cobertura_insuficiente`: `motivo` (`sin_definicion`, `definicion_invalida`, `tiempo_ausente_o_invalido`, `brecha_tiempo`, `principal_ausente`, `principal_incompleta`, `fila_desborda_cabecera`, `sin_base`, `csv_no_legible` o `limite_salida`). En este estado no se publican lista ni indicadores de parciales. El lector de Resultados descarta la extensión si el motivo no se reconoce y conserva el informe base. Para dejar margen a las claves base en el límite de captura de stdout del Player, se usa `limite_salida` si el texto más el JSON de la extensión supera 48 KiB.

#### Cobertura y segmentación

[El módulo puro](../Tesis%20Unity/codigos%20python/analizar_repeticiones.py) usa solo el CSV evaluado. Exige al menos dos muestras, `Tiempo(s)` finito, no negativo y estrictamente creciente entre observaciones de la principal, con pasos de hasta 0.25 s. La principal debe estar entre 0 y 180°. En el legado se exige en todas las filas. Con `ContinuidadV1` se evalúan solo instantes observados y una brecha mayor de 0.25 s, también al inicio o al final, invalida el conteo. Las columnas no declaradas pueden faltar, pero el desborde de cabecera invalida el conteo sin cambiar DTW. Para `Cadera(deg)`, se usa el promedio publicado si existe; solo si la columna no existe se calcula el promedio de ambas laterales.

La banda base es `anguloBase ± toleranciaBase`. La ida comienza en la última muestra en la banda antes de salir en el sentido declarado. Se requiere alcanzar `excursionMinima` desde `anguloBase` en ese sentido y volver a la banda en una muestra observada; esa primera muestra de retorno cierra el ciclo. Saltar al otro lado de la banda sin una muestra dentro no equivale a volver. El primer máximo en el sentido de la ida separa las fases. La pausa se informa si el tramo contiguo alrededor de ese máximo, a no más de 3° del pico, abarca al menos 0.25 s. Con pausa, sus límites pasan a ser el fin de la ida y el inicio de la vuelta. El reposo entre ciclos no se suma al tempo.

Si el CSV comienza fuera de la banda en el sentido de la ida y luego se ve una base, se señala un parcial inicial; si termina con una salida de la base en ese sentido sin retorno, se señala un parcial final. No se cuentan esos parciales. Si nunca se observa una base, la cobertura es insuficiente. Los límites son muestras del CSV: no se interpolan cruces, no se reconstruyen tiempos y un ciclo cortado dentro de la banda puede ser indistinguible de una toma completa.

| Perfil | Principal | Ida: cambio angular y fase | Vuelta | Base ± tolerancia | Excursión mínima |
|---|---|---|---|---:|---:|
| Press banca plano | `Codo_Izq(deg)` | Aumenta · Descenso | Ascenso | 10 ± 15° | 35° |
| Press banca inclinado | `Codo_Izq(deg)` | Aumenta · Descenso | Ascenso | 10 ± 15° | 35° |
| Press de hombros de pie | `Codo_Izq(deg)` | Aumenta · Descenso | Ascenso | 10 ± 15° | 35° |
| Sentadilla | `Rodilla_Izq(deg)` | Aumenta · Descenso | Ascenso | 5 ± 12° | 35° |
| Peso muerto | `Cadera(deg)` | Aumenta · Descenso | Ascenso | 5 ± 12° | 30° |

Los tres presses definen el ciclo desde la posición alta, con codo extendido. En Captura codo y rodilla se acercan a 0° en extensión y aumentan al flexionar; cadera compara el torso dirigido hacia abajo y el muslo, por lo que la bisagra desde erguido aumenta el ángulo. El hombro de Captura se mide contra el torso dirigido hacia arriba: su sentido no se infiere de la curva sintética de hombro. Los umbrales se eligieron con los cinco CSV sintéticos y estas convenciones. Son descriptivos de una serie del avatar; no se validaron como umbrales físicos, no identifican técnica, y no cuentan ciclos iniciados desde otra posición hasta observar la primera base. La cobertura de tempo es independiente de la cobertura angular de DTW.

### Rango de movimiento y diferencia bilateral (extensión H-063)

En el CSV evaluado, cada repetición completa de H-062 aporta sus filas desde el inicio hasta el fin **inclusive**. La misma lectura de segmentación recoge los ángulos publicados. Una serie comparable para ROM es una [columna angular canónica](#columnas-angulares-reconocidas) con nombre único y valores finitos entre 0 y 180° en todas esas filas. No se exige que la referencia incluya esa serie. Un dato inválido fuera del ciclo no resta cobertura a la serie dentro del ciclo; siguen aplicando los requisitos de H-062 a la serie principal y a los tiempos de toda la sesión.

- **ROM**, en grados: mínimo y máximo observados y amplitud `máximo − mínimo`.
- **Diferencia bilateral**, en grados: media de `|izquierda − derecha|` sobre las filas del ciclo para cadera, rodilla, tobillo, hombro y codo. Se usan ambas columnas laterales publicadas en los mismos instantes, sin DTW, interpolación, relleno ni ponderación por tiempo. Una amplitud igual en ambos lados puede coexistir con una diferencia distinta de cero.
- La cobertura se expresa como `válidas/total` por serie y `filas con ambas válidas/total` por par. Si falta una columna, está duplicada, o hay celdas faltantes, no numéricas, no finitas o fuera de dominio, se informa el motivo y no se calcula el ROM de esa serie ni la diferencia del par afectado. El otro lado y las demás series conservan su ROM si tienen cobertura completa.
- La cadera agregada `Cadera(deg)` presente en el CSV tiene su propio ROM si completa. Nunca se usa para diferencia bilateral ni se infiere un lado. Si H-062 segmentó con un promedio legado derivado de ambos lados, el encabezado de tempo identifica esa procedencia; H-063 solo informa ROM de los lados publicados.

Si se solicita la integración con `SINCO_PERFIL_REPETICIONES`, el auxiliar emite una línea independiente `------SINCO_MOVIMIENTO_V1:` seguida de un objeto JSON, el informe legible H-063 y, después, la línea `__JSON_DATA__:` de H-061/H-062 sin cambios de forma. El bloque independiente permite descartar una salida H-063 dañada incluso si su JSON está mal formado. Los auxiliares H-061/H-062 no lo emiten. Una llamada directa sin la variable conserva las cuatro claves base y no emite el bloque ni esta sección del informe.

- `estado: "disponible"`: `repeticiones` sigue el orden de la lista de H-062 (puede estar vacía). Cada ciclo contiene `muestras` (total de filas), `series` (mapa por columna canónica) y `pares` (mapa por articulación: `Cadera`, `Rodilla`, `Tobillo`, `Hombro`, `Codo`).
- En `series`, cada entrada contiene `validas` y, con cobertura completa, `minimo`, `maximo`, `amplitud`. Si la cobertura no es completa, solo contiene `validas` y `motivo`: `columna_ausente`, `cabecera_ambigua` o `muestras_invalidas`.
- En `pares`, cada entrada contiene `validas` y, solo con cobertura completa, `diferencia_media`. El motivo de cobertura insuficiente se obtiene de los lados afectados en `series`.
- `estado: "sin_cobertura_repeticiones"`: H-062 no aporta límites utilizables. `estado: "limite_salida"`: el texto y JSON de H-063 no caben en su presupuesto independiente de 48 KiB dentro de los 128 KiB de stdout de Unity. Ninguno de estos estados incluye la lista. Se omite todo el detalle H-063 si no cabe; H-062 conserva su presupuesto y el informe DTW sigue disponible.

La consola incluye el nombre del CSV evaluado. Resultados compone esta sección a partir de los datos validados y conserva su nombre y procedencia en el mismo informe desplazable. Si el bloque falta, es inválido o contradice H-062, no se muestra su texto de consola: Resultados indica que las métricas no están disponibles y conserva DTW, tempo válido e informe base. Las métricas describen los ángulos del avatar; no evalúan técnica ni seguridad.

Esta extensión acompaña una comparación exitosa. Si un dato inválido pertenece a una serie usada por DTW y provoca su rechazo, siguen aplicando los requisitos del par y no hay informe de Resultados.

## Requisitos del par para DTW y CSV legados

Ambos CSV deben poder leerse y contener al menos una muestra. El **par** requiere al menos una serie angular comparable: una columna del catálogo con el mismo nombre en ambos CSV o un promedio bilateral de cadera disponible en los dos. Una toma de solo telemetría o dos tomas con conjuntos angulares disjuntos que no permitan un promedio común quedan fuera de este subconjunto interoperable. Con `ContinuidadV1`, DTW solo alinea las observaciones disponibles por articulación; las celdas vacías se excluyen de la distancia y del rango de referencia, sin relleno ni interpolación. Una serie sin ninguna observación en cualquiera de las dos tomas no contribuye a la similitud. Las gráficas dejan en blanco los instantes ausentes. Para comparar CSV con huecos se necesita el analizador actualizado.

En CSV legados se admiten caderas laterales del mismo lado y `Cadera(deg)`. Si un CSV tiene `Cadera(deg)` y el otro ambas columnas laterales, el analizador puede derivar el promedio bilateral y compararlo una vez. Un lateral aislado no se sustituye por el promedio.

El lector admite CSV sin `Tiempo(s)`: una duración sin tiempo utilizable queda como «no disponible» y las gráficas usan número de muestra si falta tiempo utilizable en cualquiera de los dos archivos. DTW ignora `SinCargaExterna`, las columnas Euler y otros campos ajenos a la comparación. Una fila corta del legado puede leerse si deja vacíos solo campos ignorados. En una columna angular usada, valores booleanos, no numéricos y no finitos causan un error; la ausencia solo se admite como celda vacía con la marca de continuidad válida.

La prueba ejecuta la CLI con un par interoperable y con pares rechazados por falta de muestras, valores angulares inválidos o ausencia de series comparables. En esos errores la CLI termina con código `1` sin emitir `__JSON_DATA__`.

## Lógica pura y adaptadores

Sin dependencias de Unity y compilables con `dotnet`:

- [ContratoSesion.cs](../Tesis%20Unity/Assets/Scripts/ContratoSesion.cs): versiones, columnas canónicas, campos JSON, plan de ángulos y cabecera CSV.
- [TomaCsv.cs](../Tesis%20Unity/Assets/Scripts/TomaCsv.cs): almacenamiento por bloques, recorte, formato CSV y marca `SinCargaExterna`.
- [ReglasPerfilEjercicio.cs](../Tesis%20Unity/Assets/Scripts/ReglasPerfilEjercicio.cs): validación de referencia, MAC, ejes y resolución de los seis slots con los mensajes existentes.
- [ContinuidadToma.cs](../Tesis%20Unity/Assets/Scripts/ContinuidadToma.cs): vigencia y límites de los huecos por módulo.

Los adaptadores de Unity conservan su contrato:

- `GrabadorDatosCSV` mantiene `DiagnosticoToma`, `JsonUtility`, la publicación atómica y los cálculos geométricos; delega esquema, plan de ángulos y formato en los módulos puros.
- `PerfilEjercicio` mantiene `ScriptableObject`, nombres serializados y `[SerializeField]`; delega las reglas en `ReglasPerfilEjercicio`.

## Extensiones y versionado

- Un cambio incompatible en columnas, formato, diagnóstico o claves JSON exige incrementar la versión en ambos lados (`ContratoSesion.Version`, `VERSION_CONTRATO` en Python y, para diagnóstico, `ContratoSesion.VersionDiagnostico`) y actualizar esta página.
- Las extensiones deben ser aditivas y opcionales cuando sea posible: columnas extra ignoradas por lectores que solo necesitan las reconocidas, o claves JSON nuevas compatibles con los consumidores anteriores. [H-062](#repeticiones-y-tempo-extensión-h-062) conserva las cuatro claves base y el contrato v1.
- Las constantes de ambos lenguajes y los CSV sintéticos emitidos se comparan en CI. Para ejecutar la prueba localmente:

```powershell
dotnet run --project tests/ContinuidadToma.csproj --artifacts-path "$env:TEMP/h061-dotnet"
dotnet run --project tests/ContinuidadToma.csproj --artifacts-path "$env:TEMP/h061-dotnet" -- --emitir "$env:TEMP/h061-contrato"
python -B tests/verificar_contrato.py
```

La segunda orden emite un manifiesto de prueba `contrato.json` y cinco CSV sintéticos: una sesión completa, una parcial, una de solo telemetría, una de cadera derecha y una con huecos (`sesion_continuidad.csv`). Python verifica el contrato, los casos legados y que se puntúen solo las muestras observadas. Unity comprueba el `.diagnostico.json` real según [H-053](../progress/impl_H-053.md). Consulta [verificación](verification.md#ci-y-evidencia-por-área) para la matriz de CI y la limpieza de temporales.
