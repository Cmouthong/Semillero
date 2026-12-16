# H-058 · Revisión independiente R2

**Veredicto: aprobado.** Sin hallazgos críticos, mayores ni menores. Recomiendo el cierre local y la revisión de ambos jobs sobre la última versión de la PR antes de fusionar.

Revisé en el clon aislado `sinco-H058-558b105` los cuatro criterios añadidos al backlog, el [informe de implementación](impl_H-058.md), los siete archivos modificados frente a `558b105311ceea0f602d52b6b4455d1a2fcd2791` y los cinco nuevos. No había cambios preparados ni trabajo ajeno visible. R2 adecuado: cambian los controles de integración, sin cambios de producto. Sin skills.

## Evidencia por criterio

1. **Backlog.** `.\tests\test_backlog.ps1` aceptó los dos casos válidos y rechazó siete IDs y cinco causas inválidas en memoria. En una copia temporal del arnés, `.\init.ps1` devolvió 1 tanto para `H-01` (`se espera H-###`) como para `H-001` bloqueada sin causa (`blocked requiere una causa en blocked_by`). Las cinco suites pasaron en ambas ejecuciones; los fallos procedían de la validación del JSON temporal.
2. **Referencias.** `python -B tests/verificar_referencias.py`: 3/3, cinco perfiles reales, variante H-045 y negativos de GUID, `fileID`, cadera unilateral y lateralidad del codo. En otra copia del catálogo eliminé el CSV de Sentadilla y luego lo repuse con una columna renombrada: falló primero por GUID sin CSV y después por `Rodilla_Izq(deg)` ausente. Se comprueban referencias y cabeceras estáticas; el promedio de cadera admite ambos lados según H-010.
3. **Continuidad.** `dotnet run --project tests/ContinuidadToma.csproj --artifacts-path $salida` con SDK 11.0.100 y salida temporal: código 0, `[H-037] PASS`. El proyecto incluye la fuente real y ejecuta pausa, brecha, orientación, pérdidas selectiva y simultánea y empate. En copia aislada, cambiar `ultimoFotograma >=` por `ultimoFotograma >` produjo código `-532462766` en `VerificarPausa` por el límite exacto de 250 ms.
4. **CI y PR.** El workflow conserva `push`, `pull_request`, permisos de lectura, Windows con PowerShell y Ubuntu con Python 3.13. Confirmé `node24` en los `action.yml` publicados de `actions/checkout@v6`, `actions/setup-dotnet@v5` y `actions/setup-python@v6`. En Windows con entorno virtual limpio Python 3.13.5, pip 25.3, restricciones de la guía, PyYAML 6.0.2 y `MPLBACKEND=Agg`, pasaron referencias y `python -B tests/verificar_analizador.py` (ambos bloques PASS). La [guía](../docs/verification.md#ci-y-evidencia-por-área), los [checkpoints](../CHECKPOINTS.md) y la plantilla de PR concuerdan. Queda confirmar en Actions los runners remotos y el SDK que seleccione el job al instalar 10.0.x.

## Checkpoints del arnés

`.\init.ps1` inicial y final: 0, cinco suites, 58 features, solo H-058 activa; advertencias de equipo y puertos sin impacto. `git diff HEAD --check` limpio. Revisé alcance y enlaces nuevos, sin secretos ni depuración residual. Eliminé copias, entorno virtual y artefactos propios; el estado del clon coincide con el inicial. Sin avatar, Editor ni hardware; el preflight adicional, la sincronización de cierre, la publicación y la comprobación de CI corresponden al líder.
