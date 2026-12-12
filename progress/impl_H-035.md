# Implementación H-035 — separar el cálculo DTW de la presentación

## Cambios

- `Tesis Unity/codigos python/calcular_dtw.py` recibe dos `DataFrame` y calcula la selección de canales, el promedio bilateral cuando corresponde, el MAE alineado, las similitudes y la cobertura. Devuelve las señales, tiempos válidos y recuentos en un resultado estructurado. No abre archivos ni imprime, y las matrices devueltas no comparten memoria con los datos de entrada.
- `Tesis Unity/codigos python/comparar_sesiones.py` conserva `comparar_sesiones_dtw` y el contrato de consola. El lector usa los encabezados del módulo de cálculo para forzar `dtype=str` antes de la inferencia de pandas. El informe consume el resultado y Matplotlib se carga al generar los PNG.
- `Tesis Unity/codigos python/compilar_analizador.py` incluye la carpeta de fuentes al resolver el módulo importado en PyInstaller. `Tesis Unity/Assets/Editor/MoCapBuildPostProcessor.cs` copia `calcular_dtw.py` junto al script en la salida Win64 de desarrollo. La receta beta ya copia el directorio completo al construir el auxiliar y distribuye únicamente el EXE y sus avisos.
- `tests/verificar_analizador.py` prueba el cálculo con DataFrames en una copia aislada, comprueba que no carga Matplotlib ni modifica las entradas y conserva los casos integrales. Agrega un caso no trivial con MAE 2° y 1°, similitud global 83,33 %, cobertura 2 de 3 y duraciones 2 s y 10 s. Comprueba el orden en JSON y los nombres exactos de PNG. La guía `Tesis Unity/Documentacion/manual_calculo_angulos_y_ia.md` indica qué archivos requiere el respaldo Python.

## Verificación

Evidencia en `%LOCALAPPDATA%\Temp\opencode\H035-implementation\`. Python 3.13.5 con NumPy 2.2.2, pandas 2.3.0, SciPy 1.16.2, Matplotlib 3.10.0 y PyInstaller 6.22.3.

| Comprobación | Resultado |
|---|---|
| `.\preparar_desarrollo.ps1 -DryRun` y `.\init.ps1 -RequireUnity` de entrada y cierre | Avatar preparado; preflight correcto; 3 suites base pasaron. `preflight-final.log`. |
| `python -B tests/verificar_analizador.py` | Pasaron las pruebas directas y toda la suite integral desde una copia aislada. `suite-fuente.log`. Una prueba adicional ejecutó el cálculo con un gancho que falla si se intenta importar Matplotlib, y con tiempo nulo en un `DataFrame` de pandas. `sin-matplotlib.log`. |
| CLI anterior (`HEAD`) frente a la nueva | Stdout idéntico tras normalizar la ruta base y los tres PNG idénticos byte a byte por SHA-256, tanto con eje de tiempo como con eje de muestra. `paridad.log`, `paridad-png/`. |
| Unity 6000.5.8f1, `-batchmode -nographics -quit -buildTarget Win64` en copia limpia | Importación y compilación del Editor correctas. Un método temporal del Editor llamó `MoCapBuildPostProcessor.OnPostprocessBuild(BuildTarget.StandaloneWindows64, rutaDeSalida)` sin auxiliar EXE. Copió el script y su módulo (SHA-256 iguales a la fuente). El generador y el analizador ejecutados desde la salida devolvieron código 0, 97,90 %, JSON y cinco PNG. `unity-hook.log`, `unity-hook-generar.log`, `unity-hook-comparar.log`, `unity-hook-png/`. El ensayo del hook no generó un Player. |
| `python -B compilar_analizador.py` en copia de las tres fuentes | Construcción real del `onefile` correcta. La inspección del archivo confirmó `calcular_dtw` y el backend Agg. `pyinstaller.log`, `onefile-contenido.log`, `onefile-sha256.log`. |
| `python -B tests/verificar_analizador.py --ejecutable <onefile>` | Pasó toda la suite integral con el EXE copiado en una carpeta aislada sin fuentes adjuntas, sin `PYTHONPATH` ni `PYTHONHOME` y con el directorio Python de usuario deshabilitado. Incluye las dos ejecuciones simultáneas, la prueba de booleanos en CSV largo y los códigos de salida. `suite-onefile.log`. |
| `git diff --check` limitado a H-035 | Sin hallazgos. A nivel del workspace, Git señala espacios finales en `Tesis Unity/Assets/UniversalRenderPipelineGlobalSettings.asset`, de cambios previos. |

Se cerraron los procesos de ensayo y se eliminaron las copias temporales, el EXE y las cachés, incluidas las preferencias de la identidad aislada de Unity. Quedaron los logs, los hashes y los PNG de evidencia. H-035 sigue `in_progress` para revisión.
