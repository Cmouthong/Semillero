# H-070 (R2) · Ejes físicos del nodo #2

El banco del 20 de diciembre de 2026 distinguió tres pares de caras y tres ejes de giro en la señal del receptor. Los signos se invirtieron al invertir el movimiento. El orden de las inclinaciones deducido de la gravedad difiere del guion: en los ciclos completos se elevó primero el borde y luego se bajó hacia la horizontal. El ensayo caracteriza la señal y sus marcos; no justifica modificar firmware ni mapas.

## 1. Identidad, trazas y reproducción

**Criterio 1: evidencia de reposo, seis caras y giros de ida y vuelta conservada.** Según el registro del líder y el operador, se usó un único lector del receptor USB CP210x en COM5 a 1.000.000 baudios. El operador confirmó el nodo #2; su MAC de emisor `5C:CF:7F:12:85:17` coincide con el [inventario](../docs/presets.md#identificación-física-de-los-sensores) y con todas las tramas completas analizadas. El nodo arrancó inmóvil sobre la mesa. Se leyó la telemetría serie previa a la fusión de Unity: aceleración en g y giro en °/s, con el sesgo inicial ya restado por el emisor.

**Ruta local:** `%LOCALAPPDATA%\Temp\opencode\H070-20261220-185739`.

- `00-reposo.txt`: reposo inicial. `00-receptor.txt`: registro separado del enlace, con un fragmento inicial ilegible o truncado y tres líneas `[STATS]`. El corte de estadísticas registra `rx=5844`, `perdidos=0`, cero descartes por tamaño y cero por cola llena. Es el alcance de ese corte, no una garantía para todas las tomas.
- `01-ida-A.txt` a `06-ida-F.txt`: A, B, C, D, E, F hacia el techo. `07-vuelta-F.txt` a `12-vuelta-A.txt`: F, E, D, C, B, A; `09b-vuelta-D-quieta.txt` repite D tras detectar movimiento en `09-vuelta-D.txt`.
- `13-giro-C.txt`, `14-giro-E.txt`, `15-giro-plano.txt`: inclinación sobre C, inclinación sobre E y giro en el plano de A, respectivamente. `resumen.md` conserva la descripción del operador y el resumen de la prueba.

**Cómo repetir con objetos cotidianos** ([plan CAFA](../docs/plan-calibracion-funcional.md#banco-de-un-nodo)):

1. Usar una mesa, un libro cerrado como horizontal, una pared como vertical y una correa para el montaje corporal posterior. Con Captura y el Monitor Serie cerrados, identificar el COM del receptor real y la MAC del emisor moviendo solo el nodo de prueba. Dejarlo quieto durante el arranque. Guardar la salida ASCII del único lector en archivos por toma, incluidos reposo y estadísticas.
2. Dibujar la placa con A (módulo visible) al frente y B al reverso. **C es el borde izquierdo que marcó el operador en su vista original.** Girar el dibujo para poner C arriba y distinguir D (opuesto), E (derecha en esta nueva vista) y F (izquierda). Las dos menciones de «izquierda» corresponden a vistas distintas. Sostener el nodo por bordes rígidos, sin cargar pines, cables o batería. Orientar cada cara hacia el techo durante 5 s, repetir en orden inverso y conservar los 3 s centrales para el cálculo. Si se mueve, guardar el intento y repetir.
3. Empezar a registrar antes del primer movimiento, con A arriba y C lejos del cuerpo. Bajar C y volver a A arriba, repetir con E y luego girar C a la derecha visto desde arriba sin inclinar A y volver. Hacer tres ciclos por gesto, orientativamente 2 s por trayecto y 2 s quieto en cada extremo. Anotar inicio, sentido físico y retorno de cada fase, especialmente en el giro plano, cuya gravedad no distingue derecha de izquierda. El libro y la pared sirven de guía visual; no hace falta medir ángulos ni flashear.

## 2. Contraste cuantitativo

**Criterio 2: mapa e inversión repetibles; discrepancias localizadas.** Se recalcularon métricas fuera de línea con Python 3.13 (`python -`, biblioteca estándar), leyendo únicamente líneas completas `{MAC,t,ax,ay,az,gx,gy,gz,mx,my,mz,T}`. El `t` es entero en ms, marcado por el [receptor al recibir el paquete](../sketch_oct23a/sketch_oct23a.ino), no un reloj del IMU. La revisión conserva el orden de las filas, no interpola ni aplica permutaciones.

### Continuidad y reposo

- **Continuidad dentro de cada archivo:** 10.101 tramas completas de esa MAC en 17 tomas; 10.084 intervalos consecutivos, mediana de 17 ms, rango de 0 a 53 ms y sin retrocesos. Como recuento descriptivo, hubo 18 `Δt ≥ 30 ms` y 7 `Δt = 0`. No se calcularon intervalos entre archivos.

  | Toma | `Δt ≥ 30 ms` | `Δt = 0` | Máximo |
  |---|---:|---:|---:|
  | `04-ida-D` | 1 | 2 | 53 ms |
  | `09-vuelta-D` | 10 | 0 | 38 ms |
  | `09b-vuelta-D-quieta` | 6 | 4 | 42 ms |
  | `13-giro-C` | 1 | 1 | 48 ms |
  | Las demás tomas | 0 | 0 | ≤28 ms |

  En `04` y `13`, el intervalo máximo va seguido de timestamps iguales. Un salto de `t` por sí solo no permite contar paquetes perdidos. Conservar los deltas y apartar estas ventanas para comprobar vigencia en el piloto, en vez de interpolarlas o asumir una cadencia exacta.
- **Reposo inicial:** 423 muestras en 7,03 s; `Δt` de 14 a 19 ms. Media XYZ de aceleración `(+0,052; +0,039; +0,964) g`, media de su norma `0,966 g`. Media XYZ del giro `(+0,06; −0,01; +0,03) °/s`, norma de la media `0,07 °/s`, RMS vectorial `0,13 °/s` y pico `0,31 °/s`. El RMS es `sqrt(media(||giro||²))`; la norma de la media estima el residual de giro en este reposo. En los segundos `[24, 31)` de las tres tomas de giro, ya quietas, el RMS vectorial fue de `0,16–0,17 °/s`.

### Seis caras y repetición de D

Para cada cara: seleccionar `|t − (t_primero + t_último)/2| ≤ 1500 ms` (179–181 muestras); sacar la media de aceleración por componente, la media de su norma y el RMS vectorial del giro. Las cifras describen las trazas, sin incertidumbre metrológica estimada.

| Cara | Canal dominante | Media del canal, ida / vuelta (g) | Media de la norma, ida / vuelta (g) | RMS de giro, ida / vuelta (°/s) |
|---|---|---:|---:|---:|
| A | +Z | +0,964 / +0,963 | 0,966 / 0,963 | 0,13 / 0,15 |
| B | −Z | −1,107 / −1,107 | 1,108 / 1,107 | 0,15 / 0,26 |
| C | −X | −0,961 / −0,959 | 0,964 / 0,969 | 1,02 / 1,39 |
| D | +X | +1,035 / +1,036 | 1,040 / 1,039 | 1,22 / 1,61 |
| E | +Y | +1,038 / +1,038 | 1,040 / 1,043 | 0,37 / 2,21 |
| F | −Y | −0,960 / −0,961 | 0,962 / 0,964 | 0,56 / 2,29 |

Para D, la columna de vuelta usa `09b`. En `09`, la media siguió siendo `+1,035 g` en X, pero el RMS fue `5,04 °/s` y el pico `17,9 °/s`. La repetición bajó el RMS a `1,61 °/s`, con un pico todavía de `10,6 °/s`. C, D y los retornos E/F sirven para identificar el canal dominante, pero esas ventanas movidas quedan fuera de la referencia de quietud. Para el piloto se debe tomar un reposo nuevo con el montaje firme.

Los tres pares invirtieron signo en el mismo canal, y el valor dominante de cada cara cambió menos de `0,003 g` entre rondas. La diferencia de magnitud entre caras opuestas se repitió: `≈0,07–0,08 g` en X y Y y `≈0,14 g` en Z (A ≈`+0,96 g`, B ≈`−1,11 g`). No se aisló la causa ni se estimó una corrección del acelerómetro con este banco manual.

### Giros: fase y signo proyectado

Intervalos `[inicio, fin)` en segundos desde la primera trama de cada archivo, elegidos al revisar los pulsos y las mesetas de aceleración. Se proyectó el giro sobre el eje previsto (`giro · e_X/Y/Z` en la base positiva del receptor), sin restar otro sesgo. Cada celda da **media firmada / RMS** de esa proyección, en °/s y redondeados a la unidad. En todas las ventanas de la tabla el RMS proyectado superó 2,5 veces el RMS ortogonal combinado (`sqrt(media(giro_ortogonal_1² + giro_ortogonal_2²))`).

| Traza / eje | Ciclo | Primera fase: ventana → media / RMS | Segunda fase: ventana → media / RMS |
|---|---:|---|---|
| C / Y | 1 | 4–5,75 → +48 / 55 | 6,75–8,75 → −43 / 58 |
| C / Y | 2 | 9,75–11,50 → +48 / 66 | 12,75–14,75 → −42 / 62 |
| C / Y | 3 | 17–18,75 → +48 / 63 | 20–21,75 → −47 / 74 |
| E / X | inicial | 0–1,25 → +69 / 82 | 1,50–3,25 → −52 / 64 |
| E / X | 1 | 4,50–6 → +60 / 78 | 7,50–8,75 → −72 / 81 |
| E / X | 2 | 10,25–12 → +52 / 68 | 13,25–14,50 → −72 / 82 |
| E / X | 3 | 16–17,50 → +63 / 76 | 18,50–19,50 → −90 / 101 |
| Plano / Z | inicial | 0–0,75 → −145 / 166 | 2–3,50 → +131 / 147 |
| Plano / Z | 1 | 4,25–5,50 → −146 / 165 | 6,25–7,75 → +130 / 159 |
| Plano / Z | 2 | 8,25–10 → −112 / 139 | 10,50–12 → +128 / 148 |
| Plano / Z | 3 | 12,50–14 → −134 / 178 | 14,25–15,75 → +127 / 166 |

- **C:** con A arriba, elevar el borde C da `+Y`; bajarlo da `−Y`, de acuerdo con la regla de la mano derecha y el mapa de caras. En los tres ciclos completos se pasó de `aZ ≈ +0,96 g` a `aX ≈ −0,96 g` (C arriba) en la primera fase y se recuperó A arriba en la segunda. El archivo empieza con una bajada hacia A arriba (`0–2,25 s`: media `−37 °/s`, RMS `48 °/s` en Y); se dejó fuera de los tres pares. En el tercer retorno hubo un repunte de signo opuesto; la proyección siguió siendo negativa en el 86 % de sus muestras.
- **E:** elevar el borde E da `+X` y bajarlo da `−X`. Las mesetas de `aY ≈ +1,04 g` (E arriba) alternaron con `aZ ≈ +0,96 g` (A arriba). La primera fila arranca ya en movimiento. En C y E los signos por **sentido físico** concuerdan con `resumen.md`, pero el orden **ida/vuelta** de los ciclos completos es el inverso del guion «bajar desde A arriba y volver».
- **Plano:** se repite `−Z / +Z`; la media de `aZ` por fase se mantiene entre `0,956` y `0,961 g`. Desde arriba con A arriba, `−Z` es horario (C a la derecha desde la posición inicial descrita en el resumen) y `+Z` es antihorario. La inversión se comprueba en la traza; la posición inicial y el rumbo de retorno no se verifican con gravedad ni quedaron marcados por fase. Se excluye el par inicial, que empieza en movimiento, al contar tres repeticiones completas.

Antes de usar estos resultados como referencia de una fase dirigida en H-072, registrar el reposo de inicio y marcar cada salida y retorno con su sentido observado, de modo que se pueda cotejar el gesto con la señal. No reutilizar las ventanas movidas ni los arranques recortados como referencias. El banco identifica canales y signos; no mide exactitud angular, rumbo absoluto ni deriva en una toma larga.

## 3. Segmento y continuación

**Criterio 3: etiqueta y ubicación separadas; montaje por confirmar en H-072.** La etiqueta **#2** identifica la MAC, no el segmento. La prueba de mesa no asignó un hueso. Después, el operador informó que colocó el nodo en el **brazo derecho**; para usar `RightUpperArm` se debe comprobar físicamente que la correa lo fija **entre el hombro y el codo**, que no desliza y que Captura muestra esa MAC en ese slot. Si no está ahí, recolocarlo y volver a adquirir el reposo. La confirmación del plano, sentido y retorno del avatar mediante gestos reservados corresponde a [H-072](../docs/plan-calibracion-funcional.md#piloto-y-decisión).

**Verificación documental:** `.\init.ps1` al inicio y al cierre (6/6 pruebas del arnés); cotejo de las trazas locales sin abrir el puerto. Único archivo de la entrega: `progress/impl_H-070.md`. Quedan para el piloto la ubicación exacta, las marcas de fase y la validación en Captura; para H-076, el ensayo temporal de deriva antes de decidir sobre firmware.
