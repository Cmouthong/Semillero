# Revisión independiente H-039 — Línea base de Captura

**Veredicto: aprobado. Recomendación: `done`.**

Revisé los tres criterios del [backlog](../feature_list.json), el [reporte de implementación](impl_H-039.md), los tres archivos nuevos de `tests/` y la [receta de verificación](../docs/verification.md#línea-base-de-captura-con-seis-nodos-simulados-h-039), con los [checkpoints](../CHECKPOINTS.md), las [convenciones](../docs/conventions.md) y la [evidencia por área](../docs/verification.md#ci-y-evidencia-por-área). La evidencia local está en `%LOCALAPPDATA%\Temp\opencode\H039-2568e4a7d20e480b87cc1306ef9acab0`. Recalculé los resultados desde los cuatro CSV de cada toma con Python estándar en modo lectura, sin ejecutar de nuevo el banco ni Unity.

## Veredicto por criterio

### 1. Escenario y mediciones — aprobado

- `equipo.json`, `compilar.log`, los dos `player.log` y los PNG acreditan la revisión `36219fdc559ac408f784f1c5a32ef3edc5be5952`, build Windows x64 Mono correcto, Unity 6000.5.8f1, D3D11 en la RTX 3050, ventana de 1536 × 864, calidad Ultra, vSync 0 y límite 60 FPS. Cotejé las huellas del lock archivado y del avatar. Los logs identifican `EscenaCapturaMoCap`, **Press banca plano**, seis sensores y el COM25 simulado; los PNG muestran el avatar, **Con carga externa**, sensibilidad 50 % y la sesión guardada. Son capturas posteriores al drenaje, de ahí el 0/6.
- En `muestras.csv` comprobé 23.400 identidades consecutivas por proceso, 23.400 pares MAC/timestamp únicos, seis correspondencias distintas nodo/MAC/hueso y 300 muestras de calentamiento más 3.600 medidas por nodo. Las marcas respetan el orden oferta → lectura → encolado → proceso → resolución/aceptación. Cada aceptación acabó en primer uso o sobrescritura; para cada sobrescritura la marca coincide con la siguiente aceptación del mismo nodo. Comprobé como máximo un primer uso por hueso/fotograma y, donde `frames.csv` contiene los dos límites del fotograma, que la aplicación está dentro del intervalo correspondiente.
- El runner marca la lectura completa al volver de `leer()`. La aceptación se marca después de publicar o mutar `IMUData` en `Conexion`; la escritura de la rotación y el vínculo MAC/hueso se comprueban en `LateUpdate` en el mismo hilo de Unity. El gancho queda después de las dos asignaciones de la rama guiada por sensor. El p95 usa solo primeros usos. Las sobrescrituras dejan de ser candidatas a pose individual y pueden haber contribuido a la fusión.

| Cotejo desde los datos crudos | Toma 1 | Toma 2 |
|---|---:|---:|
| Ofrecidas / leídas / encoladas / procesadas / aceptadas tras drenaje | 21.600 en cada etapa | 21.600 en cada etapa |
| Descarte de cola / rechazo / lectura sin encolar | 0 / 0 / 0 | 0 / 0 / 0 |
| Primer uso / sobrescritas | 21.221 / 379 | 21.287 / 313 |
| Pendientes al corte: lectura / cola / pose | 0 / 0 / 0 | 0 / 3 / 0 |
| Pendientes tras drenaje: lectura / cola / pose | 0 / 0 / 0 | 0 / 0 / 0 |
| P95 lectura → pose, global (ms) | 15,7685 | 16,1472 |
| P95 de fotograma en reloj real (ms) | 16,7524 | 16,7770 |
| Crecimiento de mediana: Unity ocupada / reserva / heap gestionado (bytes) | +137.577 / 0 / +112.640 | +170.335 / 0 / +587.776 |

En la segunda toma, las tres muestras al corte solo estaban encoladas; las tres pasaron por el parser y llegaron a pose durante el drenaje. En `memoria.csv` hay 60 lecturas por toma, diez por ventana comparada y 24 colecciones de generación 0 entre primera y última lectura. La reserva permanece en 242.733.056 bytes y los picos ocupados de Unity son 168.895.157 y 168.683.285 bytes. Los dos contadores de `Process` dieron cero en todas las lecturas; no sirven para estimar RAM del proceso.

### 2. Repetición, comparabilidad y presupuestos — aprobado

- Ambos logs apuntan al mismo Player de la copia. Los CSV crudos tienen exactamente las mismas identidades, MAC, huesos, timestamps de trama y calendario relativo de oferta, incluidos los cinco segundos de calentamiento. Los dos `frames.csv` tienen fotogramas consecutivos y todos con foco. Los dos registros muestran inicio, detención, publicación y `[H-039] PASS`. Los CSV publicados tienen huellas distintas, 23 columnas (tiempo, cuatro ángulos articulares y seis tríos de sensor), datos finitos y tiempos estrictamente crecientes.
- En ambas tomas se ofrecieron y leyeron ≈360 tramas/s agregadas (≈60 por nodo); se aceptaron 360,000 y 359,950 tramas/s dentro de la ventana. La duración de la grabación en reloj real fue 59,995 y 59,985 s. Los FPS efectivos fueron 59,976 y 59,971; `Tiempo(s)` da 59,976 y 59,971 filas/s a partir de 3.599 y 3.598 filas, con p95 de intervalo de 17 ms. Se verificaron independientemente los tres ritmos.
- Los presupuestos de H-040 admiten ambas tomas y su margen es explícito. Oferta 59,9–60,1 Hz/nodo y p95 de retraso ≤1,5 ms (peor: 0,6011 ms); pose ≤20 ms global y por hueso (peor hueso: 16,4028 ms); p95 de fotograma ≤19 ms y FPS y CSV ≥59. La sobrescritura máxima fue 1,75 % agregada y 3,39 % por hueso frente a límites de 3 % y 5 %. El máximo aumento observado de medianas fue 170.335 bytes de ocupación y 587.776 de heap frente a 2 MiB por contador; la reserva no creció frente al margen de 8 MiB. Coinciden las exigencias de integridad final. La variación por hueso entre tomas justifica revisar cobertura junto al p95 y exigir un resultado repetible antes de atribuir mejoras pequeñas a un cambio.

### 3. Alcance, aislamiento y limpieza — aprobado

- `tests/run_captura_h039.ps1` exporta solo fuentes versionadas de la revisión con `git archive`, agrega el avatar autorizado y aplica los ganchos únicamente a la copia; exige el número esperado de anclajes. Los scripts de prueba viven fuera de `Tesis Unity/`; el build de ensayo usa sus defines y la activación requiere argumento e identidad `SINCO_H039_*`. El simulador de H-032 se instala antes de cargar escenas y entrega bloques completos desde memoria, sin abrir un COM físico.
- Los logs sitúan los guardados en `AppData\LocalLow\MoCapHarness\SINCO_H039_2568e4a7d20e480b87cc1306ef9acab0`. El runner elimina y verifica ausencia de PlayerPrefs y datos entre procesos. Comprobé ausencia de claves y carpetas `SINCO_H039_*`, de procesos `Unity`/`CapturaH039` y de `temporal/` tanto en la ejecución válida como en la primera compilación fallida. Quedaron los registros, CSV, PNG y metadatos de evidencia. El diff de H-039 no incorpora cambios de producto ni de firmware o presets.
- La documentación acota latencia desde lectura simulada hasta la escritura del hueso y p95 de pared entre fotogramas, con sobrecoste de instrumentación. No acredita tiempos anteriores a la lectura, entrega física, latencia de pantalla, fragmentación, fallos del transporte, VRAM, pico al guardar ni fugas en sesiones largas. No se repitieron compilaciones de firmware ni pruebas con sensores, fuera del alcance de H-039.

## Hallazgos y cierre

- **Bloqueantes o mayores:** ninguno.
- **Menor — interpretación de `PASS`:** certifica que el recorrido guardó y produjo evidencia con las comprobaciones internas del banco. No aplica todos los presupuestos de H-040; un futuro cotejo debe contrastar expresamente ambas tomas con los límites del reporte. Los datos crudos de H-039 sí los cumplen.
- **Observación de alcance:** el árbol de trabajo contiene cambios ajenos a la entrega en ajustes gráficos de Unity, una escena `BorradorSesion` y archivos de skills. No forman parte de la revisión medida (`git archive` corrió sobre `36219fd`) ni del diff de pruebas/documentación de H-039; el `git diff --check` acotado a los archivos versionados de esta entrega está limpio.
- `.\preparar_desarrollo.ps1 -DryRun`: avatar preparado. `.\init.ps1 -RequireUnity`: entorno listo, las tres suites base verdes (incluidos presets) y preflight Unity correcto. H-039 es la única feature `in_progress`, identificada en `current.md`; `history.md` conserva el cierre anterior. La prueba específica está acreditada por el build exitoso y los dos Players archivados.
