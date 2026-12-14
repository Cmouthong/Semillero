# H-046 — Demostración sin sensores desde Inicio

Base `e8388a0`. **Probar sin sensores** abre la Comparación existente con la referencia sintética de press banca plano y una toma sintética distinta del mismo gesto. Los dos CSV llevan su procedencia en la selección y en Resultados. El regreso a **Comparar archivos** usa el perfil vigente y deja el evaluado vacío.

## Cambios

- `Tesis Unity/Assets/Scripts/GestorMenuPrincipal.cs`: acción independiente junto a **Comparar archivos**, descripción y ayuda bajo el selector de carga. Conserva la paleta, las fuentes TMP y el recorrido de H-044, con la demo entre **Comparar archivos** y **Modo de pantalla**.
- `Tesis Unity/Assets/Scripts/ConfigurarEscenaEjercicio.cs`: la entrega de escena consume una sola vez el evaluado de demostración junto al perfil de referencia, sin cambiar la selección ni su condición de carga.
- `Tesis Unity/Assets/Scripts/ComparadorSesionesMoCap.cs`: conserva la procedencia por fila durante la cancelación y el regreso desde Resultados. Si se sustituye una fila, su procedencia pasa a ser la del archivo elegido o la ruta escrita. Volver a escribir el nombre de un ejemplo eliminado no lo vuelve a activar.
- `Tesis Unity/Assets/Scripts/TrabajoComparacion.cs`: prepara ambos recursos incluidos en el temporal único de cada análisis, con `CreateNew` y limpieza al terminar o cancelar. El auxiliar conserva su salida PNG en `Graficos`; los CSV incluidos nunca se publican como grabaciones.
- `Tesis Unity/Assets/Resources/Demostracion/`: toma evaluada de 2,30 s, con las cuatro series de hombros y codos de banca y variaciones de amplitud y tiempo frente a la referencia de 2 s. La referencia original se reutiliza desde el catálogo.
- `tests/VerificarPerfilEjercicio.cs` y `tests/run_perfil_ejercicio.ps1`: pruebas de disposición, Tab/Mayús+Tab y procedencia en el banco existente.
- `README.md`, guía de perfiles, manual del analizador y `docs/{app_flow,architecture,verification}.md`: recorrido actualizado.

## Verificación

- Evidencia: `%LOCALAPPDATA%\Temp\opencode\H046-evidencia`.
- `.\preparar_desarrollo.ps1 -DryRun` y `.\init.ps1 -RequireUnity`: códigos 0, avatar ya preparado y suites de preflight aprobadas. Logs `avatar-dryrun.log` y `preflight-contrato-final.log`.
- `python -B .\tests\verificar_analizador.py`: aprobado, incluido cálculo directo, cobertura, tiempos, CSV legado y errores de entrada (`suite-analizador.log`).
- Análisis directo de ambos CSV, por Python y con el auxiliar autónomo empaquetado para la prueba: **76,60 %**, **4 de 4** series, **2,00 s** de referencia y **2,30 s** de evaluada. Salidas en `demo-python.log` y `auxiliar-real.log`, junto a las gráficas y los dos CSV. Se usó PyInstaller con los módulos en `PYTHONPATH` solo para los procesos de ensayo, incluida la rueda `fastdtw` de la caché de pip.
- La primera revisión del banco detectó texto recortado y poca separación entre la descripción y el botón de pantalla. Se acortó la descripción, se reservó su propia columna en el pie y se amplió el espacio de la etiqueta **Comparar archivos**.
- `nativo-329b3f69/player.log`: Player de distribución Windows x64 a 640 × 480, sin fuentes de desarrollo junto al ejecutable. `paridad-recursos-y-scripts.txt` coteja los scripts y CSV del candidato; `contenido-player.txt` registra únicamente el auxiliar autónomo en `codigos python`. Se reutilizó la sonda nativa de H-044: canceló ambos diálogos y un análisis, ejecutó DTW, volvió a la selección y sustituyó los dos CSV con el diálogo nativo. **Comparar archivos** volvió a abrir sin evaluado en modo manual y con **Press banca inclinado / Sin carga externa**. Cada caso guarda `antes.txt` y `despues.txt` con huellas idénticas de las preferencias y de tres CSV preexistentes, dos homónimos de los ejemplos. El DPI conservó su valor de 120. Se conservan las capturas, el informe y las gráficas.
- Se retomaron las fases de Inicio de `tests/run_perfil_ejercicio.ps1 -OmitirMontaje -VerificarOverlayInicio -PythonPath <módulos>` en la misma copia y con el escritorio aislado: `[H-044] PASS teclado` y `[H-046] PASS Inicio y selección` a **640 × 480**, **1536 × 864** y **3840 × 1080** (`banco-h046-evidencia-final.log`, PNG `inicio-foco-*` y `demo-archivos-*` en `banco-editor`). El foco pasa por **Comparar archivos → Probar sin sensores → Modo de pantalla** y vuelve con Mayús+Tab; el banco coteja geometría, textos, procedencia y regreso al perfil vigente.
- Fuera del recorrido focal, la fase general `perfiles` se detuvo en Captura con «Se permitió grabar con una MAC sin asignar como única fuente de datos», también al repetirla (`banco-editor/perfiles.log`). La ejecución general de telemetría y grabación queda pendiente; no se modificaron esos scripts.
- `limpieza.log`: eliminadas las copias de Unity, sus cachés, builds, módulos y preferencias de ensayo. No quedaron procesos de prueba activos. Se conservaron los logs, PNG, CSV y capturas de estado de las dos rutas.
