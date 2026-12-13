# H-039 — Línea base de Captura con seis nodos simulados

## Entrega

- `tests/run_captura_h039.ps1`: crea el proyecto de ensayo desde una revisión Git, instala los puntos de medida en la copia, compila un Player y ejecuta dos tomas independientes. Retira la copia, la caché, el ejecutable y los datos aislados cuando termina.
- `tests/CompilarCapturaH039.cs` y `tests/MedirCapturaH039.cs`: build de las escenas reales, emisor de carga independiente y recogida de evidencia. Reutilizan el puerto simulado de H-032 y el recorrido de Captura del banco del Player. Los ganchos se aplican solo a los archivos copiados; si cambian los anclajes, el banco falla de forma explícita.
- [docs/verification.md](../docs/verification.md#línea-base-de-captura-con-seis-nodos-simulados-h-039): receta de repetición, archivos, puntos de medida y límites.

## Ajustes de la línea base

- Revisión de producto: `36219fdc559ac408f784f1c5a32ef3edc5be5952`. Fuentes de trabajo versionadas; la beta publicada no es el binario de este ensayo.
- Windows 11 Home Single Language `10.0.26300`, AMD Ryzen 5 7235HS (4 núcleos/8 hilos), 16.849.264.640 bytes de RAM, NVIDIA RTX 3050 Laptop GPU de 6 GB, driver `32.0.15.9166`, panel a 1920 × 1080 / 144 Hz y plan Equilibrado. Unity `6000.5.8f1`; lock de dependencias y huella del avatar en `equipo.json`.
- Player Windows x64 (Mono) en `EscenaCapturaMoCap`, perfil **Press banca plano**, condición **Con carga externa**, con Preparación cerrada, avatar y paneles de sensores activos, vista Izquierda, sensibilidad 50 % y sin calibración persistida. Ventana D3D11 de 1536 × 864, calidad Ultra, objetivo 60 FPS, vSync desactivado. Dos procesos nuevos; mismo Player no Development, sin MP4. El Player tuvo foco en todos los fotogramas medidos. Cada PNG es una captura efectiva de esa ventana después de guardar y drenar; para entonces es normal que la UI muestre 0/6 con señal.
- Por toma: 300 tramas de calentamiento y 3.600 medidas **por nodo**, escalonadas a 60 Hz, durante ventanas de 5 y 60 s. Tramas ASCII completas con datos crudos y giro no nulo; puerto COM25 virtual de H-032. Se mide en un reloj monotónico común desde el retorno de la lectura en el hilo de `Conexion` hasta el primer `Transform.rotation` derivado de esa muestra para su hueso.

La MAC identifica el slot; la identidad de muestra se obtiene de la línea única y se actualiza junto a la lectura que `Conexion` modifica in situ. La correlación no imputa latencia a muestras reemplazadas sin haber llegado a pose. Los reemplazos no cuentan como pérdidas del parser ni descartan necesariamente su contribución previa a la fusión. El p95 de fotograma incluye la espera entre fotogramas; la frecuencia de filas sale del CSV publicado. Consultar el [alcance del ensayo](../docs/verification.md#línea-base-de-captura-con-seis-nodos-simulados-h-039) antes de usar estas cifras para afirmaciones sobre hardware o presentación física.

## Resultados

Evidencia: `%LOCALAPPDATA%\Temp\opencode\H039-2568e4a7d20e480b87cc1306ef9acab0\`. Los dos Players cerraron con `[H-039] PASS`. Se conservaron CSV publicados con seis bloques de sensor y cuatro ángulos, PNG, registros y datos crudos; `temporal/` y los datos aislados de los Players se retiraron.

| Métrica (sin calentamiento) | Toma 1 | Toma 2 |
|---|---:|---:|
| Ofrecidas / leídas / aceptadas tras drenaje | 21.600 / 21.600 / 21.600 | 21.600 / 21.600 / 21.600 |
| Oferta / lectura / aceptación en ventana, tramas/s agregadas | 360,000 / 360,000 / 360,000 | 360,000 / 360,000 / 359,950 |
| p95 de retraso de oferta agregado (ms) | 0,498 | 0,485 |
| Aplicadas por primera vez / sobrescritas antes de pose | 21.221 / 379 (1,75 %) | 21.287 / 313 (1,45 %) |
| Sin encolar / descarte de cola / rechazo de procesamiento | 0 / 0 / 0 | 0 / 0 / 0 |
| Pendientes al corte (lectura / cola / pose) | 0 / 0 / 0 | 0 / 3 / 0 |
| Pendientes tras drenaje (lectura / cola / pose) | 0 / 0 / 0 | 0 / 0 / 0 |
| Latencia global lectura → hueso, p95 (ms) | 15,769 | 16,147 |
| FPS efectivos / wall p95 (ms) / máximo (ms) | 59,976 / 16,752 / 20,481 | 59,971 / 16,777 / 20,214 |
| Grabación en reloj real (s) / filas guardadas | 59,995 / 3.599 | 59,985 / 3.598 |
| Lapso de `Tiempo(s)` en CSV / Hz / intervalo p95 (ms) | 59,991 / 59,976 / 17,000 | 59,979 / 59,971 / 17,000 |

| Segmento / hueso | p95 T1 (ms) | p95 T2 (ms) | Sobrescritas T1 / T2 |
|---|---:|---:|---:|
| Cadera / Hips | 16,166 | 16,403 | 122 / 35 |
| Pecho / Chest | 15,294 | 14,395 | 18 / 79 |
| Brazo Izquierdo / LeftUpperArm | 15,808 | 16,185 | 45 / 64 |
| Antebrazo Izquierdo / LeftLowerArm | 15,488 | 16,382 | 77 / 55 |
| Brazo Derecho / RightUpperArm | 15,316 | 14,667 | 3 / 26 |
| Antebrazo Derecho / RightLowerArm | 16,219 | 16,112 | 114 / 54 |

La oferta por nodo fue de 60,000–60,001 Hz (3.600 tramas por nodo y toma); el retraso p95 máximo por nodo fue 0,601 ms. Las tres tramas todavía en cola al corte de la toma 2 se aceptaron durante el drenaje. La tasa del fotograma y la del CSV coinciden en este escenario por la estrategia de registro por `LateUpdate`; la telemetría suma seis fuentes independientes.

| Memoria (bytes) | Toma 1 | Toma 2 |
|---|---:|---:|
| Unity ocupada: medianas temprano → tardío | 168.757.461 → 168.895.038 (+137.577) | 168.511.638 → 168.681.973 (+170.335) |
| Unity reservada: medianas temprano → tardío, y pico | 242.733.056 → 242.733.056 | 242.733.056 → 242.733.056 |
| Pico ocupado de Unity | 168.895.157 (69,6 % de la reserva) | 168.683.285 (69,5 %) |
| Heap gestionado: medianas temprano → tardío | 22.472.704 → 22.585.344 (+112.640) | 22.333.440 → 22.921.216 (+587.776) |

Las 60 lecturas de cada toma incluyen las ventanas 0–10 y 50–60 s; en cada una hubo 24 colecciones de generación 0 entre la primera y la última lectura. Los contadores de memoria privada y conjunto residente de `Process` devolvieron cero; no son mediciones válidas de RAM del proceso en este Player. Se usan ocupación/reserva del asignador de Unity y heap gestionado. El incremento durante un minuto no caracteriza sesiones largas ni se midió el pico del guardado.

## Presupuestos de comparación para H-040

Comparar **ambas tomas** en el mismo equipo, configuración y con el mismo banco. Estos márgenes están redondeados a partir del peor valor de las dos tomas; sirven para detectar regresiones, no como especificación física.

| Control | Presupuesto por toma |
|---|---|
| Carga comparable | 3.600 ofrecidas por nodo, 59,9–60,1 Hz de oferta por nodo y p95 de retraso de oferta ≤ 1,5 ms por nodo (peor base: 0,601 ms). Misma resolución, calidad, foco y límite de FPS. |
| Latencia lectura → pose | p95 ≤ 20 ms global **y en cada hueso** (peor base de un hueso: 16,403 ms). Verificar a la vez la cobertura de pose. |
| Cadencia | Wall p95 ≤ 19 ms (peor base: 16,777 ms); ≥ 59 FPS efectivos y ≥ 59 filas/s de `Tiempo(s)`, con toma completa y CSV guardado. |
| Integridad y cobertura | 21.600 aceptadas al terminar el drenaje, cero descartes de cola, rechazos y pendientes finales. Sobrescrituras antes de pose ≤ 3 % agregado y ≤ 5 % por hueso (peor base: 1,75 % y 3,39 %, respectivamente); registrar pendientes al corte aparte. |
| Memoria, ventanas 0–10 y 50–60 s | Incremento de mediana ≤ 2 MiB tanto para Unity ocupada como para heap gestionado (crecimientos máximos 0,17 y 0,56 MiB). Incremento de reserva ≤ 8 MiB (reserva estable en ambas tomas). Informar también niveles absolutos y picos para detectar un coste trasladado al calentamiento. |

Las variaciones de sobrescrituras por hueso entre tomas muestran que la fase del emisor y del fotograma importa aun con la misma carga. Una diferencia pequeña de p95, por sí sola, no demuestra una mejora. La decisión de H-040 debe basarse en un cambio repetible o en la capacidad de prueba que aporte la separación, además del banco de apertura, fragmentación, fallo, reapertura y cierre.

## Cómo cotejar la evidencia

| Criterio de H-039 | Evidencia |
|---|---|
| Escenario y mediciones | `equipo.json`, `player.log`, `captura.png`, `muestras.csv`, `frames.csv`, `memoria.csv` de cada toma. |
| Repetición y presupuestos | Las dos carpetas de toma contienen `resumen.txt` y el `sesion.csv` escrito por el grabador. Los presupuestos se aplican a la misma configuración de equipo y carga. |
| Alcance y aislamiento | Receta en `docs/verification.md`, anclajes en el runner y temporales de compilación separados del árbol de trabajo. |

El cotejo independiente quedó en `cotejo-datos.log`: 23.400 identidades únicas por proceso, 3.600 medidas por nodo, orden de etapas y un solo primer uso por hueso y fotograma; CSV distintos, numéricos, de 23 columnas y PNG de 1536 × 864. Recalculó los p95 a partir de las marcas; el último decimal del p95 de pose de la toma 1 difiere en 0,001 ms por el redondeo al imprimir. Los valores de las tablas corresponden a `resumen.txt`.

## Comandos

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\preparar_desarrollo.ps1 -DryRun
powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1 -RequireUnity
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run_captura_h039.ps1 -Revision 36219fd
powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1 -RequireUnity
```

Avatar validado y preflight inicial/final con salida 0 (`preflight-cierre.log` incluye los tres tests base verdes). La importación y compilación Windows x64 terminaron en `compilar.log`. La primera importación de desarrollo detectó un guard de compilación que excluía la clase de medida en el Editor; se corrigió antes del build y de las dos tomas informadas. No quedaron procesos de Unity ni del Player del banco, ni claves de la identidad de ensayo o su directorio de datos. La evidencia física sigue fuera del alcance de estas dos tomas.
