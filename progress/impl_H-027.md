# H-027 — Calidad de las tomas

- La selección de sensores con señal reciente y las columnas se fijan al pulsar Grabar. Los ángulos requieren los dos segmentos que definen su geometría; en cadera, un solo muslo respaldado produce una columna lateral. La falta de un par no impide grabar telemetría, pero sí impide ofrecer Comparar desde esa toma cuando no hay ángulos.
- El grabador se ejecuta después de la pose del avatar. Ante pérdida parcial o total, identifica el primer segmento faltante y guarda el tramo recortado al último instante común antes de la pérdida. El CSV no rellena Euler con ceros. Se preservan el formato compatible y `SinCargaExterna`.
- El avatar y el grabador comparten la validación del cuaternión que mueve cada hueso. Si una muestra fresca deja de ser aplicable al montaje, la toma se corta con el diagnóstico «Sin orientación». También se corta si llega una trama nueva tras una brecha de al menos 250 ms, aunque la trama sea válida ese mismo fotograma.
- Una pausa de al menos 250 ms del hilo que registra la pose también genera un tramo recortado. Se identifica como «Pausa en la captura» en lugar de atribuir la ausencia de fotogramas a los sensores. La prueba pausa el hilo principal durante 320 ms con tráfico serie simulado continuo.
- El banco aislado comprueba el corte de un brazo con el antebrazo aún transmitiendo, que un sensor tardío no cambie la cabecera, telemetría manual sin enlace, cadera unilateral, pérdida total y traslado exacto a Comparación. No cambia el analizador ni la interpretación de archivos legados.

## Verificación

- `.\init.ps1 -RequireUnity` pasó antes y después de la implementación.
- `python -B .\tests\verificar_analizador.py` pasó con las dependencias de DTW del banco local, incluidos los CSV legados y la cadera lateral.
- El banco de Unity en `%LOCALAPPDATA%\Temp\opencode\H009-550a1ed0` pasó importación, perfiles y reinicio. Su primer recorrido a 640 × 480 detectó que el diagnóstico de pérdida se recortaba. Con el rótulo ampliado pasaron las tres resoluciones (`captura-final-*.log`). Tras corregir orientación y brechas pasaron perfiles, reinicio y los tres tamaños (`calidad-231116468`), incluidos Euler no nulo, brecha con señal que vuelve y orientación rechazada con tráfico válido. La última repetición añade la pausa del hilo principal. Cada repetición archiva los CSV de ejecuciones anteriores en la copia aislada.
- COM5 no entregó tramas de nodos durante la comprobación de disponibilidad. El ensayo de pérdida de un nodo se hace con telemetría sintética; no acredita precisión angular ni una captura física con varios nodos.
- **Banco final aprobado:** `calidad-231519734` registró `PASS` en perfiles y reinicio, y H-022, H-023 y H-025 en 640 × 480, 1536 × 864 y 3840 × 1080. La pausa simulada de 320 ms con tráfico continuo guardó seis muestras de la toma y mostró «Pausa en la captura».
