# H-013 — Comparar una sesión desde Captura

## Implementación

- **Inicio** conserva el selector de perfil y su condición de carga. La acción **Comparar archivos** abre la selección manual: propone la referencia del perfil del menú, si existe, y deja libre el CSV evaluado.
- **Preparación** y **Captura** identifican el ejercicio aplicado y la condición **Sin carga externa** cuando corresponde. En Captura, el resumen muestra grabación, aviso de reintento, fallo de guardado o el nombre del CSV. El grabador limpia el resultado anterior al iniciar otro intento. Un corte de señal permite comparar el tramo registrado si la escritura terminó correctamente.
- **Comparar esta sesión** usa un botón uGUI del prefab existente. Aparece después del guardado y del cierre del vídeo. Tanto el botón como su callback comprueban el estado de Captura; **Reiniciar** también queda bloqueado durante grabación o cierre.
- El enlace pasa la ruta absoluta del CSV y el perfil aplicado en Captura. `ConfigurarEscenaEjercicio` consume ese par al abrir Comparación. En modo manual el enlace pasa explícitamente la ausencia de perfil. Ambas selecciones pueden sustituirse y el análisis solo se inicia con **Iniciar**.

## Archivos

- `Tesis Unity/Assets/Scenes/{MenuPrincipal,EscenaCapturaMoCap,EscenaComparacion}.unity`
- `Tesis Unity/Assets/Scripts/{Controlador_paneles,GrabadorDatosCSV,GrabadorVideoMoCap,GestorMenuPrincipal,ConfigurarEscenaEjercicio,ComparadorSesionesMoCap}.cs`
- `Tesis Unity/Documentacion/Perfiles de ejercicio.md`
- `tests/VerificarPerfilEjercicio.cs`, `tests/run_perfil_ejercicio.ps1`

## Verificación

- Preflight inicial y de cierre: `.\init.ps1 -RequireUnity` pasó (dos conjuntos PowerShell y verificación estática Unity). `git diff --check` pasó para escenas, scripts, documentación de usuario y pruebas. Las modificaciones locales previas de URP y Quality quedaron fuera de la revisión del diff.
- Banco: `.\tests\run_perfil_ejercicio.ps1 -PythonPath "$env:LOCALAPPDATA\Temp\opencode\H006-c3e644ed\python"`, con Unity 6000.5.8f1, copia aislada con espacios, PlayerPrefs separados, telemetría inyectada al parser y DTW ejecutado con Python local. El banco usa la corrutina de espera de vídeo con un proceso de prueba que se libera al cerrar su entrada.
- La primera comprobación de layout detectó que el resumen, anclado arriba, se superponía a **Cambiar EJES** en el Game View de 640 × 480. Se ancló el resumen al centro vertical para mantener la separación respecto a ese control.
- La corrida final en una copia limpia (`%LOCALAPPDATA%\Temp\opencode\H009-0800de98`) importó, compiló y dio **`PASS perfiles`** y **`PASS reinicio`** (`perfiles.log:3048`, `reinicio.log:742`). La excepción del indexador de Unity `SearchDatabase` ya registrada en bancos anteriores no impidió ejecutar la prueba.
- Evidencia del Game View en `perfiles.log:1928`, a 640 × 480: resumen `(467,67; 167,67; 158,67 × 84,67)` y acción `(473,67; 172,33; 146,67 × 18,67)`. Preparación no cubrió el puerto. En Captura no se solaparon el estado, **Cambiar EJES**, la grabación ni la acción de comparar; el raycast encontró el botón y el EventSystem le dio foco y ejecutó su acción con `submit`.
- El recorrido verificó el rechazo sin señal, sin muestras y por fallo de disco después de un guardado anterior, el guardado al perder señal y la espera del vídeo. En Comparación comprobó el CSV evaluado exacto, la referencia de Captura con una selección global distinta, el análisis bajo demanda, la sustitución por CSV homónimos de otra carpeta, la edición a un nombre sin carpeta, el consumo único y la entrada manual después de volver a Inicio (`perfiles.log:2068`). También verificó que el enlace desde una captura manual pida una referencia propia. Siguen pasando las pruebas de catálogo, montaje, ejes, carga, persistencia y análisis anteriores.
- `python .\tests\verificar_analizador.py` con el mismo `PYTHONPATH`: pasó DTW de perfiles y ejemplos, lectura de CSV legado, gráficas, JSON y errores de entrada.
- Límites: prueba en Play Mode sin sensores físicos, sin el sensor #4 y sin generar un build distribuible. El banco no abre el selector nativo para escoger archivos ni codifica MP4: prueba la sustitución de ambos CSV por rutas escritas en los campos, y la espera, restauración de controles y navegación simulan únicamente el subproceso de codificación.
