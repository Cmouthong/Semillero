# Implementación H-015 — CI y validación del backlog

- `.github/workflows/ci.yml`: ejecuta `.\init.ps1` con Windows PowerShell (`shell: powershell`) en `windows-2025` para `push` y `pull_request`. Usa `contents: read` y `actions/checkout@v4` sin persistir credenciales ni configurar secretos.
- `init.ps1`: exige que `acceptance` sea un array no vacío y que cada elemento sea una cadena con al menos un carácter distinto de espacio en blanco. El error identifica la feature y hace que el script termine con código 1. Se conservaron los controles anteriores y la advertencia de `blocked_by`.
- No hicieron falta cambios en otros archivos técnicos.

## Verificación local

- Antes y después de editar: se leyó y ejecutó `.\init.ps1` con Windows PowerShell 5.1.26100.9818. El backlog de trabajo (15 features, una en progreso) y los dos tests pasaron en ambas ejecuciones.
- Árbol limpio: se extrajo `git archive --format=zip HEAD` en un directorio temporal y se añadieron únicamente `init.ps1` actualizado y el workflow. Se ejecutó el comando exacto del paso, `.\init.ps1`, en Windows PowerShell 5.1, con `-NoProfile -NonInteractive -ExecutionPolicy Bypass` y propagación de `$LASTEXITCODE` como en GitHub Actions. Salida 0: 14 features del `HEAD`, 13 slots, 11 ejercicios y 2 tests en verde.
- `powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run_all.ps1` en la misma copia: 142 comprobaciones de presets y prueba estática de Unity en verde. Presets usa una clave temporal `TesisHarnessTest_<PID>`; el test estático usa archivos de prueba en un directorio temporal.
- Camino negativo, solo en el backlog de la copia: `acceptance` ausente, `null`, array vacío, cadena escalar, objeto, y arrays con cadena vacía, espacios/tabulador/salto de línea, `null`, entero, booleano o array anidado. Los 11 casos dieron el diagnóstico específico de H-015 y salida 1, con la suite en verde. Un array de una sola cadena válida dio salida 0. Un caso adicional confirmó los diagnósticos previos de ID ausente o duplicado, estado inválido, dos features en progreso y `blocked_by` ausente. Se eliminó la copia temporal.
- El YAML se leyó con PyYAML y se verificaron eventos, permisos, runner, checkout, shell y comando. `git diff --check -- init.ps1` pasó; la comprobación global detectó espacios finales en cambios de render preexistentes, fuera de H-015.

## Límites

Se verificó localmente el paso de CI. No hubo ejecución alojada en GitHub Actions, publicación ni commit. La comprobación base no requiere `-RequireUnity`, Editor, analizador ni sensores. Los avisos de instalación y puertos no afectaron el resultado.
