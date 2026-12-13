# Revisión independiente H-040 — Frontera de intervalo y vigencia en `Conexion`

**Veredicto: aprobado. Recomendación: `done`.**

Revisé los tres criterios del [backlog](../feature_list.json), el [reporte de implementación](impl_H-040.md), el diff de `Conexion.cs`, los dos archivos nuevos de producción y de `tests/`, los cambios de `tests/run_perfil_ejercicio.ps1` y `tests/run_captura_h039.ps1`, la documentación y la evidencia local. Contrasté con [CHECKPOINTS](../CHECKPOINTS.md), [convenciones](../docs/conventions.md) y la [evidencia por área](../docs/verification.md#ci-y-evidencia-por-área). No edité producción, backlog ni trabajo ajeno y no relancé Unity: los archivos de evidencia bastan. Recalculé con Python 3.13 estándar los intervalos de sesiones largas, el cruce de `uint`, la equivalencia con la regla anterior, los p95 de pose y fotograma, las sobrescrituras y las medianas de memoria a partir de los CSV crudos.

Evidencia usada:

- Pruebas focales y banco: `%LOCALAPPDATA%\Temp\opencode\H009-05817d74\`.
- Comparación con H-039: `%LOCALAPPDATA%\Temp\opencode\H039-5e8a2f38416346f5bb8eca28a81b83f5\`.

## Veredicto por criterio

### 1. Frontera registrada y justificación del único límite — aprobado

- El reporte identifica la frontera exacta: `Conexion.CalcularIntervaloMuestra` mezclaba el timestamp `uint?`, `Time.realtimeSinceStartup`, `Mathf.Clamp` y cuatro diccionarios privados (`ultimoTimestampSensor`, `contadorPaquetes`, `tiempoInicioCalculo`, `dtEstimadoSensor`). El diff confirma que solo se extrajo esa regla y que se eliminaron los cuatro diccionarios; no se movieron transporte, hilo de lectura, cola, decodificador, Madgwick, mapeo ni montaje.
- La justificación es de capacidad de prueba y no de rendimiento, como exige la etapa 2 del [plan de calidad](../docs/plan-calidad-arquitectura.md#dirección-de-la-arquitectura): el reporte dice expresamente que H-039 no atribuye coste a este cálculo, no afirma mejora de latencia y solo reclama una prueba directa que antes no existía. Comprobé que esos dos `PASS` nuevos no existían en el banco anterior y que ahora se invocan sin escena.
- El conteo de anclajes que el reporte atribuye a H-039 es correcto: `tests/run_captura_h039.ps1` aplica ocho `Editar-Copia` sobre `Conexion.cs` (lectura, cola, proceso, aceptación, rechazos, pose) más uno en el controlador de huesos; la política de intervalo no necesitó ninguno.

### 2. Extracción, pruebas de puerto conservadas y comparación con H-039 — aprobado

**Equivalencia con la regla previa.** Reimplementé en Python con aritmética `float32` la regla del HEAD `4b47a31` (cuatro diccionarios, incluido el estado de llegada) y la comparé con `PoliticaIntervaloMuestra.Calcular` sobre 200.000 eventos aleatorios que mezclan timestamp y «sin timestamp», con deltas de 0, 1, 2, 16, 17, 150, 151 ms, desorden, `2^24`, `2^32-1`, cruces y llegadas de 0 a 5 s. **Diferencias: 0.** La equivalencia cubre:

- primera muestra con timestamp → nominal 0,016667 s; delta 0 ms → 0,004 s; deltas de 16/17 ms literales;
- `delta > 0 && delta <= 150` → `Acotar(delta/1000, 0,003, 0,035)`; el equivalente `Acotar` reproduce `Mathf.Clamp` también en el caso no numérico (comparaciones falsas, devuelve el valor);
- 151 ms, desorden y cruce de `uint` → nominal, actualizando el último timestamp igual que antes;
- respaldo por llegada: primera llegada nominal, ventana de 1 s, reinicio de contador e inicio, topes 0,002/0,1 s.

**Estado por MAC y limpieza.** `Conexion` conserva un `EstadoIntervaloMuestra` por MAC en `estadosIntervalo`; `ReiniciarRecepcion` lo limpia junto con los demás diccionarios (línea 250) y `CalcularIntervaloMuestra` pasa `Time.realtimeSinceStartup` desde el consumidor. `ReintentarPuerto`, `CerrarPuerto`, `OnDisable` y `OnApplicationQuit` no vaciaban los diccionarios viejos y siguen sin vaciarlos: el estado se reinicia en el siguiente `ReiniciarRecepcion`/`OnEnable`. Es la misma semántica previa, sin regresión; el estado queda acotado a una entrada por MAC. `PoliticaIntervaloMuestra.cs` no contiene `Time`, `Mathf`, `UnityEngine`, `PlayerPrefs` ni referencias a escena (verificado por búsqueda).

**Pruebas de puerto.** Los tres `captura-*.log` de 640 × 480, 1536 × 864 y 3840 × 1080 contienen `[H-023] PASS Connection` y `[H-023] PASS cierre entre escenas, demora =750 ms`. Leí el test para confirmar que el marcador no es vacío: cubre puerto guardado ausente, puerto ocupado sin abrir otro COM (líneas 197–202), reintento que reabre el mismo COM conservando ediciones y perfil (203–217), fallo y cierre por desconexión (678–689), línea fragmentada en dos bloques (774–777), reintento tras fallo de lectura, cierre efectivo con `PuertoSerieSimulado.Abiertos == 0` y pérdida de puerto durante la grabación (882–931). Es decir, las cinco pruebas exigidas —apertura, fragmentación, fallo, reapertura y cierre— se ejecutaron contra el `Conexion` nuevo en los tres tamaños.

**Comparación con los presupuestos de H-039.** Cotejé la tabla del reporte con `resumen.txt`, y recalculé desde `muestras.csv`, `frames.csv`, `sesion.csv` y `memoria.csv` los valores principales:

| Control | Presupuesto | Toma 1 | Toma 2 |
|---|---|---:|---:|
| Aceptadas tras drenaje / descartes / rechazos | 21.600 / 0 / 0 | 21.600 / 0 / 0 | 21.600 / 0 / 0 |
| Aceptadas por nodo | 3.600 | 3.600 × 6 | 3.600 × 6 |
| p95 lectura → pose global (recalculado) | ≤ 20 ms | 16,0246 | 16,2691 |
| Peor hueso, p95 (recalculado) | ≤ 20 ms | 16,4989 (Chest) | 16,5911 (RightLowerArm) |
| Sobrescrituras = aceptadas − primeras aplicadas | ≤ 3 % / ≤ 5 % por hueso | 341 (1,58 %); peor 160/3.600 (4,44 %) | 224 (1,04 %); peor 141/3.600 (3,92 %) |
| Wall p95 (recalculado de `frames.csv`) | ≤ 19 ms | 16,716 | 16,709 |
| FPS y filas/s de `Tiempo(s)` | ≥ 59 | 59,974 | 59,983 |
| Foco | todos los fotogramas | 3.598/3.598 | 3.599/3.599 |
| Unity ocupada: mediana 0–10 s → 50–60 s | ≤ 2 MiB | +108.460 B | +104.636 B |
| Heap gestionado: misma ventana | ≤ 2 MiB | +215.040 B | +344.064 B |
| Reserva de Unity: crecimiento / pico | ≤ 8 MiB | 0 / 242.733.056 B | 0 / 242.733.056 B |

El p95 global y por hueso coinciden con `resumen.txt` al decimal. Las sobrescrituras se verifican por diferencia entre aceptadas y primeras aplicadas, no solo por el texto. Las medianas de memoria de ventanas de 10 lecturas difieren en 1 B de las del reporte porque el promedio de los dos valores centrales se redondea; el orden de magnitud y el presupuesto no cambian. La diferencia frente a H-039 es la que declara el reporte: +0,256 ms y +0,122 ms de pose global, wall p95 −0,036/−0,068 ms, sin cambio de integridad. Todos los presupuestos se cumplen. La toma 1 se acerca al límite de 5 % por hueso (4,44 %), y el reporte lo dice en lugar de ocultarlo.

**Comparabilidad y huellas.**

- `git diff --stat 36219fd 4b47a31 -- "Tesis Unity"` no devuelve archivos: entre la base de H-039 y la base del candidato no cambió ningún asset ni ajuste del proyecto. El candidato mide la misma escena, calidad y resolución.
- `arbol-trabajo.txt` registra `revision=4b47a31…`, `modo=arbol de trabajo`, exclusión de `BorradorSesion.unity(.meta)` y los `git diff --stat`. Los SHA-256 superpuestos coinciden con el árbol actual: `Conexion.cs` `82558918…`, `PoliticaIntervaloMuestra.cs` `30B4BC55…`, su `.meta` `C9088C10…`. El cambio de `UniversalRenderPipelineGlobalSettings.asset` es solo espacios finales (el diff lo confirma).
- `-IncluirArbolTrabajo` está íntegramente dentro de `if ($IncluirArbolTrabajo)`; sin la opción no copia nada ni escribe `arbol-trabajo.txt`. Lo único que añade al modo por revisión es la clave informativa `arbol_trabajo: false` en `equipo.json`, que no altera la selección de fuentes.
- `player.log` de ambas tomas: `COM25` simulado, 1536 × 864, calidad Ultra, vSync 0, límite 60, `[H-039] PASS`, guardado en `MoCapHarness/SINCO_H039_<id>`. El build es Windows x64 Mono sin Development Build.

### 3. Ensayo sintético de sesiones largas y no cambio de protocolo — aprobado

El ensayo es un archivo y una ejecución separados (`VerificarIntervalosSesionesLargas`, log propio) y usa la regla de producción, no una copia. Recalculé los tres escenarios con la misma fuente de 60 Hz y deltas enteros de 16/17 ms:

| Sesión | Intervalos | Error absoluto medio | Error absoluto máximo | Deltas distintos del entero | Ceros / caídas al nominal | Primer delta distinto |
|---|---:|---:|---:|---:|---:|---:|
| 8 h | 1.727.999 | 0,2783 ms | 1,000 ms | 480.911 | 0 / 0 | 16.777.233 ms |
| 24 h | 5.183.999 | 0,7783 ms | 7,000 ms | 2.784.911 | 0 / 0 | 16.777.233 ms |
| Cruce de `uint` | 239 | — | — | — | 56 deltas cero; 1 negativo; 4 > 150 ms; 178 normales | — |

Coinciden exactamente con el reporte y con el log. Confirmé además que `(float)16777217u == (float)16777216u`, de modo que la primera pérdida de 1 ms está en `2^24 + 1` (≈4,66 h), y que en la secuencia de 60 Hz el primer delta distinto aparece en 16.777.233 ms. Las 56 caídas a 4 ms del cruce ocurren en cinco rachas (6, 14, 15, 14 y 7), no en una sola; el espaciado de `float` en el tramo muestreado (por debajo de `2^32`) es de 256 ms, no 512.

El ensayo no propone ni aplica cambio de representación: deja la propuesta de restar en entero/`ulong` para otra feature. El protocolo no cambió: no hay diff en `sketch_oct23a`, `sketch_oct23b`, decodificador, grabador ni formato CSV; solo `Conexion`, la regla nueva, tests y documentación. `docs/verification.md` y `docs/architecture.md` describen la decisión, la receta y el límite de forma consistente con la evidencia.

## Hallazgos

- **Bloqueantes o mayores:** ninguno.
- **Menor — explicación del cruce de `uint` en el reporte.** `impl_H-040.md` dice «cerca de `2^32` el espaciado es de 512 ms, por eso 56 muestras seguidas dan delta 0». El tramo muestreado está por debajo de `2^32`, donde el espaciado es de **256 ms** (512 ms aplica desde `2^32` en adelante, que el ensayo no alcanza antes de envolver), y las 56 caídas no son consecutivas: son rachas de 6, 14, 15, 14 y 7. La tabla del reporte, el log y `docs/verification.md` («56 de 239 muestras dan delta 0… una da delta negativo») sí son correctos. Conviene corregir esa frase al cerrar; no afecta a la caracterización ni al veredicto.
- **Menor — inventario de archivos del reporte.** El reporte afirma «No se editaron `feature_list.json`, `progress/current.md`, `progress/history.md`», pero el árbol de trabajo contiene cambios en los dos primeros (paso a `in_progress` y nota de sesión). Son coherentes con el preflight del líder y están dentro del alcance del arnés, no del implementador; la frase es inexacta y el inventario debería incluirlos como cambios ajenos.
- **Menor — ajuste local preexistente no mencionado.** `Tesis Unity/ProjectSettings/QualitySettings.asset` tiene un cambio sin confirmar (`antiAliasing: 2 → 0`, fecha 2026-12-05, anterior a H-039) que el reporte no menciona. No afecta la comparación: `git archive` toma `ProjectSettings` de la revisión y la superposición solo cubre `Assets`, así que ambas tomas usaron el valor versionado. Aun así, un build futuro desde el árbol actual no reproduciría la configuración medida; conviene decidir si se confirma o se revierte, en una tarea aparte.
- **Observación — borrados con `-IncluirArbolTrabajo`.** La superposición copia modificados y nuevos, pero un archivo borrado en el árbol se registra como `ausente=` y se deja la versión de la revisión, sin fallar. No ocurrió en esta corrida; endurecerlo es opcional.
- **Observación — cobertura de la prueba focal.** No afirma la recuperación tras un único timestamp desordenado dentro del mismo estado (sí la recuperación tras el cruce). La regla recupera porque actualiza el último timestamp antes de comparar, y lo verifiqué en el contraste aleatorio; el caso no es un defecto.
- **Observación — estado al cerrar.** `CerrarPuerto` no vacía `estadosIntervalo`, igual que antes no vaciaba los cuatro diccionarios. Se reinicia en el siguiente `ReiniciarRecepcion`/`OnEnable`; no hay crecimiento sin límite. Se documenta para que no se lea como omisión nueva.
- **Observación de entorno.** Quedan en el workspace cambios ajenos no versionados (`.agents/skills/`, `skills-lock.json`, escena `BorradorSesion.unity`) y residuos históricos de bancos anteriores en `%TEMP%`, incluidos varios `Proyecto MoCap`. No provienen de H-040 ni entraron en la medición; los del banco de esta tarea sí se retiraron.

## Comprobaciones de cierre

- `.\init.ps1`: código 0, `[OK] Entorno listo`, 50 features con una sola `in_progress` (H-040), presets de 13 slots y 11 ejercicios, tres suites base verdes. Advertencias de hardware esperables en este equipo (sin `Tesis.exe`, `arduino-cli`, COM3 ni COM6).
- `.\init.ps1 -RequireUnity`: código 0, `Preflight de Unity paso`. El `.meta` nuevo tiene GUID único en el proyecto y no rompe referencias.
- Pruebas focales: `intervalo-muestra.log` contiene `[H-040] PASS politica de intervalo sin escena`; `intervalos-largos.log` contiene `[H-040] PASS intervalos de sesiones largas` y los resúmenes recalculados.
- Banco de Captura: `PASS` de H-032, H-037, H-033, H-022, H-023, H-025, H-038 y H-009; H-040 presente en los tres tamaños.
- `git diff --check` acotado a los archivos versionados de la entrega: limpio. Los `.cs` nuevos usan LF sin BOM y salto final, como `Conexion.cs`.
- Aislamiento y limpieza: preferencias y datos bajo `MoCapHarness/SINCO_H039_<id>`; `HKCU:\Software\MoCapHarness` sin claves; sin carpetas `SINCO_H039_*`; sin procesos `Unity`, `CapturaH039` ni `bee_backend`; el directorio de evidencia del candidato solo conserva logs, CSV y PNG; sin `temporal/` ni Player. `Conexion.cs`, la política y su `.meta` superpuestos coinciden byte a byte con sus hashes.
- Firmware y gestor de presets intactos (`git status` no los toca); no hay secretos, depuración ni temporales dentro del repositorio.

## Límites de lo probado

- No repetí la importación ni el Player: usé los archivos de evidencia y recalculé desde los CSV. No recalculé las 21.600 identidades de muestra ni los pendientes al corte; esos valores se leen de `resumen.txt` y coinciden con el reporte, mientras que p95, sobrescrituras, wall, foco, filas y memoria sí se recalcularon.
- La comparación es sintética, de 60 s por toma, desde la lectura simulada. No mide ESP-NOW, USB, driver, firmware, presentación física, VRAM, guardado ni fugas en sesiones reales.
- El ensayo de sesiones largas usa una fuente ideal de 60 Hz con deltas enteros de 16/17 ms; no reproduce jitter, fase ni la pérdida del timestamp del receptor. Caracteriza el defecto de precisión; no lo corrige, y así queda declarado.

**Recomendación:** `done`. Corregir la frase del cruce de `uint` y añadir al inventario los dos archivos del arnés modificados por el líder; ninguna de las dos cosas exige rehacer la medición ni las pruebas.
