# H-032 · Decodificador de telemetría y banco serie

Estado: `in_progress`, para revisión.

## Implementación

- `Conexion.cs` conserva la configuración real del COM, el hilo, lectura de bytes ASCII, límites de buffers, reconstrucción de líneas y ciclo de errores, cierre y reapertura. El banco registra las operaciones de enumeración y apertura/lectura/cierre antes de cargar escenas. El punto de sustitución se compila en Editor o con `SINCO_PRUEBA_SERIE` en un Player de ensayo.
- `DecodificadorTelemetria.cs` entrega un `IMUData` y un timestamp `uint` opcional. Se conserva la gramática JSON y `JsonUtility`, los formatos CSV, la conversión rad/s del MPU9250 y los rechazos existentes. `Conexion` sigue a cargo del cálculo de intervalos, fusión Madgwick, mapeo, hemisferio y publicación de lecturas. El diagnóstico de formato mantiene el límite de frecuencia.
- `tests/PuertoSerieSimulado.cs`, `tests/run_perfil_ejercicio.ps1` y `tests/VerificarPlayerBeta.cs` usan el punto de sustitución. Los parches de vídeo, diálogos y fallo de guardado conservan su comportamiento. `tests/VerificarDecodificadorTelemetria.cs` comprueba los formatos sin escena. `VerificarPerfilEjercicio.cs` y `VerificarVistaCaptura.cs` admiten omitir los ejercicios de calibración para la corrida focal. Las escenas, ajustes del proyecto, prefs y datos de usuario no se editaron.
- `docs/architecture.md` describe el reparto de responsabilidades. `docs/verification.md` documenta las pruebas, el alcance de Captura simulada y la receta para un Player de ensayo.

## Comprobaciones

```powershell
.\preparar_desarrollo.ps1 -DryRun
.\init.ps1 -RequireUnity
.\tests\run_perfil_ejercicio.ps1 -PythonPath "$env:LOCALAPPDATA\Temp\opencode\H006-c3e644ed\python" `
  -OmitirMontaje -VerificarOverlayCaptura
$env:PYTHONPATH = "$env:LOCALAPPDATA\Temp\opencode\H006-c3e644ed\python"
$env:MPLBACKEND = 'Agg'
python -B tests/verificar_analizador.py
```

- Avatar original validado. Preflight inicial y final correctos; pasó `tests/run_all.ps1` (tres suites).
- El primer intento de importación (`H009-1978232a/importar.log`) detectó un GUID inválido en el `.meta` nuevo. Se corrigió antes de repetir.
- En la segunda copia, Unity 6000.5.8f1 importó y compiló (`H009-f9e4dcb2/importar.log`). `Conexion.cs` coincide byte a byte con la fuente (SHA-256 `56f3680a8b70a04dbc944147d1484e6a8a60d02798c0136bcfad4fab4c57f923`).
- `[H-032] PASS decodificacion de telemetria sin escena` (`H009-f9e4dcb2/telemetria.log`): JSON crudo y cuaternión, CSV 5/7/10/11/12, prefijo, cultura `es-CO`, unidades, timestamps cero y máximo, y rechazo de tramas inválidas.
- Perfiles y reinicio: `[H-009] PASS flujo de perfiles` en `perfiles.log` y `reinicio.log`. Pasó `[H-029]` en guardado, fallo, reintento, colisiones y disponibilidad del CSV. El reinicio registró una excepción del indexador `UnityEditor.Search`, sin afectar el recorrido ni su resultado.
- Captura simulada: `[H-022] PASS Overlay` y `[H-023] PASS Connection` en 640 × 480, 1536 × 864 y 3840 × 1080 (`captura-*.log`). El circuito normal comprobó COM ausente y ocupado, reintento, fallo de lectura, fragmentación, tramas válidas e inválidas, señal por segmento, guardado CSV, traspaso a Comparación y cierre/reapertura demorada entre escenas.
- La suite Python pasó DTW de perfiles y ejemplos, CSV legado, gráficas, JSON y errores de entrada (`H009-f9e4dcb2/analizador.log`).
- Evidencia conservada en `%LOCALAPPDATA%\Temp\opencode\H009-f9e4dcb2`: logs, PNG de Captura (`H022-PNG`), CSV y gráficas de Comparación (`Evidencia-Registros`). Se cerraron los procesos y se eliminaron ambas copias de Unity, sus cachés y preferencias aisladas, y los temporales de prueba.

## Alcance pendiente

Hardware, calibración de montaje y publicación quedaron fuera del ensayo. Se documentó la compilación y ejecución del Player beta de ensayo; en esta entrega la ejecución se verificó en Editor.
