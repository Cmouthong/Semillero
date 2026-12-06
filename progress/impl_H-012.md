# H-012 — Grabación sin telemetría

Captura requiere una trama recibida en el último segundo de al menos un sensor asignado. Una MAC detectada fuera de la configuración no habilita la grabación. Con pérdida total de señal, el grabador termina la sesión antes de añadir otra fila y exporta el tramo ya registrado. Si aún no hay muestras, no crea un CSV. El botón informa «Sin señal · Reintentar» cuando el intento no puede arrancar, y la pérdida durante una sesión queda en el log.

`Conexion.TryObtenerLecturaReciente` comparte el criterio de señal entre el panel y el grabador. El nombre de las nuevas sesiones incorpora milisegundos para evitar colisiones al reintentar de inmediato; CSV y vídeo comparten ese identificador. La lectura de archivos anteriores no cambia. La señal parcial sigue permitida y no garantiza que todos los ángulos provengan de sensores en línea.

El banco de Unity inyecta una MAC no asignada, verifica que no se grabe, inyecta un sensor asignado y simula el vencimiento de su lectura. Comprueba que se detenga la sesión, se conserven las muestras con señal y una lectura vencida no pueda habilitar otro intento. No requiere COM, el sensor #4 ni codificación de vídeo real.

El preflight inicial y el de cierre pasaron. El banco de Unity dio `PASS perfiles` y `PASS reinicio` en la copia limpia `%LOCALAPPDATA%\Temp\opencode\H009-839af467`.
