# H-029 — Guardado y rendimiento de la captura CSV

H-029 queda `in_progress`, pendiente de revisión.

## Implementación

- `Tesis Unity/Assets/Scripts/GrabadorDatosCSV.cs`: la toma guarda filas de `float` en bloques de 256, con tiempo absoluto para recortar y tiempo relativo para exportar. Mantiene las filas válidas de `LateUpdate` y el esquema H-027, incluidas las precisiones invariantes `F3`/`F2` y la condición de carga.
- Al detener la toma, `Task.Run` formatea y escribe en `Registros_MoCap/`. El temporal se cierra antes de moverlo al destino, sin sobrescribir. Se conserva el nombre habitual si está libre; los sufijos también evitan ocupar el nombre de un vídeo previo. El worker recibe datos administrados y rutas; Unity publica el estado y la ruta en el hilo principal.
- `Tesis Unity/Assets/Scripts/GrabadorVideoMoCap.cs`: los fotogramas se detienen al mismo tiempo que la toma y esperan el ID publicado del CSV para la codificación. Ante un fallo quedan disponibles para el reintento; al descartar la toma, se conservan como vídeo independiente.
- `Tesis Unity/Assets/Scripts/VistaCapturaMoCap.cs` y `Controlador_paneles.cs`: la escritura ocupa Captura y bloquea Reiniciar, calibración, ejes y Comparar. Un fallo permite reintentar con los mismos datos, descartar el CSV o cerrar la aplicación. La solicitud de cierre normal se pospone mientras el guardado esté pendiente; el usuario puede volver a cerrar al concluir el intento. El cierre del Play Mode tiene una espera de respaldo para el worker.
- Corrección del criterio 3: `Controlador_paneles.cs` comprueba la ruta cuando la observa por primera vez y al terminar la espera del vídeo. Mientras Captura esté visible y no esté grabando, actualiza la presencia del CSV publicado cada 0,5 s. Si desaparece, oculta Comparar e informa de la falta; si vuelve a la misma ruta, recupera el estado y el botón. La pulsación vuelve a comprobar la existencia antes de navegar.
- `tests/VerificarPerfilEjercicio.cs`, `tests/PuertoSerieSimulado.cs` y `tests/run_perfil_ejercicio.ps1`: el banco pausa y hace fallar un worker después de escribir el temporal. Comprueba estado y navegación, ausencia de archivo parcial, reintento con contenido idéntico, colisiones de nombre con CSV y MP4 preexistentes y entrega del archivo y perfil a Comparación. Las pruebas de recorte por señal, orientación y pausa esperan el guardado asíncrono.
- `docs/architecture.md`, `docs/verification.md` y `Tesis Unity/Documentacion/manual_calculo_angulos_y_ia.md`: recorrido y evidencia actualizados.

## Coste y límites

En el camino normal de `RegistrarFrame`, no se crea un `StringBuilder`, no se formatean números, no se construyen cadenas de fila y no se accede al disco. El almacenamiento amortiza un array de `float` por cada 256 filas, más el crecimiento ocasional de la lista de bloques. Sigue una muestra por `LateUpdate` válido; la geometría del avatar, la conversión de Euler, el vídeo y los demás costes de la escena no se optimizan aquí. Es una comprobación del camino de código, sin medición de FPS ni del GC total de la escena.

El banco no codifica un MP4; verifica el ID entregado al grabador de vídeo y simula su espera. Comprueba la decisión de cierre normal desde el callback y la disponibilidad de Descartar tras un fallo. No prueba hardware, un Player distribuible ni un cierre forzado del proceso.

La espera de respaldo del Editor solo protege una escritura ya iniciada. Si se sale de Play Mode sin consultar `wantsToQuit` durante una toma activa, el respaldo no inicia el guardado. `OnDestroy` por sí solo tampoco descarta la toma tras un fallo, por lo que pueden quedar JPEG temporales. El cierre normal durante la codificación no espera al MP4. Para elegir el ID se comprueban los MP4 existentes; la ruta del vídeo no queda reservada frente a un escritor externo posterior.

## Verificación

- `.\init.ps1 -RequireUnity` al iniciar y al cerrar: dos suites PowerShell y preflight estático correctos; las ausencias de Tesis.exe, Arduino CLI, COM3 y COM6 fueron advertencias.
- Banco Unity 6000.5.8f1: `.\tests\run_perfil_ejercicio.ps1 -PythonPath "$env:LOCALAPPDATA\Temp\opencode\H006-c3e644ed\python"` creó e importó la copia aislada `%LOCALAPPDATA%\Temp\opencode\H009-2ed6eb50`. La primera ejecución detectó que el banco necesitaba seleccionar el botón Reintentar antes de enviar Submit. Tras corregirlo, se reutilizó la copia importada con PlayerPrefs nuevos. Ambas fases de `VerificarPerfilEjercicio.Ejecutar` en batch terminaron con código 0: `h029-final-perfiles.log` contiene `[H-029] PASS` y `[H-009] PASS`; `h029-final-reinicio.log` confirma `[H-009] PASS` en otro proceso.
- El banco de escritorio de Captura (`-mocapCapturaOverlay`) pasó H-022, H-023 y H-025 a 640 × 480, 1536 × 864 y 3840 × 1080, en `h029-captura-*.log` de esa copia. Los estados de fallo y reintento de guardado se verificaron en el banco batch H-029.
- La regresión del criterio 3 retira el CSV tras el reintento y espera que Captura oculte Comparar y muestre el aviso sin pulsar el botón. Restituye el archivo en la misma ruta y exige que reaparezcan el estado guardado y el botón antes del traspaso a Comparación. Las fases `perfiles` y `reinicio` terminaron con código 0 y `[H-009] PASS`; `perfiles` también registró `[H-029] PASS` de disponibilidad. Logs: `H029-disponibilidad-29809432/{perfiles,reinicio}.log` dentro de la misma copia aislada. El preflight al iniciar y al cerrar esta corrección también pasó.
- `python -B .\tests\verificar_analizador.py` con las dependencias de H-006 y `MPLBACKEND=Agg`: `PASS`.
- Sintaxis PowerShell del banco y `git diff --check` sobre los archivos de H-029: correctos.
