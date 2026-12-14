# H-049 — Revisión independiente

**Veredicto: aprobado.** Se acreditan los tres criterios de H-049. Recomiendo `done`: toma física con tres nodos, guardado tras pérdida selectiva, recuperación y tercera toma, comparación del CSV cortado exacto y archivo separado de la evidencia física.

Fuentes: [informe físico](impl_H-049.md), [receta del Player](impl_H-049-build.md), [checkpoints](../CHECKPOINTS.md) y [evidencia por área](../docs/verification.md#ci-y-evidencia-por-área). La evidencia física está en `%LOCALAPPDATA%\Temp\opencode\H049-fisico-20261214-133822`; los diffs, logs y huellas del build están en `C:\MoCap\H049-player`.

## 1. Toma real con varios segmentos — cumplido

El build limpio instrumentado de `414f75aca0c84a3bea250f9cbb4460df3701a25f` registró `Build Finished, Result: Success` y código 0. El Player corrió en Unity `6000.5.8f1`; el proyecto de origen declara versión `0.1.0`. En fase 1 recalculé los SHA-256 de los cuatro archivos de `player.sha256` y del auxiliar de `auxiliar.sha256`: los cinco coincidieron. `Conexion.diff` instrumenta el lector serial físico y `Aislamiento.diff` separa los datos de la copia de prueba.

El Player abrió **COM5 a 1.000.000 baudios**. Se usó **Configuración manual** en las tres tomas porque Press banca plano requiere seis asignaciones de MAC. Los slots fueron #4 Cadera `CC:50:E3:3B:C4:81`, #2 Brazo Izquierdo `5C:CF:7F:12:85:17` y #5 Antebrazo Izquierdo `CC:50:E3:6E:56:C8`. En `receptor-base.txt`, la lectura directa previa de 32,002 s contiene **1.954 / 1.949 / 1.970** tramas en ese orden y tres informes `[STATS]` con cero perdidos y cero descartes por tamaño y cola. `nominal-grabando.png` y `nominal-guardada.png` muestran 3/3 y dos ángulos.

Recalculé en `Player.log` los deltas desde el último resumen anterior al inicio hasta el primero posterior al guardado; coinciden con `contadores.json`.

| Toma | Hilo en COM5 | Límites UTC del contador | Duración de la ventana | Tramas aceptadas #4 / #2 / #5 |
|---|---:|---|---:|---:|
| Nominal | 8 | 18:51:16.7533503 → 18:52:17.9758188 | 61,222 s | 3.673 / 3.693 / 3.695 |
| Corte | 8 | 18:52:36.0765289 → 18:52:57.1613770 | 21,085 s | 1.227 / 1.274 / 1.270 |
| Recuperada | 20 | 18:59:52.8409343 → 19:00:01.8747232 | 9,034 s | 610 / 982 / 1.148 |

Los descartes y rechazos observables del Player no aumentaron en ninguna ventana; `colaReinicio` ya estaba en 6 en el hilo 8 y en 3 en el hilo 20. Los informes de receptor revisados registran cero descartes por tamaño y cola. Los acumulados `perdidos` fueron **3 / 1 / 0** (#4 / #2 / #5) en los informes de la nominal y el corte y **16 / 9 / 17** en los informes de 18:59:51 y 19:00:01 UTC, en torno a la toma recuperada. Estos informes tienen su propia cadencia y los acumulados incluyen actividad previa. Las tramas aceptadas son una medida distinta de las filas del CSV; los contadores tampoco miden pérdidas no observables en el driver.

## 2. Pérdida selectiva, recuperación y comparación — cumplido

- **Corte.** `corte-grabando.png` muestra 3/3. En `corte-guardado.png`, COM5 sigue recibiendo, la señal está en 2/3 y el Player indica «Tramo guardado · 2 ángulos» y «Falta: Cadera». El log registra el motivo y el guardado. Entre 18:52:57.161 y 18:53:21.230 UTC en COM5, hilo 8, #4 quedó en **10.509** aceptadas; #2 subió **1.450** y #5 **1.448**. En el receptor, entre sus informes de 18:53:01 y 18:53:21 UTC, `rx` de #4 quedó en **58.184**; #2 subió **1.204** y #5 **1.203**.
- **Recuperación.** #4 volvió a avanzar en el mismo hilo 8 antes de navegar: **10.537** a las 18:54:35.570 UTC, **10.604** al segundo siguiente y **12.038** en el último resumen periódico previo a Comparación. `senal-recuperada.png` muestra 3/3 y Cadera en línea mientras conserva el resultado de la toma cortada. Después de comparar, la vuelta a Captura abrió COM5 en el hilo 20. El log registra inicio y guardado de otra toma con tres sensores y dos ángulos; `recuperada-guardada.png` muestra 3/3 y el nombre del tercer CSV.
- **Comparación.** `comparar-esta-sesion.png` muestra la cortada ya seleccionada como «Grabada en esta sesión». `dtw-proceso.json` identifica al auxiliar empaquetado (PID 12472, padre 15428) y sus dos argumentos: los **originales** de la nominal como referencia y la cortada como evaluada, en ese orden, dentro de `%USERPROFILE%\AppData\LocalLow\MoCapHarness\SINCO_H049\Registros_MoCap`. El hash de la cortada coincide con el cotejo previo a Comparación. El comando no lleva perfil de ejercicio ni usa referencia de catálogo. `resultados-final.png` registra **89,48 % de similitud angular DTW** y **2 de 2 series de la referencia** (hombro y codo izquierdos), con duraciones en pantalla de 59,97 s y 19,43 s. `Graficos\Sesion_14-12-2026_1` conserva la gráfica global y las dos individuales.

Los tres CSV tienen el mismo encabezado y orden: `Tiempo(s)`, `Hombro_Izq(deg)`, `Codo_Izq(deg)` y tres columnas Euler X/Y/Z `(deg)` para cada uno de `Cadera`, `Brazo_Izquierdo` y `Antebrazo_Izquierdo`. Verifiqué 12 campos por fila, tiempos estrictamente crecientes y coincidencia de SHA-256 entre cada original y su copia, antes de la limpieza.

| CSV | Filas sin encabezado | `Tiempo(s)` y mayor paso | SHA-256 |
|---|---:|---|---|
| `SesionMoCap_2026-12-14_13-51-17-723.csv` | 3.599 | 0 → 59,972 s; 0,017 s | `d633e9865e2aef9ba0f22dd9f51a5bfcddfaae2148c9235e689c3e41712f5678` |
| `SesionMoCap_2026-12-14_13-52-37-076.csv` | 1.167 | 0 → 19,435 s; 0,018 s | `5a4d197beac68dddcfb8e153c29b96dbdf6dd98c411a1a608577726ffb759cb1` |
| `SesionMoCap_2026-12-14_13-59-52-991.csv` | 519 | 0 → 8,634 s; 0,017 s | `a4a7320227221e3eba7b4c47c567a0630cdb93a6fa2eec32ab9e95639ea813be` |

El tramo cortado termina antes del guardado (18:52:56.773 UTC) según el timestamp nominal de inicio; sus cinco últimas filas aún registran variación de Cadera. Es coherente con el recorte a la última muestra válida en `GrabadorDatosCSV`. El CSV no fecha cada trama de origen y `corte-confirmacion-utc.txt` corresponde a una confirmación posterior al apagado. El ensayo no mide la latencia exacta del corte eléctrico.

## 3. Evidencia y límites — cumplido

- La carpeta física está separada del banco sintético y conserva los CSV, cotejos, lectura directa, logs del Player, comando del análisis, capturas y gráficas. El movimiento del avatar y la similitud DTW evidencian el recorrido de las dos series disponibles; no permiten inferir precisión angular ni evaluar ritmo, técnica o seguridad.
- El alcance es el receptor físico enumerado como COM5 y tres nodos con asignación manual. Los checkpoints históricos que nombran COM3 y la prueba de seis nodos no quedan acreditados por este ensayo.
- `preflight-cierre.log` registra `.\init.ps1 -RequireUnity` verde, tres suites base aprobadas y una sola feature `in_progress` en esa comprobación. `limpieza.log` registra el cierre y la retirada de la copia temporal (Player, auxiliar, entorno e identidad aislada) tras copiar la evidencia. La revisión no volvió a ejecutar el Player ni el auxiliar y no accedió al puerto.
