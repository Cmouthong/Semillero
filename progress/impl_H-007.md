# H-007 — Diagnóstico de descartes del receptor

Se instrumentó `sketch_oct23a/sketch_oct23a.ino`. H-007 era la única feature `in_progress` al iniciar. Los archivos de la implementación son el sketch y este informe.

- El callback cuenta las longitudes distintas de 22 bytes antes de copiar o encolar y cuenta por separado los fallos de encolado. Las actualizaciones y la lectura conjunta de los contadores usan el mismo `portMUX_TYPE`. Todo el reporte serial se hace fuera del callback y de la sección crítica.
- Cada 10 s se publican los totales globales acumulados desde el arranque, incluso en cero y sin nodos registrados: `[STATS] descartados por tamano invalido=0` y `[STATS] descartados por cola llena=0`. Se conserva la etiqueta de cola, las estadísticas por nodo, la trama CSV y el baudrate de 1.000.000.
- Cada vuelta procesa como máximo un lote de 128 tramas antes de comprobar el temporizador; una cola realimentada continuamente no impide llegar a la comprobación.

## Verificación

- `powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1`, al iniciar y al cerrar: código 0 y dos suites verdes. La invocación directa inicial fue rechazada por la política de firmas de PowerShell; se usó la opción de proceso sin cambiar la configuración del equipo. El arnés enumeró COM3 y advirtió que COM6 no estaba conectado.
- Arduino CLI 1.6.0, `core list`: `esp32:esp32` 3.3.12. `arduino-cli compile --fqbn esp32:esp32:esp32 --build-path "$buildPath" .\sketch_oct23a\sketch_oct23a.ino`: código 0, 880.448 bytes de programa (67%) y 46.080 bytes de RAM (14%).
- Una comprobación estática específica con Python comparó con `HEAD` el paquete, la trama, los baudios y el periodo; verificó que el callback no imprime, que los contadores se incrementan bajo el mismo bloqueo y que ambos reportes son incondicionales dentro del intervalo. Pasó, al igual que `git diff --check`. La prueba funcional simulada no pudo compilarse con MSVC: faltaba el encabezado `assert.h` de la UCRT del equipo.

## Build y validación en el receptor

- Directorio compilado para la carga: `%LOCALAPPDATA%\Temp\opencode\h007-receptor-fa5e6b7152d3479cb2e424830933d448`. En PowerShell: `$buildPath = Join-Path $env:LOCALAPPDATA 'Temp\opencode\h007-receptor-fa5e6b7152d3479cb2e424830933d448'`.
- SHA-256 de `sketch_oct23a.ino.bin`: `0D11EF84FF6CFF1FD1469DE78399C9C4D88AB53CD835BE2D3363D4301EE9C1C9`.
- La implementación no abrió COM3. En la validación posterior, el líder cargó la compilación de confirmación y obtuvo tres informes completos con ambas cifras en cero durante 32 s con los seis nodos. Los resultados están en `progress/review_H-007.md`.
