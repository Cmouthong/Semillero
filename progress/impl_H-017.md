# Implementación H-017 — Ordenar las guías y los auxiliares de Unity

`Tesis Unity/Documentacion/` conserva las dos guías vigentes. Las once notas de entregas anteriores se movieron a `references/unity-legacy/` con sus nombres originales y una indicación histórica visible al abrir cada archivo. Se corrigieron sus enlaces a las guías vigentes y se conservaron sus rutas locales antiguas como parte del registro. No se encontraron enlaces operativos al emplazamiento anterior de esas once notas. Las rutas de las dos guías activas siguen siendo las que usan `README.md`, `docs/verification.md` y `docs/traslado-unity.md`.

Los cinco archivos de `Tesis Unity/codigos python/` se conservan en su ubicación. La guía de registro incorpora las dependencias y el procedimiento de preparación del codificador de vídeo y enlaza al archivo histórico. No se hicieron cambios en C#, escenas, pruebas, backlog ni en las grabaciones o binarios locales.

## Matriz de decisión (18 archivos rastreados)

Las rutas de la primera columna son relativas a `Tesis Unity/`. «Archivar» significa mover a `references/unity-legacy/<mismo nombre>`.

| Archivo original | Decisión | Evidencia |
|---|---|---|
| `Documentacion/11-04-2026.md` | Archivar | Bitácora de diagnóstico de orientación, giros y extremidades del avatar; no configura el proyecto ni sus perfiles. |
| `Documentacion/16-04-2026.md` | Archivar | Instantánea de comunicación y animación de abril; `docs/architecture.md` documenta el enlace y los perfiles actuales. |
| `Documentacion/Perfiles de ejercicio.md` | Conservar | Guía enlazada desde `README.md` para selección de perfiles, montaje de seis slots, captura, comparación y ampliación del catálogo de fuerza y calistenia. |
| `Documentacion/actualizaciones_biomecanica_y_grabacion.md` | Archivar | Bitácora de pedaleo, talla de bicicleta y Random Forest; `comparar_sesiones.py` ahora usa DTW angular y el grabador actual tiene otro contrato CSV. |
| `Documentacion/analisis_ejes_mocap.md` | Archivar | Análisis del Madgwick en emisor y propuesta para sustituir un mapeo global; hoy Unity fusiona telemetría y los mapas se configuran por slot. |
| `Documentacion/cambios de 27 de junio.md` | Archivar | Auditoría fechada de `Conexion.cs` y correcciones de EasyChart con rutas locales antiguas; `GraficoSimilitudMoCap` utiliza uGUI y TextMesh Pro. |
| `Documentacion/documentacion_hardware_y_ejes.md` | Archivar | Formato serie anterior `{MAC,QW,QX,QY,QZ}`; `sketch_oct23a` y `docs/architecture.md` describen la telemetría actual. |
| `Documentacion/documentacion_medicion_mocap.md` | Archivar | Referencia de ángulos y CSV de pedaleo; la guía vigente describe la señal parcial, la cadera bilateral/promedio y la compatibilidad DTW. |
| `Documentacion/guia usuario.md` | Archivar | Guía de montaje de 13 sensores de otra entrega; `Perfiles de ejercicio.md` describe el flujo actual, con Configuración manual y perfiles de seis slots. |
| `Documentacion/integracion_easychart_y_selectores_nativos.md` | Archivar | El selector Win32 todavía tiene un consumidor en `ComparadorSesionesMoCap`, pero su integración no depende de EasyChart, y el reporte y gráfico actuales son nativos. |
| `Documentacion/manual_calculo_angulos_y_ia.md` | Conservar y completar la preparación de vídeo | Referencia vigente de salida CSV, compatibilidad, DTW y auxiliares; la enlazan las guías de perfiles, traslado y verificación y el `README.md`. |
| `Documentacion/regla.md` | Archivar | Reglas de una entrega anterior con protocolo de cuaterniones y exportación de pedaleo; el arnés y `docs/conventions.md` rigen el proyecto actual. |
| `Documentacion/sugerencias.md` | Archivar | Propuestas de ejes, transmisor y ganancia para pedaleo; no es el firmware vigente `sketch_oct23a`/`sketch_oct23b` ni una calibración verificada. |
| `codigos python/comparar_sesiones.py` | Conservar | Respaldo Python del comparador Unity, entrada de `compilar_analizador.py`, archivo de la lista de empaquetado y entrada de la suite con perfiles y CSV antiguos. |
| `codigos python/compilar_analizador.py` | Conservar | Receta de PyInstaller para `analizador_mocap_dtw.exe`, buscado por Unity y copiado cuando está presente; citada en traslado, roadmap y la advertencia del postprocesador. |
| `codigos python/compilar_video.py` | Conservar | `GrabadorDatosCSV` inicia/detiene `GrabadorVideoMoCap`. Al detener, el grabador invoca el ejecutable de vídeo o su respaldo Python; ambos están en la lista de empaquetado. El `.spec` usa este script como entrada. |
| `codigos python/compilar_video.spec` | Conservar | Receta PyInstaller de `compilar_video.exe`. Unity no lee el `.spec`, pero sí consume ese nombre de ejecutable; sin la receta se pierde la preparación reproducible del modo autónomo. |
| `codigos python/generar_datos_prueba.py` | Conservar | Genera los CSV sintéticos predeterminados del recorrido manual; la suite lo ejecuta y el postprocesador lo incluye como herramienta de demostración. |

## Rutas efectivas y dependencias

- En el Editor, `Application.dataPath/../codigos python` resuelve a `Tesis Unity/codigos python/`; en el reproductor de Windows, a la carpeta homónima junto a `Tesis.exe`. `MoCapBuildPostProcessor` copia `analizador_mocap_dtw.exe`, `comparar_sesiones.py`, `compilar_video.exe`, `compilar_video.py` y `generar_datos_prueba.py` cuando existen, crea `Registros_MoCap/` y `Videos/`, y retira únicamente de la salida el `comparar_sesiones.exe` obsoleto. No copia grabaciones ni recetas de empaquetado. La copia anterior de `Opcional/comparar_sesiones.exe` no es entrada de estos flujos.
- El analizador usa NumPy, pandas, SciPy, Matplotlib y fastdtw. PyInstaller solo es necesario para preparar el ejecutable. Unity prefiere `analizador_mocap_dtw.exe` y usa `comparar_sesiones.py` con `python.exe` si falta; el generador de ejemplos solo usa la biblioteca estándar.
- Para vídeo, el grabador pasa el directorio temporal de JPEG y la ruta `Videos/MoCap_Video_<id-de-sesión>.mp4`. Prefiere `compilar_video.exe` al lado del script; si falta, intenta arrancar `python`, `py` o `python3` con `compilar_video.py`. El respaldo necesita `cv2` (`opencv-python`) en el intérprete que arranque y sale con código 1 conservando los JPEG si falta. El script usa `VideoWriter` con `mp4v`. El equipo tenía OpenCV 4.12.0 con backend FFmpeg y `opencv_videoio_ffmpeg4120_64.dll`; no se encontró un `ffmpeg` en `PATH` ni una llamada al ejecutable en el grabador. No había `compilar_video.exe` ni `analizador_mocap_dtw.exe` en la carpeta activa al inventariarla: son productos locales generados, no entradas rastreadas. No se encontró un reproductor de MP4 en el flujo actual.

## Verificaciones

- `.\init.ps1 -RequireUnity`, al iniciar y al cerrar: pasaron las dos suites PowerShell y el preflight estático de Unity. El backlog tenía solo H-017 en curso. La ausencia del ejecutable instalado, Arduino CLI y COM3/COM6 se reportó como advertencia.
- Comprobación de los 18 archivos con `git ls-files`, de la conservación del cuerpo de las once notas archivadas, de los cinco auxiliares sin cambios y de 36 enlaces relativos, incluidos los fragmentos de guías: pasó. Se encontraron once enlaces `file:` solo en las notas históricas, identificados como rutas de origen.
- `python .\tests\verificar_analizador.py`, con `PYTHONPATH=%LOCALAPPDATA%\Temp\opencode\H006-c3e644ed\python` y `MPLBACKEND=Agg`: `PASS` (DTW de perfiles y ejemplos, CSV legado, gráficas, JSON y errores de entrada).
- `compilar_analizador.py` generó `analizador_mocap_dtw.exe` en la copia temporal `%LOCALAPPDATA%\Temp\opencode\H017-auxiliares-47817965\codigos python\`, con PyInstaller 6.22.3. La misma suite con `--ejecutable <ruta-al-analizador_mocap_dtw.exe>`, sin `PYTHONPATH`, dio `PASS`; el log se conserva en `verificar-dtw-empaquetado.log`.
- `compilar_video.py` en `%LOCALAPPDATA%\Temp\opencode\H017-video-fuente-161c4617`: dos JPEG sintéticos produjeron un MP4 a 30 fps con dos fotogramas decodificables. Con Python `-S` para simular la falta de `cv2`, la salida fue 1, no se creó MP4 y se conservaron los dos JPEG de entrada.
- PyInstaller 6.22.3 generó `compilar_video.exe` desde el `.spec` en `%LOCALAPPDATA%\Temp\opencode\H017-auxiliares-47817965\codigos python\`. `archive_viewer` confirmó `cv2.pyd` y `opencv_videoio_ffmpeg4120_64.dll` dentro del ejecutable. Sin `PYTHONPATH`, produjo un MP4 de 914 bytes a 30 fps con dos fotogramas decodificables. Se conservaron los logs de empaquetado e invocación.
- `.\tests\run_perfil_ejercicio.ps1 -PythonPath "$env:LOCALAPPDATA\Temp\opencode\H006-c3e644ed\python"` (límite de ejecución: 1.200 s): importación con Unity 6000.5.8f1, `PASS perfiles` y `PASS reinicio`. La copia `%LOCALAPPDATA%\Temp\opencode\H009-9627e44e` conserva `importar.log`, `perfiles.log` y `reinicio.log`. El banco comprobó captura de CSV con telemetría sintética, comparación mediante el script Python y llamada al postprocesador sin distribuir un build. Su comprobación de empaquetado exige copiar el script DTW, omitir las grabaciones y retirar el nombre legado; la inclusión de vídeo y del generador se rastreó en la lista explícita del postprocesador.
- Tras comprobar que la copia de Unity estaba cerrada, se eliminó únicamente su `Library`. Se conservaron los logs y cinco CSV en `Proyecto MoCap/Registros_MoCap/`.
- `git diff --check` acotado a las rutas de H-017: sin incidencias. La comprobación global detectó espacios finales en `Tesis Unity/Assets/UniversalRenderPipelineGlobalSettings.asset`, un cambio previo ajeno a esta tarea.

## Límites

La verificación de Unity se ejecutó en la copia aislada con el puerto serie y la grabación de vídeo deshabilitados por el banco. El codificador se probó aparte, con JPEG sintéticos; queda fuera la grabación y codificación en una sesión física. No hubo pruebas con sensores ni con el módulo #4, Editor del usuario, build distribuible ni publicación de auxiliares. Las bitácoras y el backlog conservan sus rutas históricas. La unificación de guías y el renombrado del proyecto quedan para las features correspondientes.
