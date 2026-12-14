# H-049 — Captura física con varios nodos y pérdida controlada

**Resultado:** tres nodos físicos en **COM5**, captura nominal, pérdida selectiva, comparación del tramo válido y nueva toma después de recuperar el nodo. El [Player instrumentado](impl_H-049-build.md) se compiló para Windows x64 a partir de `414f75a` (versión del proyecto `0.1.0`, Unity `6000.5.8f1`, SHA-256 de `SINCO.exe` `ed6bda55ad55566d1c4e1af4498a0907fc2a7545a77a1651d08ac01026f402d3`). Se usó el avatar original autorizado. La versión exacta grabada en el hardware no se leyó; los informes del receptor son compatibles con `sketch_oct23a`.

## Lectura física previa al Player

En una lectura exclusiva del receptor durante 32 s a 1.000.000 baudios se observaron tres MAC:

| MAC | Tramas de texto recibidas |
|---|---:|
| `5C:CF:7F:12:85:17` | 1.949 |
| `CC:50:E3:3B:C4:81` | 1.954 |
| `CC:50:E3:6E:56:C8` | 1.970 |

Los tres informes periódicos presentaron cero perdidos por nodo y cero descartes globales por tamaño o por cola del receptor. La lectura quedó en `%LOCALAPPDATA%\Temp\opencode\H049-fisico-20261214-133822\receptor-base.txt`. El puerto se cerró al terminar. Estos conteos pertenecen al receptor y a la lectura directa, antes de la toma en el Player.

## Configuración física en el Player

El perfil Press banca plano mostró los tres nodos en línea en Preparación, pero **Guardar e iniciar** enfocó un slot sin MAC: el perfil exige completar sus seis asignaciones. Se reinició la copia aislada en **Configuración manual**, con Cadera (#4, `CC:50:E3:3B:C4:81`), Brazo Izquierdo (#2, `5C:CF:7F:12:85:17`) y Antebrazo Izquierdo (#5, `CC:50:E3:6E:56:C8`). Los demás slots quedaron sin asignar. Captura mostró `En línea · 3/3`; la toma nominal inició con **3 sensores y 2 ángulos**.

## Tomas nominal y cortada

| Toma | Duración de `Tiempo(s)` | Filas | Ventana de contadores del Player | Tramas aceptadas (#4 / #2 / #5) |
|---|---:|---:|---:|---:|
| Nominal, tres nodos | 59,972 s | 3.599 | 61,222 s | 3.673 / 3.693 / 3.695 |
| Corte al apagar el #4 | 19,435 s | 1.167 | 21,085 s | 1.227 / 1.274 / 1.270 |
| Nueva toma tras recuperar el #4 | 8,634 s | 519 | 9,034 s | 610 / 982 / 1.148 |

Las ventanas de tramas se calcularon entre el resumen por segundo anterior al inicio y el posterior al guardado; por eso son más largas que el tramo de CSV. Ambas tuvieron cero descartes y rechazos del Player. El receptor informó cero descartes por tamaño y cola. Sus contadores acumulados de perdidos por secuencia se mantuvieron en 3 / 1 / 0 durante las ventanas del ensayo; estos valores incluyen actividad anterior. Hubo seis tramas retiradas de la cola del Player al aplicar la configuración antes de la toma, sin incremento durante la grabación.

Al apagar Cadera, Captura mostró **Señal parcial · 2/3**, COM5 abierto recibiendo tramas, y **Tramo guardado · 2 ángulos — Falta: Cadera**. En el mismo hilo del Player, el contador de Cadera quedó fijo en 10.509, mientras brazo y antebrazo siguieron avanzando. El CSV cortado conserva el encabezado y orden de las 12 columnas de la nominal: tiempo, hombro y codo izquierdos y tres ejes por cada nodo. Los dos archivos tienen filas numéricas completas, tiempos crecientes y los mismos bloques de sensor. La huella de la toma cortada antes de compararla es `5a4d197beac68dddcfb8e153c29b96dbdf6dd98c411a1a608577726ffb759cb1`.

## Recuperación y comparación

Al volver a alimentar el #4, su contador volvió a avanzar en el mismo hilo de COM5 y la vista pasó a **En línea · 3/3** sin reintento. El motivo de la última toma siguió visible. **Comparar esta sesión** precargó `SesionMoCap_2026-12-14_13-52-37-076.csv` con procedencia **Grabada en esta sesión**. En modo manual, se eligió el CSV nominal como referencia. La línea de comando del proceso auxiliar, hijo del Player, confirma que recibió la ruta original de cada archivo. Tras el análisis, la toma cortada conservó la misma huella.

Resultados mostró **89,48 % de similitud angular en 2 de 2 series** (59,97 s frente a 19,43 s en pantalla) y guardó tres PNG. Al regresar a Captura se abrió una nueva sesión de puerto, se grabó con los tres nodos y se guardó el tercer CSV con las mismas 12 columnas y cero descartes o rechazos del Player durante su ventana. Los recuentos de esa tercera ventana corresponden a tramas procesadas; el ensayo no caracteriza su cadencia en el emisor.

## Evidencia y límites

- `%LOCALAPPDATA%\Temp\opencode\H049-fisico-20261214-133822\`: `Player.log`, lectura directa, capturas de Preparación, toma nominal, corte y recuperación, tres CSV originales, `cotejo-csv.json`, `contadores.json`, `dtw-proceso.json`, `resultados-final.png` y `Graficos/`.
- `C:\MoCap\H049-player\`: compilación, huellas, diferencias de la copia instrumentada y prueba del auxiliar. Las muestras físicas se conservan separadas de la evidencia sintética de H-039.
- `preflight-cierre.log` registra las tres pruebas base y el preflight de Unity con salida 0. `limpieza.log` registra el cierre del Player, la liberación de COM5 y el retiro de ejecutables, entorno y datos aislados tras copiar la evidencia.
- El ensayo cubrió tres nodos físicos con configuración manual. No mide pérdida de bytes en el driver, funcionamiento con seis nodos en un perfil ni precisión angular física. La similitud DTW compara los ángulos registrados entre estas tomas.

## Protocolo de ensayo

1. **Preparación.** Identificar el COM actual del receptor USB y comprobar que está libre. Usar 1.000.000 baudios. Inventariar cada nodo por MAC y slot; se necesitan al menos dos, preferiblemente los seis de un perfil. Elegir una asignación que produzca al menos un ángulo con los nodos disponibles. Usar un Player Windows x64 de una revisión identificada, con el auxiliar DTW y con preferencias y grabaciones de prueba aisladas. Registrar revisión, versión de Unity, versión y huella del Player, puerto, perfil, MAC por slot y firmware conocido. Apagar y encender solo el nodo elegido debe ser posible sin tocar la alimentación del receptor ni la de los demás.
2. **Toma nominal.** Esperar a que el calentamiento de los nodos termine y comprobar señal en los slots asignados. Grabar aproximadamente 60 segundos, mover los segmentos y guardar. Registrar duración observada y duración y filas del CSV; son medidas distintas del número de tramas. Durante la toma, contar tramas válidas por MAC en el lector del Player y registrar por separado descartes de su cola y rechazos observables del procesamiento. `Conexion` no publica estos totales en el log normal; si se necesitan, usar contadores en una copia de ensayo sin sustituir el puerto físico ni registrar cada trama en el log. Conservar el diff de la instrumentación. Registrar también los deltas de los informes `[STATS]` del receptor que se reciban durante el ensayo, indicando si la ventana de cada informe difiere de la toma. Un contador ausente queda como no disponible. Una lectura directa previa del COM puede confirmar las MAC; debe cerrarse antes de abrir el Player.
3. **Pérdida selectiva.** Iniciar otra toma con el mismo perfil y los mismos slots. Dejar varios segundos válidos y apagar solo el nodo elegido. Registrar el momento del corte y comprobar que el receptor sigue abierto y los demás nodos siguen transmitiendo. Capturar el motivo que muestra SINCO, esperar la escritura del CSV y cotejar su encabezado y orden de columnas con la toma nominal. Comprobar que el CSV termina en el tramo válido: tiempos crecientes, sin filas añadidas durante la pérdida. Guardar ambos CSV originales.
4. **Recuperación y comparación.** Volver a alimentar el nodo y esperar a que reaparezca su señal; verificarlo con una tercera toma que se pueda iniciar y guardar. Desde la toma cortada, si contiene ángulos, usar **Comparar esta sesión** antes de grabar la tercera toma. Cotejar que el archivo evaluado sea el CSV exacto de la toma cortada (ruta y SHA-256), con el perfil aplicado y la toma nominal como referencia. Guardar el resultado, incluida la cobertura. Si no ofrece comparación, registrar qué ángulos faltan y repetir con una asignación que produzca ángulos.

## Evidencia que se debe conservar

- Inventario del ensayo, logs del Player y del receptor, ventanas de conteo y descartes observables por etapa.
- Capturas de señal nominal, motivo de corte, recuperación y selección del CSV exacto. CSV originales y sus huellas, informe y gráficas DTW.
- Carpeta de evidencia física aparte del banco sintético de H-039. La prueba verifica captura, corte y recuperación; el movimiento del avatar y la puntuación DTW no miden precisión angular.
