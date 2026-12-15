# H-053 — Diagnóstico por toma

`GrabadorDatosCSV` conserva una instantánea por toma y publica `SesionMoCap_<id>.diagnostico.json` al lado del CSV. Un fallo del auxiliar deja el CSV en su ruta, muestra un aviso en Captura y mantiene disponible Comparación. El vídeo conserva el ID final del CSV.

## Datos y límites

- Esquema **1**, UTF‑8: `csv` es solo el nombre final; `versionSinco` y `versionUnity` provienen de `Application`; `puertoAlInicio` queda fijado al comenzar. `duracionObservadaSegundos` usa el reloj monotónico del proceso desde el inicio hasta la detención o decisión de corte, incluso si se recortan filas o si el guardado termina mucho después.
- `sensores` enumera los pares slot y MAC admitidos al iniciar. `tramasAceptadas` cuenta las publicaciones de `Conexion` durante la observación, incluso si se aceptan varias en un fotograma, si no se escriben en una fila o si no rescatan una brecha de continuidad. Solo se cuentan las MAC de la toma; la instrumentación no introduce un mapa por MAC. `motivoCorte` conserva la decisión de continuidad (`Normal`, `Falta: …`, `Pausa en la captura` o `Sin orientación: …`).
- `descartesPlayer` es la diferencia de contadores acumulativos de la misma instancia de `Conexion`. Se distinguen líneas excesivas, fragmentos sin terminar al cerrar, vaciados por saturación/reinicio/cierre, rechazos del decodificador, norma inválida después de filtro/mapeo y excepciones del procesamiento. Los avisos conocidos de arranque y estadística del receptor no pasan a la cola; el prefijo histórico de una trama `[OK]{…}` conserva su significado. Las pérdidas de radio, firmware, USB y driver no son medibles aquí. El trabajo pendiente al detenerse puede concluir fuera de la ventana y no se contabiliza retroactivamente.
- `filasPublicadas` y `filasRecortadas` son del grabador. El recorte usa la política vigente y el CSV conserva cabecera, filas seleccionadas, formato numérico y ruta de entrada a DTW.
- Se elige un ID que no esté ocupado por el CSV, el diagnóstico ni el vídeo. Los dos archivos se publican por separado desde temporales exclusivos; si otro proceso gana la carrera por el nombre del diagnóstico después de publicar el CSV, se conserva ese archivo ajeno y se indica el fallo del auxiliar. Un CSV fallido no crea diagnóstico. El reintento reutiliza los mismos datos en memoria, con el nombre final que corresponda.

## Archivos y verificación

- Producción: `Tesis Unity/Assets/Scripts/Conexion.cs` y `Tesis Unity/Assets/Scripts/GrabadorDatosCSV.cs`.
- Banco: `tests/VerificarPerfilEjercicio.cs`, `tests/DiagnosticoSerieSimulado.cs`, `tests/PuertoSerieSimulado.cs` y `tests/run_perfil_ejercicio.ps1`. `tests/run_captura_h039.ps1` conserva los puntos de medición sobre la revisión original y sobre el código con los nuevos contadores.
- `.\preparar_desarrollo.ps1 -DryRun` reconoció el avatar original; el preflight inicial `.\init.ps1 -RequireUnity` pasó las tres suites de PowerShell. No había COM3/COM6 ni se usó hardware para este banco.
- `python -B tests/verificar_analizador.py` pasó con FastDTW 0.3.4 desde la rueda local y `MPLBACKEND=Agg`: cálculo, cobertura, CSV legado, gráficas, JSON del analizador y entradas inválidas. La caché de Matplotlib de la prueba se eliminó.
- Primera corrida de comprobación: `%LOCALAPPDATA%\Temp\opencode\H009-b609e0bb`. Pasaron las fases batch de perfiles y reinicio y el overlay de 640 × 480. El límite externo de ejecución interrumpió la vuelta de overlays antes de completar los tres tamaños. Se conservaron sus logs, capturas y archivos de prueba; la copia del proyecto y sus preferencias se retiraron.

## Banco del candidato final

`.\tests\run_perfil_ejercicio.ps1 -VerificarOverlayCaptura -PythonPath <rueda-local-de-FastDTW>` abrió e importó el proyecto aislado con el avatar original en Unity **6000.5.8f1**. Evidencia en `%LOCALAPPDATA%\Temp\opencode\H009-8d2db451`. `sha256-fuentes.txt` registra las fuentes verificadas y `preflight-final.log` muestra `.\init.ps1 -RequireUnity` verde al cierre.

El banco usó el hilo serial de producción con un puerto simulado para ensamblado y saturación, e inyección directa al método de procesamiento para controlar el orden de las muestras en el corte selectivo. `perfiles.log` contiene los seis marcadores H‑053:

| Caso | Resultado comprobado |
|---|---|
| Nominal | Un sensor por slot, una trama aceptada por sensor y seis filas en el CSV; no hubo descartes ni recorte. Motivo `Normal`, ventana de 0,100 s. |
| Pérdida selectiva | `Falta: Brazo Izquierdo`; el antebrazo siguió aportando tramas y sus datos quedaron en el CSV. Se conservaron seis filas y se recortaron seis. Las 113 líneas de cola, dos excesivas y los rechazos de decodificador, cuaternión y excepción se registraron por separado. Los avisos inyectados no se contaron. |
| Pausa y orientación | Se conservaron los motivos existentes; la ventana de la prueba de pausa fue 0,421 s aunque el CSV solo publicó el tramo anterior. |
| Ausencia de CSV | Sin señal asignada, sin muestras y ante el primer intento fallido de escritura, no apareció otro diagnóstico. |
| Fallo auxiliar | Se introdujo un archivo ajeno entre la publicación del CSV y el movimiento del JSON. El CSV quedó disponible para comparar, se mostró el aviso, se conservó el archivo ajeno y se eliminó el temporal propio. |
| Reintento y traspaso | Los datos quedaron fijados al detener. El reinicio de recepción contabilizó 50 líneas y conservó las tramas aceptadas antes y después. Tras un fallo del CSV y colisiones separadas con CSV, MP4 y JSON, se publicó el par `_3` sin alterar los archivos previos. Comparación recibió exactamente esa ruta y se cotejaron los bytes con el temporal del primer intento. |

La excepción del indexador `UnityEditor.Search` al iniciar Play quedó en `perfiles.log`; el recorrido posterior alcanzó todos los marcadores de la feature.

El runner final terminó con código 0. También pasaron reinicio, decodificación, continuidad, política de intervalos, presentación de sensores, orquestación DTW y overlays de Captura **640 × 480**, **1536 × 864** y **3840 × 1080**, incluidos montaje, teclado y precarga de la sesión para Comparación. Tras la salida de los procesos se eliminaron el proyecto copiado con `Library`, los temporales y las preferencias del banco. Se conservaron `*.log`, `H022-PNG/`, `H051/` y `Registros_MoCap/` con los CSV y JSON. `git diff --check` pasó en los archivos de la entrega.

## Rendimiento en el Player

Se ejecutó `run_captura_h039.ps1 -Revision 5ffdfaf` con y sin `-IncluirArbolTrabajo`, dos tomas de 60 s con seis nodos simulados por versión. La superposición del candidato llevó los dos scripts de H-053 y el cambio local de solo espacios de URP; no incluyó la escena borrador ni la calidad local. Ambas corridas terminaron con código 0. Los logs y mediciones están bajo `%LOCALAPPDATA%\Temp\opencode`: candidato `H039-ab3cc1c31a8c4121b922819ae50da119`, base `H039-ad9edb3bffd4444d80facddc6cc3ec56`, resumen de ambas `H053-rendimiento-a5d7fb87`. El runner retiró los Players y copias temporales.

| Medida por toma | Base `5ffdfaf` | H-053 |
|---|---:|---:|
| Tramas aceptadas | 21.600 / 21.600 | 21.600 / 21.600 |
| Descartes de cola y rechazos | 0 / 0 | 0 / 0 |
| Latencia lectura → pose p95 (ms) | 16,067 / 15,880 | 15,884 / 16,101 |
| Fotograma p95 (ms) | 16,728 / 16,725 | 16,704 / 16,704 |
| Muestras reemplazadas antes de pose (total) | 307 / 363 | 303 / 252 |
| Máximo reemplazado en un segmento | 1,78 % / 3,08 % | 6,42 % / 4,58 % |

En una toma, Antebrazo Derecho concentró 231 de las 3.600 muestras del segmento y superó el presupuesto histórico de 5 % por hueso. El total de reemplazos de esa toma quedó por debajo del de la base; las cuatro tomas tuvieron todos los fotogramas con foco. La comparación no establece si cambió sistemáticamente la distribución por segmento. Un reemplazo previo a la pose corresponde a una trama aceptada y es distinto de un descarte o rechazo. El banco mide el flujo durante la toma y no el coste de escribir el JSON al final.
