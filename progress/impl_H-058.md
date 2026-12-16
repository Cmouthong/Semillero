# H-058 · Controles de CI (R2)

Única activa al arrancar: H-058. Trabajo local en Windows PowerShell 5.1, sin skills adicionales. [Guía y comandos de reproducción](../docs/verification.md#ci-y-evidencia-por-área).

## Evidencia por criterio

1. **Backlog.** `init.ps1` delega en `scripts/backlog.ps1` y convierte el primer error en fallo. `.\tests\test_backlog.ps1` pasó con datos en memoria: aceptó un pendiente y un bloqueo motivado; rechazó siete IDs (incluidos minúscula y salto de línea final) y cinco causas ausentes, blancas o no textuales. También ejecuté `powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1` en una copia temporal del arnés. Tras incluir ambos inventarios JSON necesarios para las pruebas existentes, las cinco suites pasaron en cada ejecución y la salida fue **1** solo por el backlog alterado: `h-001` → `se espera H-###`; `H-001` con estado `blocked` sin causa → `blocked requiere una causa en blocked_by`.

2. **Referencias.** `python -B tests/verificar_referencias.py` pasó los tres casos con Python 3.13.5 y PyYAML 6.0.2. Se comprobaron los cinco perfiles reales y la variante H-045. El lector YAML conserva escalares de texto, incluidos GUID numéricos, y admite listas en bloque y en línea. El ensayo temporal rechazó GUID sin correspondencia, `fileID` nulo, una sola cadera para el promedio y codo izquierdo en lugar de derecho. Aceptó la cabecera con BOM y comillas. En Peso muerto, `Cadera(deg)` se deriva del par bilateral según H-010; los nombres laterales siguen siendo exactos. Es una comprobación estática de referencias y cabeceras, no una importación de Unity.

3. **Continuidad.** `dotnet run --project tests/ContinuidadToma.csproj --artifacts-path $salida` con SDK 11.0.100 y salida temporal devolvió **0**, `[H-037] PASS continuidad de la toma sin escena`. El proyecto compila la fuente real y `tests/VerificarContinuidadToma.cs`; `Main` llama al mismo `Ejecutar` del Editor (pausa, brecha, orientación, pérdidas selectiva y simultánea, empate). Para reproducir el negativo, copiar solo el proyecto, la prueba y `Tesis Unity/Assets/Scripts/ContinuidadToma.cs` conservando rutas relativas en una carpeta temporal. En esa copia sustituí `ultimoFotograma >=` por `ultimoFotograma >` y ejecuté `dotnet run --project tests/ContinuidadToma.csproj` contra la copia. Falló en `VerificarPausa` con **-532462766**: «Una pausa de 250 ms exactos interrumpe la toma». SHA-256 del original idéntico antes y después. Eliminé la copia y las salidas de compilación.

4. **Flujo.** `.github/workflows/ci.yml` conserva `harness` y `analizador`, con `actions/checkout@v6` en ambos. El primero añade el SDK .NET y el segundo instala PyYAML solo en CI, fuera de las dependencias de empaquetado. `docs/verification.md` y `CHECKPOINTS.md` detallan ambos controles antes de fusionar la PR. `.\init.ps1` pasó al inicio (4 suites) y al cierre (5), con las advertencias habituales de equipo y puertos.

El Python global carecía de `fastdtw`. En un entorno virtual temporal de Python 3.13.5 con los comandos de instalación de la guía y `MPLBACKEND=Agg` pasaron `python -B tests/verificar_referencias.py` y `python -B tests/verificar_analizador.py` (cálculo directo, MAE, DTW, cobertura, tiempos, CSV legado, gráficas, JSON y errores). Eliminé el entorno al terminar.

## Límites

La revisión independiente, el preflight adicional de Unity, la comprobación en clon limpio y la CI remota de PR y publicación quedan a cargo del equipo. Las pruebas locales no acreditan el runner remoto ni el comportamiento en escena.
