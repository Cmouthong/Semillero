# H-017 — Revisión independiente de guías y auxiliares de Unity

**Veredicto: `aprobado`. Recomendación: `done`.** Los tres criterios tienen evidencia reproducible y no se encontraron bloqueos.

## Evidencia por criterio

### 1. Inventario y clasificación

- `git ls-tree -r --name-only HEAD -- 'Tesis Unity/Documentacion' 'Tesis Unity/codigos python'` coincide con los 18 nombres de la [matriz de implementación](impl_H-017.md), que justifica cada decisión con el flujo vigente. Quedaron dos guías activas, once notas archivadas y cinco auxiliares en sus rutas de origen.
- Comparé cada nota de `references/unity-legacy/` con `git show HEAD:Tesis Unity/Documentacion/<nombre>`. Los nombres y el cuerpo se preservaron; las diferencias son los avisos iniciales de contexto histórico y los enlaces de esos avisos. `Perfiles de ejercicio.md` y los cinco auxiliares coinciden con `HEAD` tras normalizar finales de línea. La segunda guía, `manual_calculo_angulos_y_ia.md`, añade la receta de vídeo y el enlace al archivo histórico.

### 2. Referencias y preparación de auxiliares

- Resolví 36 enlaces Markdown relativos, incluidos los fragmentos, en las notas archivadas, las dos guías, `README.md`, `docs/verification.md` y `docs/traslado-unity.md`. Todos apuntan a destinos existentes. Los 11 enlaces `file:` se conservaron solo en las notas históricas como rutas de la máquina de origen. La búsqueda de los once nombres antiguos en el repositorio encontró únicamente el inventario; no hay consumidores operativos en las rutas retiradas.
- Rastreé los cinco auxiliares desde Unity, las recetas y las pruebas:

  | Archivo | Consumidor o función comprobada |
  |---|---|
  | `comparar_sesiones.py` | `ComparadorSesionesMoCap` lo ejecuta con `python.exe` si falta `analizador_mocap_dtw.exe`; es entrada de `compilar_analizador.py`, se copia en el postprocesado y se ejecuta en la suite Python y el banco. |
  | `compilar_analizador.py` | Ejecuta PyInstaller con el intérprete activo y coloca `analizador_mocap_dtw.exe` junto a la fuente. Unity busca ese nombre y el postprocesador lo copia si existe. |
  | `compilar_video.py` | Es la entrada del `.spec` y el respaldo de `GrabadorVideoMoCap`. El postprocesador copia el script y, si está presente, `compilar_video.exe`. |
  | `compilar_video.spec` | Produce `compilar_video.exe`; lo usa PyInstaller, no el reproductor. |
  | `generar_datos_prueba.py` | Produce los CSV predeterminados de la demostración; lo ejecuta `tests/verificar_analizador.py` y lo copia el postprocesador. |

- La guía de vídeo concuerda con `GrabadorDatosCSV.cs:284,307`, `GrabadorVideoMoCap.cs:149–219` y `compilar_video.py:5–38`: al detener el vídeo pasa los JPEG temporales y `Videos/MoCap_Video_<id-de-sesión>.mp4` al ejecutable o, si falta, al script. El respaldo usa el primer proceso que logra arrancar (`python`, `py`, `python3`); requiere OpenCV en ese intérprete. El `.spec`, `--distpath .\dist` y el paso `Copy-Item` producen el nombre que Unity busca, junto al script. `archive_viewer` encontró `cv2.pyd` y `opencv_videoio_ffmpeg4120_64.dll` dentro del auxiliar existente; `VideoWriter` usa `mp4v` y el grabador no lanza `ffmpeg.exe`. `git check-ignore` confirmó que `dist` y el `.exe` local están excluidos.
- **Observación menor, sin efecto en la guía:** además de retirar `comparar_sesiones.exe`, el postprocesador puede retirar de una salida reutilizada una copia de un auxiliar vigente si ya no existe en origen (`MoCapBuildPostProcessor.cs:27–38`). La guía indica preparar una salida limpia.

### 3. Captura, DTW, CSV compatibles y auxiliares vigentes

- `.\init.ps1 -RequireUnity` al iniciar y al cerrar: código 0, dos suites PowerShell y preflight estático correctos. Solo H-017 estaba `in_progress`.
- `python .\tests\verificar_analizador.py` con `PYTHONPATH=$env:LOCALAPPDATA\Temp\opencode\H006-c3e644ed\python` y `MPLBACKEND=Agg`: `PASS` para perfiles, ejemplos, CSV legados, gráficas, JSON y rechazo de entradas inválidas.
- `.\tests\run_perfil_ejercicio.ps1 -PythonPath "$env:LOCALAPPDATA\Temp\opencode\H006-c3e644ed\python"` (timeout externo de 1900 s): importación y compilación de scripts con Unity 6000.5.8f1 (`importar.log:2,1712,9615`), `PASS perfiles` (`perfiles.log:3646`) y `PASS reinicio` (`reinicio.log:911`). El banco capturó CSV con telemetría sintética, hizo el recorrido a Comparación con el analizador Python y ejecutó el postprocesador sin compilar un distribuible. Comprobé además en `%TEMP%\MoCapHarnessH009_f52ea8de` que los tres scripts de respaldo y demostración se copiaron con los mismos SHA-256, que se crearon `Videos` y `Registros_MoCap`, y que no se incluyeron grabaciones, recetas ni el ejecutable legado.
- Reutilicé los binarios de `%LOCALAPPDATA%\Temp\opencode\H017-auxiliares-47817965\codigos python`; los cinco archivos fuente de esa copia coinciden con los del repositorio tras normalizar finales de línea. Sin `PYTHONPATH`, el codificador fuente y el empaquetado generaron cada uno un MP4 de 898 bytes con dos cuadros distintos, decodificables, a 30 fps. Con `python -S`, el script salió con código 1, dejó intactos los dos JPEG y no creó otro MP4. Evidencia: `%LOCALAPPDATA%\Temp\opencode\H017-review-video-h969r4x_\video.log`, los dos MP4 y los JPEG del caso sin OpenCV.
- Sin `PYTHONPATH`, la misma suite con `--ejecutable <ruta al analizador_mocap_dtw.exe existente>` dio `PASS` (código 0; `dtw-empaquetado-suite.log`). Además, ese binario comparó `SesionMoCap_2026-12-07_20-53-26-575.csv` de mi banco con `Ejemplo sintetico - Press banca.csv`: código 0, JSON con cuatro ángulos comunes y cinco gráficas. Se conservan la entrada, `dtw.log` y las gráficas en `%LOCALAPPDATA%\Temp\opencode\H017-review-video-h969r4x_\dtw-captura`.

## Alcance y límites

Revisión según la [evidencia por área](../docs/verification.md#ci-y-evidencia-por-área). `git diff --check` pasó para las rutas rastreadas de H-017. Se preservaron los cambios locales previos; la entrega no modifica firmware, presets, escenas, C#, scripts auxiliares ni pruebas. El preflight reportó como advertencias la ausencia de la app instalada, Arduino CLI y COM3/COM6.

El banco desactiva la apertura serial y la grabación de vídeo en la copia y simula el resultado del diálogo Win32; el codificador se probó por separado con JPEG sintéticos. No se verificaron sensores ni módulo #4, vídeo de una sesión física, Editor del usuario ni distribuible de Windows. Tras comprobar que no quedaban procesos de la copia nueva, eliminé solo `%LOCALAPPDATA%\Temp\opencode\H009-f52ea8de\Proyecto MoCap\Library`; conservé los tres logs, los cinco CSV y la salida del postprocesador de prueba.
