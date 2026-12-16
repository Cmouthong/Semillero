# Contrato de sesión y análisis — versión 1

**Versión actual: 1.** Este contrato describe qué publica Captura, cuándo dos CSV se pueden comparar mediante DTW y qué devuelve el analizador a Unity. Los valores canónicos viven en [ContratoSesion.cs](../Tesis%20Unity/Assets/Scripts/ContratoSesion.cs) y en [calcular_dtw.py](../Tesis%20Unity/codigos%20python/calcular_dtw.py). La [prueba C#–Python](../tests/verificar_contrato.py) verifica tanto un par interoperable como CSV válidos de Captura que no se pueden comparar entre sí.

Este documento no cambia fórmulas de ángulos, DTW, captura ni la publicación de archivos. Los cálculos geométricos 3D siguen en [GrabadorDatosCSV.cs](../Tesis%20Unity/Assets/Scripts/GrabadorDatosCSV.cs); el significado de las métricas y los límites científicos están en el [manual de cálculo y análisis](../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md).

## Archivo CSV de Captura

- Codificación UTF-8, separador coma, decimal con punto y cultura invariante. La primera línea es la cabecera y cada línea siguiente es una muestra.
- Columnas en este orden: `Tiempo(s)`, columnas angulares activas, tres columnas Euler por sensor incluido y, solo si la sesión está marcada, `SinCargaExterna` al final.
- `Tiempo(s)` es relativo al inicio de la toma, en segundos, con formato `F3` (tres decimales). Los valores numéricos usan formato `F2` (dos decimales).
- La toma fija sus columnas al iniciar. Un sensor que llega tarde no añade columnas.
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

Una toma concreta no contiene necesariamente las once: la planificación pura de [EsquemaAngulos](../Tesis%20Unity/Assets/Scripts/ContratoSesion.cs) decide cuáles se escriben según la señal y los huesos existentes:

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

`SinCargaExterna` es una marca opcional al final de la cabecera. Cuando está activa, cada fila añade el valor `1` como último campo. Los archivos sin esa columna son válidos. La marca identifica una condición de la sesión; no interviene en el cálculo de DTW ni modifica las fórmulas.

## Diagnóstico de la toma (`.diagnostico.json`)

Archivo auxiliar publicado al lado del CSV con el mismo nombre base y extensión `.diagnostico.json`. Su esquema es **versión 1** (`ContratoSesion.VersionDiagnostico`). Un fallo al escribir el diagnóstico no invalida el CSV ya publicado.

Campos:

- `versionEsquema`: entero `1`.
- `csv`: nombre del archivo CSV, sin carpeta.
- `versionSinco`: versión de la aplicación (`Application.version`).
- `versionUnity`: versión del motor (`Application.unityVersion`), también en el Player.
- `puertoAlInicio`: puerto observado al iniciar la toma.
- `motivoCorte`: `Normal`, motivo de falta de señal, `Pausa en la captura` o motivo de falta de orientación.
- `alcance`: texto de límites de la observación.
- `duracionObservadaSegundos`: duración de la ventana monotónica del proceso.
- `filasPublicadas`, `filasRecortadas`: filas escritas y filas descartadas por el recorte.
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

En una comparación exitosa el analizador imprime una línea con el prefijo `__JSON_DATA__:` seguida de un objeto JSON con exactamente estas cuatro claves (en este orden de emisión):

1. `similitud`: similitud angular global, número entre 0 y 100.
2. `nombre_sesion`: nombre de la carpeta de gráficas generada.
3. `carpeta_graficos`: ruta de la carpeta de gráficas.
4. `importancias`: objeto que asocia cada columna angular comparada con su similitud entre 0 y 100.

`comparar_sesiones.py` conserva estas cuatro claves. `ResultadoComparacion` y `SalidaAnalizadorDtw` interpretan el JSON y el texto del informe. El porcentaje no evalúa ritmo, precisión física ni seguridad.

## Requisitos del par para DTW y CSV legados

Ambos CSV deben poder leerse y contener al menos una muestra. El **par** requiere al menos una serie angular comparable: una columna del catálogo con el mismo nombre en ambos CSV o un promedio bilateral de cadera disponible en los dos. Una toma de solo telemetría o dos tomas con conjuntos angulares disjuntos que no permitan un promedio común quedan fuera de este subconjunto interoperable. Los valores de todas las series seleccionadas y de las columnas usadas para derivarlas deben ser numéricos y finitos en todas las muestras.

En CSV legados se admiten caderas laterales del mismo lado y `Cadera(deg)`. Si un CSV tiene `Cadera(deg)` y el otro ambas columnas laterales, el analizador puede derivar el promedio bilateral y compararlo una vez. Un lateral aislado no se sustituye por el promedio.

El lector admite CSV sin `Tiempo(s)`: una duración sin tiempo utilizable queda como «no disponible» y las gráficas usan número de muestra si falta tiempo utilizable en cualquiera de los dos archivos. DTW ignora `SinCargaExterna`, las columnas Euler y otros campos ajenos a la comparación; esos campos pueden faltar o contener valores que Captura no escribiría. Una fila corta puede leerse si deja vacíos solo campos ignorados; un valor ausente, booleano, no numérico o no finito en una columna angular usada causa un error.

La prueba ejecuta la CLI con un par interoperable y con pares rechazados por falta de muestras, valores angulares inválidos o ausencia de series comparables. En esos errores la CLI termina con código `1` sin emitir `__JSON_DATA__`.

## Lógica pura y adaptadores

Sin dependencias de Unity y compilables con `dotnet`:

- [ContratoSesion.cs](../Tesis%20Unity/Assets/Scripts/ContratoSesion.cs): versiones, columnas canónicas, campos JSON, plan de ángulos y cabecera CSV.
- [TomaCsv.cs](../Tesis%20Unity/Assets/Scripts/TomaCsv.cs): almacenamiento por bloques, recorte, formato CSV y marca `SinCargaExterna`.
- [ReglasPerfilEjercicio.cs](../Tesis%20Unity/Assets/Scripts/ReglasPerfilEjercicio.cs): validación de referencia, MAC, ejes y resolución de los seis slots con los mensajes existentes.
- [ContinuidadToma.cs](../Tesis%20Unity/Assets/Scripts/ContinuidadToma.cs): regla de continuidad, pausa, brecha y pérdida de orientación.

Los adaptadores de Unity conservan su contrato:

- `GrabadorDatosCSV` mantiene `DiagnosticoToma`, `JsonUtility`, la publicación atómica y los cálculos geométricos; delega esquema, plan de ángulos y formato en los módulos puros.
- `PerfilEjercicio` mantiene `ScriptableObject`, nombres serializados y `[SerializeField]`; delega las reglas en `ReglasPerfilEjercicio`.

## Extensiones y versionado

- Un cambio incompatible en columnas, formato, diagnóstico o claves JSON exige incrementar la versión en ambos lados (`ContratoSesion.Version`, `VERSION_CONTRATO` en Python y, para diagnóstico, `ContratoSesion.VersionDiagnostico`) y actualizar esta página.
- Las extensiones futuras deben ser aditivas y opcionales cuando sea posible: columnas extra ignoradas por lectores que solo necesitan las reconocidas, o claves JSON nuevas compatibles con los consumidores anteriores. H-062 prevé ampliar el JSON con campos opcionales sin romper el respaldo Python ni el auxiliar anterior.
- Las constantes de ambos lenguajes y los CSV sintéticos emitidos se comparan en CI. Para ejecutar la prueba localmente:

```powershell
dotnet run --project tests/ContinuidadToma.csproj --artifacts-path "$env:TEMP/h061-dotnet"
dotnet run --project tests/ContinuidadToma.csproj --artifacts-path "$env:TEMP/h061-dotnet" -- --emitir "$env:TEMP/h061-contrato"
python -B tests/verificar_contrato.py
```

La segunda orden emite un manifiesto de prueba `contrato.json` y cuatro CSV de Captura sintéticos: `sesion_completa.csv`, `sesion_parcial.csv`, `sesion_telemetria.csv` y `sesion_cadera_derecha.csv`. La prueba Python genera sus propios archivos temporales y verifica el contrato, los casos legados y las respuestas de `comparar_sesiones.py`. El banco aislado de Unity comprueba el `.diagnostico.json` real según [H-053](../progress/impl_H-053.md). Consulta [verificación](verification.md#ci-y-evidencia-por-área) para la matriz de CI y la limpieza de temporales.
