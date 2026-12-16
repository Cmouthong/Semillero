# H-059 · Implementación R2

H-059 era la única activa. Riesgo R2 por el nuevo control de integración. Usé `writing-for-agents` y la guía local `retro` para revisar el tramo y decidir qué automatizar.

## Evidencia por criterio

1. **Ciclo.** Recorrí `docs/harness.md` y `CHECKPOINTS.md` por lectura: un cierre sin lección no requiere informe nuevo; al quinto cierre cabe hacer el corte y al décimo ya corresponde. Un incidente o release adelanta la revisión. Una mejora fuera del alcance revisado vuelve al backlog como pendiente. El líder contrasta la acción anterior y deja evidencia y próxima comprobación en la bitácora.
2. **Primer corte.** Leí completos los diez informes de implementación y revisión H-054–H-058. [Lecciones del arnés](../docs/wiki/lecciones-del-arnes.md) enlaza las comprobaciones repetidas y los ensayos negativos que motivan la mejora. Actualicé `docs/wiki/index.md` y añadí una ingesta al final de `docs/wiki/log.md`. Para la entrada del líder en `history`: primer corte H-054–H-058, sin acción anterior. En el siguiente corte, comprobar en los informes de cambios de wiki que bastó el control común para rutas, anclas e índice; si no hubo cambios, no se podrá medir el efecto.
3. **Control.** `tests/verificar_wiki.py`, `.github/workflows/ci.yml` y `docs/verification.md`. Con Python 3.13.5, `python -B tests/verificar_wiki.py` pasó en el árbol real y en la wiki temporal, incluidos casos negativos. Además copié solo el script en otra raíz temporal con `docs/wiki/tema.md` (`# Tema`) e `index.md`. El mismo comando devolvió 0 con `[bien](tema.md#tema)` y 1 al cambiar la entrada por `[mal](tema.md#no)`, `[mal](ausente.md)` o `# Inicio`. Copias eliminadas. Apliqué los mismos lectores de enlaces y títulos desde `python -B -` a arnés, checkpoints y verificación sin destinos rotos. Con `yaml.safe_load` confirmé los dos jobs y el paso en `analizador` antes de instalar paquetes. `python -B tests/verificar_referencias.py`: 3/3.

`.\init.ps1` al iniciar y cerrar: salida 0, cinco suites verdes y avisos de instalación histórica, Arduino y puertos sin impacto en el control.

## Límites

El control comprueba el subconjunto Markdown [documentado](../docs/verification.md#navegación-de-la-wiki); la pertinencia de la fuente requiere revisión. La comprobación local usa el árbol de trabajo; el clon limpio permite detectar destinos solo locales. No ejecuté CSV/DTW (falta `fastdtw` global). Quedan la revisión independiente, la verificación del clon y ambos jobs remotos de la PR.
