# H-080 — Continuidad de Captura

**Riesgo R3.** Rama `feat/H-080-continuidad-de-captura`, base `7182ea8`. H-080 es la única feature en curso. La toma cambia su publicación y el contrato de entrada a DTW. Esta implementación responde a los [cinco hallazgos de la revisión inicial](review_H-080.md#hallazgos).

## Entrega y decisiones

1. **Límites de adquisición.** `Conexion.cs` y `ContinuidadToma.cs` ordenan inicio, admisión de bloques y detención con el mismo bloqueo. El registro de la toma es independiente de la cola acotada de pose: `GrabadorDatosCSV.cs` guarda las líneas asignadas y decodificables que completó el lector, incluidas las pendientes al detener y las descartadas para pose por saturación, reinicio o cierre. El TSV identifica esas omisiones y distingue una pausa de Unity de un tramo sin sondeo serie. El CSV angular solo incluye medidas de pose nuevas y válidas.
2. **Cronología de lotes.** `ContinuidadToma.cs` conserva los límites observados del PC. Un salto del reloj del receptor se registra como `corte_receptor`, con los dos sellos del PC y los dos contadores del receptor; no retrodesplaza la recepción de un bloque anterior ni se calcula entre aperturas diferentes del COM. `VistaCapturaMoCap.cs` conserva la toma al perder señal y permite reintentar el mismo puerto.
3. **Auxiliar de Comparación.** `TrabajoComparacion.cs`, `ResultadoComparacion.cs` y `comparar_sesiones.py` negocian `ContinuidadV1`. Si el EXE anterior no confirma la capacidad, Comparación prueba el respaldo Python. El auxiliar compatible informa la falta de series con muestras como error de datos. La prioridad del EXE con CSV legados se conserva.
4. **Contrato común.** `ContratoSesion.cs`, `HistorialSesiones.cs`, `TomaCsv.cs` y `comparar_sesiones.py` aplican a `ContinuidadV1` ancho exacto, cabeceras no ambiguas, reloj no negativo y no decreciente, y medidas finitas o vacías. Los CSV legados conservan sus reglas. `calcular_dtw.py` excluye las celdas sin observación de la distancia y el rango; las gráficas dejan los huecos en su posición. `analizar_repeticiones.py` no interpola ciclos.
5. **Publicación y colisión tardía.** `GrabadorDatosCSV.cs` publica primero el TSV y después el CSV, sin reemplazos. El nombre del TSV incluye el `IdContinuidad` de la toma, que también figura en ambos archivos. Si un escritor externo gana el nombre del CSV y bloquea el borrado del TSV candidato, el CSV ajeno no referencia ese TSV. El reintento conserva los datos y publica el par bajo otro nombre. `.diagnostico.json` sigue siendo auxiliar.

[Contrato](../docs/contrato-sesion.md) · [Recorrido](../docs/app_flow.md) · [Banco aislado](../docs/verification.md#unity).

## Verificación del candidato corregido

Las carpetas de evidencia se indican relativas a `%LOCALAPPDATA%/Temp/opencode/`. `H080-correccion-fuentes/sha256-fuentes.txt` identifica las fuentes C# y Python del candidato corregido.

| Criterio | Prueba y resultado |
|---|---|
| Arranque y cierre | `powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1 -RequireUnity`: seis tests y preflight correctos al iniciar y al cerrar. `.\preparar_desarrollo.ps1 -DryRun` confirmó el par del avatar. Se enumeró COM3 sin abrirlo desde este banco. Pasaron `git diff --check 7182ea8`, `python -B tests/verificar_wiki.py` y `python -B tests/verificar_referencias.py`; logs en `H080-reanudacion-83035498/`. |
| T10–T11: 1, 3 y 6 módulos, pérdidas parcial y total | Banco aislado `.\tests\run_perfil_ejercicio.ps1 -VerificarContinuidad -PythonPath <FastDTW>`, Unity 6000.5.8f1. |
| T12: datos originales, límites y reintento | El banco de Unity cubre el cierre con una trama pendiente, las líneas fuera de ventana, saturación y cola perdida para pose al fallar el puerto. Coteja la entrada tras variar sensibilidad e inyecta un fallo de publicación y una colisión con el TSV bloqueado. |
| T13: lotes, pausa y reanudación | `dotnet run --project tests/ContinuidadToma.csproj --artifacts-path <temporal>`: pasó continuidad pura, incluidos múltiples saltos en el mismo bloque, preservación de la primera entrega, wrap, reapertura y límites del registro. Pasó Historial con casos válidos, ambiguos y legados. Evidencia: `H080-puras-9405dc52/dotnet-final.log`. |
| T13: compatibilidad y DTW | `python -B tests/verificar_contrato.py`: pasó la interoperabilidad de cinco CSV emitidos en C#, incluida la toma con huecos; rechazó ancho excesivo o corto, Euler inválido, reloj ausente o inválido, marca errónea, ID cambiante, comillas mal formadas, cabeceras duplicadas y series sin observaciones. Evidencia: `H080-py-ae0cb88e/contrato-final.log`. La suite `python -B tests/verificar_analizador.py` pasó con las fuentes del producto; la prueba focal añadida de la CLI confirmó el aviso de capacidad, similitud de **100 %** al comparar una referencia legada con una toma sintética con huecos, y rechazo de la serie vacía con código 1 y sin JSON (`H080-analizador-c4a9c91c/analizador.log` y `protocolo.log`). |
| Compilación de fuentes | Roslyn 8.0.318 del Editor 6000.5.8f1, con respuestas Bee adaptadas a las fuentes actuales: producto y banco compilaron. Aparecieron el diagnóstico informativo `USG0001` por el archivo auxiliar del generador omitido en esta compilación directa y el aviso `CS0618` de `VerificarVistaComparacion.cs`. Logs: `H080-reanudacion-83035498/roslyn-Assembly-CSharp*.log`. Se retiraron las respuestas y los binarios temporales. |

La primera importación de esta reanudación (`H080-63022864/importar.log`) no llegó a ejecutar el banco: Bee agotó la espera y un archivo abierto impidió la limpieza automática. Se retiraron esa copia y sus preferencias al liberarse el archivo. El runner cierra el árbol de procesos de su propio Editor si agota el tiempo.

## Límites y pruebas pendientes

- El sello del PC corresponde al bloque que completa la línea, no al instante exacto de recepción de cada byte. Los datos describen lo observado por el Player; no atribuyen una pérdida a radio, firmware, USB o driver. Una línea descartada antes de ensamblarse o imposible de decodificar no es una trama asignada.
- Una terminación forzada o un bloqueo externo de borrado puede dejar un TSV huérfano. Ningún CSV lo referencia salvo que declare su identificador y comparta el nombre base. Las líneas y filas permanecen en memoria hasta guardar o descartar.
- El banco simulado usa un ejecutable de prueba para el protocolo y el analizador Python real para el respaldo y Resultados. Quedan a cargo del líder la prueba del auxiliar autónomo actualizado, el rendimiento, el banco físico T10–T13 y la revisión del operador. `tests/verificar_analizador.py --ejecutable <ruta>` comprueba el protocolo con el binario real y con CSV legado y de continuidad.

### Comprobaciones adicionales de la corrección

- El caso del revisor `0,10 / 1,35 / 1,35` falló antes de corregir `ContinuidadToma`. Pasaron después la reproducción, varios cortes de receptor en un lote, cruce `uint`, reapertura, límites exactos de admisión y conservación de líneas retiradas de pose. La repetición C#–Python pasó también los negativos de comillas y cabecera duplicada y el control de campos auxiliares en legado (`H080-correccion-fuentes/contrato.log`).
- `H080-correccion-fuentes/dotnet.log` y `preflight-cierre.log` conservan lógica pura y preflight final con código 0; pasaron también wiki, referencias y `git diff --check`.
- `H080-protocolo-win-a00d1f51/protocolo.log` verifica `TrabajoComparacion` y `ProcesoAnalisisWindows` sin Editor: prioridad con legado, respaldo Python real, error de datos sin segundo análisis, auxiliar compatible sin respaldo y aviso de actualización cuando solo hay un EXE legado. El EXE de esa prueba es un sustituto del protocolo, no un auxiliar autónomo empaquetado.
- `H080-publicacion-win-3891e5a5/colision.log` ejecuta el método de publicación de producto con una barrera antes del movimiento de CSV y datos sintéticos: un fallo simple no deja parciales; una colisión tardía con borrado bloqueado deja un huérfano no referenciado y publica el par con otro nombre, identificador coincidente y sin temporales.
- El runner H-039 conserva sus anclajes de `leer()`, `Enqueue((lineas[i], llegada))`, `ProcessData(linea.Texto)` y `TramaAceptada` (una coincidencia cada uno). Ajustar el de saturación para instrumentar `TryDequeue(out var omitida)` dentro de su bloque, conservando `registroToma?.OmitirPose(omitida.Texto, omitida.Llegada, "saturacion")`. No se editaron los archivos de medición.

### Correcciones de la segunda revisión

- Captura muestra los módulos cuyo corte se detectó al reanudar fotogramas y ya se había recuperado. El aviso exige entregas a ambos lados en la misma apertura y sondeo continuo en ese intervalo. La lógica pura verificó la exclusión de intervalos sin sondeo. El banco `H080-dfc99561/continuidad.log` pasó en Unity, con un caso de aviso separado de la saturación de la cola de pose y los casos de 1, 3 y 6 módulos, reintento y Resultados.
- El lector Python valida y convierte los seis blancos ASCII admitidos por el lector C# alrededor de números `ContinuidadV1`. La prueba de contrato C#–Python pasó la regresión de tabulación vertical y salto de página (`H080-correccion-fuentes/contrato-aviso-y-blancos.log`).
- El auxiliar autónomo se construyó con la receta de empaquetado; `python -B tests/verificar_analizador.py --ejecutable <auxiliar>` salió con código 0 (`H080-auxiliar-ebf0e6f5/analizador-final.log`). Con `PATH` reducido a System32 y `PYTHONPATH` vacío, el ejecutable comparó una referencia legada y el CSV de seis módulos: publicó `__SINCO_CONTINUIDAD_V1__`, el informe y cuatro series (`continuidad-sin-python.log`). Ese resultado es sintético. Las huellas de fuentes y del ejecutable están en la misma carpeta.

### Aviso bajo saturación de la cola

- La tercera revisión mostró que dos entregas distantes de la cola de pose podían simular un corte pese a que el lector recibió tramas intermedias. El aviso comprueba ahora los intervalos entre líneas decodificables del mismo módulo en el registro del lector. Una prueba pura confirmó que omitir una trama para pose no produce un falso corte, y que otro módulo sin entregas sí conserva su aviso.

## Rendimiento del candidato

Unity 6000.5.8f1, D3D11, Player gráfico a 1536 × 864 y 60 FPS. Tres tomas por escenario, cada una de 60 s tras 10 s de calentamiento, con seis módulos simulados a 60 Hz. Todos los fotogramas tuvieron foco.

| Escenario | P95 de fotograma Unity (ms) | Mediana (ms) |
|---|---|---:|
| Base `7182ea8` nominal | 16,691 · 16,721 · 16,784 | 16,721 |
| Candidato nominal | 16,721 · 16,731 · 16,725 | 16,725 |
| Candidato con cortes | 16,712 · 16,711 · 16,725 | 16,712 |

**+0,024 %** nominal (límite +10 %). El banco aceptó las 21.600 tramas ofrecidas en cada toma nominal y las 19.500 ofrecidas en cada toma con cortes, sin descartes de cola ni rechazos. La ventana estricta de grabación del CSV y TSV empieza al pulsar y termina al detener: los tres TSV con cortes guardaron 19.495–19.497 líneas y registraron los siete huecos programados de unos cinco segundos (uno parcial y seis simultáneos). Quedó la misma toma después de ambos retornos. El límite de 60 FPS domina la medida; no representa coste de CPU aislado. Evidencia `H039-f95fb4c4` y `H039-e145e5c1`; las copias y preferencias temporales se retiraron.

## Banco físico

- **Un módulo, 31 de diciembre de 2026:** COM3, `CC:50:E3:6E:56:C8` en Brazo Derecho, asignado por MAC porque las etiquetas físicas difieren del inventario. Antes de entrar se leyeron 601 tramas en 10 s. En una sola toma, Captura mostró pérdida total a las 11:48:26 y recuperación a las 11:49:22, y publicó el CSV al detener. Se reabrieron el CSV (98,655 s, 4.398 filas) y el TSV asociado por identificador: 2.588 tramas originales, 1.015 antes y 1.573 después del corte. El hueco de 55,526 s quedó identificado para Brazo Derecho (16,915–72,441 s), con cero celdas Euler rellenas en las 2.510 filas interiores comprobadas tras el margen de vigencia. Es una toma de solo telemetría. Evidencia en `H080-fisico-ba9f8970/toma-fisica-1/` y `fisico-nodo5-e0c3c37a.log`.
- **Tres módulos, 31 de diciembre de 2026:** COM3, Cadera `D8:F1:5B:15:3D:F1`, Brazo Derecho `CC:50:E3:6E:56:C8` y Antebrazo Derecho `5C:CF:7F:12:85:17`. El CSV de 126,018 s y 5.365 filas conservó hombro y codo derechos y 13.124 tramas originales. El corte parcial de Brazo Derecho duró 39,342 s: sus Euler y ambos ángulos quedaron vacíos en las filas interiores, mientras Cadera y Antebrazo Derecho aportaron tramas nuevas. Durante los 33,935 s de pérdida simultánea no hubo tramas ni medidas retenidas en el interior. La vista avisó de la pérdida parcial, total y del retorno antes de guardar la misma toma. El analizador autónomo abrió ese CSV físico con la referencia sintética de press banca y puntuó las dos series observadas. Ese resultado no evalúa precisión ni ejecución del ejercicio. Evidencia `H080-fisico-ba9f8970/toma-fisica-3/`.
- El operador abrió **Comparar esta sesión** desde Captura. La copia aislada generó el gráfico global y los de hombro y codo derechos a las 12:12:18–19; se conservaron en `toma-fisica-3/graficos-desde-unity/`. La llamada directa al auxiliar se guardó en otra carpeta y no generó estos archivos.
- **Seis módulos, 31 de diciembre de 2026:** además de los tres anteriores, Pecho `E8:DB:84:BC:8A:69`, Brazo Izquierdo `5C:CF:7F:12:80:EF` y Antebrazo Izquierdo `5C:CF:7F:12:8C:0E`. El CSV reabierto contiene 6.602 filas en 148,914 s y cuatro ángulos medidos; el TSV correspondiente conserva 33.783 tramas. Durante el corte parcial de Brazo Derecho (45,876 s), los otros cinco siguieron aportando tramas y se midieron hombro y codo izquierdos; no se repitieron medidas del brazo afectado ni de los ángulos derechos. Los seis huecos del corte total se solaparon 33,933 s y el interior no contiene tramas ni celdas de medidas rellenas. Los seis módulos volvieron a entregar en la misma toma. El log confirma los avisos de pérdida parcial, total y recuperación escalonada. Evidencia en `H080-fisico-ba9f8970/toma-fisica-6/` y `fisico-seis-*.log`.
- En la toma de seis, el operador confirmó expresamente que distinguió en Captura la pérdida parcial, la pérdida total y la recuperación.
- Se cerró la copia aislada, se liberó COM3 y se retiraron el proyecto de prueba y sus preferencias; los CSV, TSV, diagnósticos, vídeos, gráficas y logs se conservan en la carpeta de evidencia.
