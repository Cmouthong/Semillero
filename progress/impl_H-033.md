# H-033 · Ejecución DTW fuera de la vista

Estado: `in_progress`, para revisión.

## Implementación

- `Tesis Unity/Assets/Scripts/TrabajoComparacion.cs` crea una tarea con rutas y una copia del CSV del perfil, valida ambos archivos, prepara un temporal propio y selecciona el auxiliar de Windows o el respaldo CPython. Expone la tarea de solo lectura y una operación de cancelación idempotente.
- `Tesis Unity/Assets/Scripts/ProcesoAnalisisWindows.cs` conserva la implementación del Job Object, el drenaje de ambas salidas y el cierre del árbol de procesos. `ResultadoComparacion.cs` interpreta la salida y entrega el reporte, las similitudes, las rutas y los diagnósticos generales o por fila. Se conserva la diferencia entre un fallo que admite respaldo y un reporte inválido.
- `Tesis Unity/Assets/Scripts/ComparadorSesionesMoCap.cs` conserva el selector, la procedencia y las articulaciones destacadas como snapshot de la vista, el turno entre escenas y el descarte de resultados al salir o cambiar archivos. Consume el reporte y las similitudes ya leídos. Los nombres públicos del auxiliar y del script siguen disponibles; se mantienen los GUID existentes.
- `tests/VerificarTrabajoComparacion.cs` invoca el trabajador con el analizador Python real sin abrir escenas de la aplicación. `tests/run_perfil_ejercicio.ps1` lo ejecuta tras importar y `tests/VerificarVistaComparacion.cs` comprueba la carrera de salida con un resultado estructurado ya completo. Se actualizaron `docs/architecture.md` y `docs/verification.md`.

## Comprobaciones

```powershell
.\preparar_desarrollo.ps1 -DryRun
.\init.ps1 -RequireUnity
$env:PYTHONPATH = "$env:LOCALAPPDATA\Temp\opencode\H024-tools"
.\tests\run_perfil_ejercicio.ps1 -PythonPath "$env:LOCALAPPDATA\Temp\opencode\H006-c3e644ed\python" `
  -OmitirMontaje -VerificarOverlayComparacion
$env:PYTHONPATH = "$env:LOCALAPPDATA\Temp\opencode\H006-c3e644ed\python"
$env:MPLBACKEND = 'Agg'
python -B tests/verificar_analizador.py
```

- Preflight correcto; pasó `tests/run_all.ps1` (tres suites). El cuerpo de `ProcesoAnalisisWindows` coincide con la implementación anterior.
- En el primer intento, CPython produjo el reporte esperado, pero la aserción de rutas comparó la ruta de Unity con separadores mixtos contra la ruta normalizada de Windows. Se normalizó la raíz de la prueba antes de repetir el banco (`H009-573fe9ac/trabajo-comparacion.log`).
- En la segunda copia (`%LOCALAPPDATA%\Temp\opencode\H009-195fd239`), Unity 6000.5.8f1 importó y compiló el proyecto. Pasaron H-032 (`telemetria.log`), H-033 sin escena (`trabajo-comparacion.log`) y el recorrido de captura, perfiles y reinicio (`perfiles.log`, `reinicio.log`).
- `[H-024] PASS Overlay` en 640 × 480, 1536 × 864 y 3840 × 1080 (`comparacion-*.log`). El auxiliar PyInstaller onefile verificó el avance de la vista durante el análisis, el cierre del padre y su trabajador y la eliminación de la extracción al cancelar, cambiar la selección y volver a Inicio. Pasaron los errores por fila, el fallo sin respaldo, el reintento con DTW real en CPython y el descarte de un resultado completo al salir en el mismo frame. Se comprobaron las dimensiones de las nueve capturas de espera, cancelación y resultado.
- La suite Python pasó DTW de perfiles y ejemplos, CSV legado, gráficas, JSON y errores de entrada (`%LOCALAPPDATA%\Temp\opencode\H033-analizador.log`).
- Una consola .NET 11 temporal compiló los tres módulos sin ensamblados de Unity. Canceló una ejecución CPython activa y verificó el fin del PID, el resultado cancelado y la limpieza del temporal (`%LOCALAPPDATA%\Temp\opencode\H033-dotnet.log`).
- Se cerraron los procesos y se retiraron las dos copias de Unity, sus cachés y preferencias aisladas, y los binarios del ensayo. Se conservaron los logs, las nueve capturas y los CSV y gráficas de `Evidencia-Registros`.

## Alcance

Ensayo sin hardware, calibración de montaje ni generación de un Player de distribución.

## Corrección tras revisión

- La extracción de bytes del perfil exige un nombre de archivo `.csv` válido en Windows, sin ruta, separadores, caracteres inválidos, segmentos de puntos o nombres de dispositivo. El nombre válido se conserva y se escribe con `FileMode.CreateNew` en el temporal del trabajo. Un nombre rechazado marca la fila de referencia. La resolución y validación de rutas de los CSV manuales sigue aceptando rutas absolutas.
- La tarea publica bajo el mismo bloqueo que registra la cancelación, después de terminar la limpieza. Una solicitud anterior a esa publicación produce un resultado cancelado sin informe ni diagnóstico para el usuario. La vista sigue pudiendo descartar por su cuenta un resultado ya publicado si se navega o cambia la selección.
- La prueba sin escena comprueba rutas manuales absolutas, nombres embebidos normales y rechazados, un CSV marcador intacto (también con un bloqueo exclusivo) y cancelación determinista desde el callback al diagnosticar una salida real de CPython. No se cambió `ProcesoAnalisisWindows.cs`.
- La prueba corregida pasó también en .NET 11 sin ensamblados de Unity, con rutas y consola provistas por el ejecutable de ensayo. Se eliminó esa copia temporal y se conservó `%LOCALAPPDATA%\Temp\opencode\H033-revision-dotnet.log`.
- `.\init.ps1 -RequireUnity` volvió a pasar con tres suites y H-033 como única feature activa (`%LOCALAPPDATA%\Temp\opencode\H033-revision-preflight.log`).
- Se repitió `tests/run_perfil_ejercicio.ps1 -OmitirMontaje -VerificarOverlayComparacion` con las mismas dependencias. En `%LOCALAPPDATA%\Temp\opencode\H009-23a965dc` quedaron los PASS del caso sin escena (`trabajo-comparacion.log`), H-032, los perfiles y el reinicio.
- Comparación volvió a pasar en 640 × 480, 1536 × 864 y 3840 × 1080. Los tres logs confirman el cierre del árbol onefile y la eliminación del temporal, el respaldo CPython y el descarte del resultado completo al navegar. Se comprobaron las dimensiones de las nueve capturas. Se retiraron la copia del proyecto, sus cachés y ajustes de prueba y el auxiliar empaquetado; se conservaron los logs, capturas, CSV y gráficas.
