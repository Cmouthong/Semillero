# H-040 — Frontera de intervalo y vigencia en `Conexion`

**Estado:** `in_progress`, para revisión. Base: `4b47a31`. Sin commit nuevo.

## Decisión

Se separa **un solo límite**: la regla que convierte el timestamp del receptor y la llegada real en el intervalo de muestra. `PoliticaIntervaloMuestra` recibe el timestamp opcional (`uint?`, ms) y el instante de llegada (`float`, s) como parámetros, mantiene su estado en `EstadoIntervaloMuestra` y devuelve el intervalo. No usa `Time`, `Mathf`, `PlayerPrefs`, escena ni estado de Unity. `Conexion` conserva el estado por MAC y le pasa `Time.realtimeSinceStartup`.

La justificación es de capacidad de prueba, no de rendimiento:

- El transporte ya tenía su costura de H-032 (`SustituirPuertoSerieParaPruebas`) y el decodificador estaba separado (`DecodificadorTelemetria`). El intervalo y la vigencia del timestamp seguían enterrados en `Conexion`: cuatro diccionarios, seis ramas y cuatro topes que solo se podían observar abriendo el Editor o parcheando la copia.
- H-039 necesitó parchear textualmente ocho anclajes privados para medir lectura, cola, proceso, aceptación y pose. La política de intervalo no necesita ninguno de esos anclajes: se prueba con valores y tiempos explícitos, sin escena.
- La extracción deja intactos el hilo de lectura, la cola, el decodificador, Madgwick, el mapeo de ejes y los estados de montaje. Mover cualquiera de esos límites habría ampliado el cambio sin una ganancia equivalente y habría puesto en riesgo las cinco pruebas de apertura, fragmentación, fallo, reapertura y cierre.
- Las mediciones de H-039 no atribuyen el coste a este cálculo. La comparación con la misma carga muestra que el comportamiento medido se conserva dentro de los presupuestos; no se afirma una mejora de latencia.

Antes y después:

| Antes | Después |
|---|---|
| `Conexion.CalcularIntervaloMuestra` mezclaba timestamp, `Time.realtimeSinceStartup`, `Mathf.Clamp` y cuatro diccionarios privados. | `PoliticaIntervaloMuestra.Calcular(timestamp, ahora, ref estado)` concentra la regla pura. `Conexion` solo guarda un `EstadoIntervaloMuestra` por MAC. |
| Sin prueba directa: había que abrir el Editor o instrumentar la copia. | Dos pruebas sin escena en el mismo ensamblado, invocadas por `run_perfil_ejercicio.ps1` después de importar. |
| El cambio de precisión del timestamp no estaba caracterizado. | Ensayo separado de 8 h, 24 h y cruce de `uint`, con error frente al delta entero. |

## Archivos

- `Tesis Unity/Assets/Scripts/PoliticaIntervaloMuestra.cs` y `.meta`: regla pura y estado por sensor.
- `Tesis Unity/Assets/Scripts/Conexion.cs`: delega el intervalo y conserva el estado por MAC; se eliminan los cuatro diccionarios privados.
- `tests/VerificarPoliticaIntervaloMuestra.cs`: prueba focal sin escena.
- `tests/VerificarIntervalosSesionesLargas.cs`: ensayo sintético separado de sesiones largas.
- `tests/run_perfil_ejercicio.ps1`: copia e invoca las dos pruebas y exige sus marcadores `[H-040] PASS`.
- `tests/run_captura_h039.ps1`: opción `-IncluirArbolTrabajo`, que superpone los archivos de trabajo de `Tesis Unity/Assets` sobre la exportación de la revisión y registra el diff y los hashes. El modo por revisión queda igual sin la opción.
- `docs/verification.md` y `docs/architecture.md`: decisión, receta, alcance y límites.

El implementador no editó `feature_list.json` ni `progress/current.md`; el líder los cambió al abrir H-040 como parte del arnés. No se editaron `progress/history.md`, escenas, render settings ni datos del usuario. No se cambió el protocolo, el formato, el firmware ni la semántica temporal.

## Reproducción

```powershell
.\preparar_desarrollo.ps1 -DryRun
.\init.ps1 -RequireUnity
$dependencias = Join-Path $env:LOCALAPPDATA ("Temp\opencode\H040-python-" + [guid]::NewGuid().ToString("N"))
$wheel = @(python -m pip cache list fastdtw --format=abspath)[0]
python -m pip install --no-index --no-deps --target $dependencias $wheel
.\tests\run_perfil_ejercicio.ps1 -VerificarOverlayCaptura -PythonPath $dependencias
.\tests\run_captura_h039.ps1 -Revision 4b47a31 -IncluirArbolTrabajo
.\init.ps1 -RequireUnity
```

Se usó Unity `6000.5.8f1`, Python 3.13 con FastDTW 0.3.4 desde el wheel en caché, sin hardware ni puerto físico. El banco de Captura importó una copia aislada y ejecutó las pruebas en tres tamaños. El banco de H-039 compiló un Player Windows x64 Mono, sin Development Build y sin MP4, desde la revisión `4b47a31` más la superposición del árbol de trabajo.

## Prueba focal extraída

`intervalo-muestra.log` contiene `[H-040] PASS politica de intervalo sin escena`. La prueba cubre:

- primera muestra con timestamp: intervalo nominal de 16,667 ms;
- deltas de 16 y 17 ms;
- timestamp repetido: 4 ms;
- topes de 3 ms y 35 ms, incluidos 150 ms exactos y 151 ms como nominal;
- timestamp desordenado o cruce de `uint`: nominal;
- primera muestra tras el cruce: vuelve a medir deltas pequeños;
- respaldo por llegada: primera muestra nominal, ventana de 1 s, reinicio del contador y topes de 2 y 100 ms;
- independencia entre el estado de timestamp y el de llegada.

`intervalos-largos.log` contiene `[H-040] PASS intervalos de sesiones largas`. El ensayo recorre una fuente a 60 Hz con incrementos enteros de 16/17 ms y compara el intervalo devuelto con el delta entero.

| Sesión sintética | Intervalos | Error absoluto medio | Error absoluto máximo | Deltas distintos del entero | Deltas cero / caídas al nominal |
|---|---:|---:|---:|---:|---:|
| 8 h | 1.727.999 | 0,2783 ms | 1,000 ms | 480.911 | 0 / 0 |
| 24 h | 5.183.999 | 0,7783 ms | 7,000 ms | 2.784.911 | 0 / 0 |
| Cruce de `uint` (239 muestras) | 239 | — | — | 56 deltas cero; 1 negativo; 4 > 150 ms | 56 devuelven 4 ms; 1 devuelve el nominal |

- La primera pérdida de 1 ms exacto aparece en **16.777.217 ms** (`2^24 + 1`, ≈4,66 h). En la secuencia de 60 Hz el primer delta distinto se observa en 16.777.233 ms.
- El respaldo por llegada da 1/61 s en la primera ventana de 1 s y 1/60 s en las siguientes a 60 Hz; conserva los topes de 2 y 100 ms.
- En el cruce de `uint`, la conversión a `float` deja de distinguir 1 ms mucho antes: en el tramo muestreado por debajo de `2^32` el espaciado es de 256 ms, por eso 56 de 239 muestras dan delta 0 y el intervalo cae a 4 ms, en cinco rachas de 6, 14, 15, 14 y 7; el cruce produce un delta negativo y cae al nominal.

**Propuesta futura, no aplicada:** restar los timestamps en entero o `ulong` (resolviendo el cruce de `uint`) antes de convertir el intervalo a `float`. El ensayo demuestra que el tratamiento actual pierde precisión en sesiones de más de ≈4,66 h y tiene un escalón cerca de 49,7 días. H-040 no corrige ese defecto porque cambiaría la representación temporal; queda registrado para una feature aparte.

## Comparación con H-039 bajo la misma carga

Dos tomas nuevas, 5 s de calentamiento y 60 s de carga, 3.600 tramas por nodo, puerto COM25 simulado, seis nodos, Press banca plano, 1536 × 864, D3D11, Ultra, vSync 0 y objetivo 60 FPS. El Player tuvo foco en todos los fotogramas. `arbol-trabajo.txt` registra los archivos superpuestos: `Conexion.cs`, `PoliticaIntervaloMuestra.cs`, su `.meta` y un cambio local de espacios en `UniversalRenderPipelineGlobalSettings.asset`; la escena borrador quedó excluida. El cambio de render no altera ajustes efectivos.

| Control | Presupuesto H-040 | Toma 1 | Toma 2 |
|---|---|---:|---:|
| Ofrecidas / leídas / aceptadas tras drenaje | 21.600 aceptadas | 21.600 / 21.600 / 21.600 | 21.600 / 21.600 / 21.600 |
| Descartes de cola / rechazos / pendientes finales | 0 / 0 / 0 | 0 / 0 / 0 | 0 / 0 / 0 |
| Pendientes al corte (lectura / cola / pose) | Registrar aparte | 0 / 4 / 0 | 0 / 4 / 0 |
| Oferta por nodo / p95 de retraso máximo | 59,9–60,1 Hz / ≤1,5 ms | 60,000 Hz / 0,598 ms | 60,000 Hz / 0,557 ms |
| p95 lectura → pose global (ms) | ≤20 | 16,025 | 16,269 |
| p95 por hueso, peor (ms) | ≤20 | 16,499 (Pecho) | 16,591 (Antebrazo Derecho) |
| FPS efectivos / wall p95 (ms) | ≥59 / ≤19 | 59,974 / 16,716 | 59,983 / 16,709 |
| Filas CSV / Hz de `Tiempo(s)` | ≥59 filas/s | 3.598 / 59,974 | 3.599 / 59,983 |
| Sobrescrituras agregadas | ≤3 % | 341 (1,58 %) | 224 (1,04 %) |
| Sobrescrituras por hueso, peor | ≤5 % | 160/3.600 (4,44 %, Pecho) | 141/3.600 (3,92 %, Antebrazo Derecho) |
| Unity ocupada: medianas temprano → tardío | ≤2 MiB | 168.531.277 → 168.639.738 (+108.461 B) | 168.583.641 → 168.688.278 (+104.637 B) |
| Heap gestionado: medianas temprano → tardío | ≤2 MiB | 22.452.224 → 22.667.264 (+215.040 B) | 22.386.688 → 22.730.752 (+344.064 B) |
| Reserva de Unity: crecimiento / pico | ≤8 MiB | 0 B / 242.733.056 B | 0 B / 242.733.056 B |

Comparación con la línea base: la pose global sube 0,26 ms en la toma 1 y 0,12 ms en la toma 2; el wall p95 baja 0,04/0,07 ms; la oferta y la integridad se mantienen. Las sobrescrituras por hueso suben de un peor 3,39 % a 4,44 % en la toma 1 y bajan a 3,92 % en la toma 2, dentro del 5 % y del rango de variación por fase que ya advirtió H-039. La extracción no muestra una mejora de rendimiento; la ganancia es la prueba directa y la reducción de conocimiento privado en `Conexion`.

## Banco de Captura y regresiones

`run_perfil_ejercicio.ps1 -VerificarOverlayCaptura` terminó con código 0 y pasó, además de las dos pruebas de H-040:

- H-032, H-037 y H-033 sin escena;
- perfiles y reinicio en procesos separados;
- H-022, H-023, H-038 y H-025 en **640 × 480, 1536 × 864 y 3840 × 1080**, incluidas apertura, fragmentación, fallo, reapertura y cierre del puerto simulado.

## Evidencia

- Pruebas focales y banco de Captura: `%LOCALAPPDATA%\Temp\opencode\H009-05817d74\` (`importar.log`, `intervalo-muestra.log`, `intervalos-largos.log`, `telemetria.log`, `continuidad-toma.log`, `trabajo-comparacion.log`, `perfiles.log`, `reinicio.log`, `captura-*.log` y `H022-PNG/`).
- Comparación con H-039: `%LOCALAPPDATA%\Temp\opencode\H039-5e8a2f38416346f5bb8eca28a81b83f5\` (`compilar.log`, `equipo.json`, `packages-lock.json`, `arbol-trabajo.txt` y, por toma, `player.log`, `captura.png`, `muestras.csv`, `frames.csv`, `memoria.csv`, `sesion.csv` y `resumen.txt`).
- Equipo: Windows 11 Home Single Language `10.0.26300`, AMD Ryzen 5 7235HS, 16.849.264.640 bytes de RAM, NVIDIA RTX 3050 Laptop GPU de 6 GB (driver `32.0.15.9166`), 1920 × 1080 / 144 Hz y plan Equilibrado.
- Hashes del overlay: `Conexion.cs` `82558918…`, `PoliticaIntervaloMuestra.cs` `30B4BC55…`, su `.meta` `C9088C10…`, `UniversalRenderPipelineGlobalSettings.asset` `F64C3D32…`; el detalle completo está en `arbol-trabajo.txt`.

## Limpieza y límites

Se conservaron logs, PNG y CSV. Se retiraron la copia de Unity y su `Library` (`Proyecto MoCap`), la copia fallida de la primera importación, el Player y el temporal del banco H-039, las dependencias temporales de FastDTW y las preferencias/datos aislados `MoCapHarnessH009_05817d74` y `MoCapHarnessH009_056e02d7`. No quedaron procesos de Unity, `CapturaH039` ni `bee_backend`, ni claves o carpetas `SINCO_H039_*`; el `Library` del workspace no se tocó.

La comparación es sintética y de 60 s por toma. No mide ESP-NOW, USB, driver, firmware, latencia de pantalla, VRAM, pico del guardado, fugas en sesiones reales prolongadas ni precisión angular física. El ensayo de sesiones largas usa una fuente de 60 Hz con deltas enteros de 16/17 ms; no reproduce el jitter o la fase exacta del receptor. La pérdida de precisión del timestamp se caracteriza, no se corrige.
