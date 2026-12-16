# H-057 · Revisión independiente

**Veredicto: aprobado.** R2, sin skills. El cambio modifica la ruta de entrega y la respuesta ante fallos de CI. Sin hallazgos bloqueantes, mayores ni menores. Recomiendo el cierre local por el líder.

## Alcance y checkpoints del arnés

Revisé el clon `sinco-H057-a66c804` contra `HEAD` `a66c8042f3592ee9d96e224132a691eb9819926b`. `git diff --cached` vacío; `git diff HEAD` mostró cinco archivos modificados y `git ls-files --others --exclude-standard` ocho nuevos. Los trece coinciden byte a byte con el árbol principal. Quedan fuera los cambios locales de Unity, `.agents/skills/` y `skills-lock.json`. La incorporación de `CLAUDE.md` y los tres documentos de `docs/agents/` que [el implementador](impl_H-057.md) dejó al líder ya consta en el conjunto revisado.

## Evidencia por criterio

1. **Entrada y triaje.** Desde README → CONTRIBUTING seguí un error sin pasos y una propuesta con ejemplo de aceptación. Ambas plantillas permiten entrar sin H con `needs-triage`. Ante datos insuficientes se pide información (`needs-info`) y se reevalúa; el líder distingue `ready-for-agent`, `ready-for-human` y rechazo motivado (`wontfix`). Comprobé las cinco correspondencias de la tabla contra el inventario confirmado. `issue-tracker.md` exige buscar la H, enlazar incidencia y especificación en `refs`, acordar `acceptance` y devolver el ID a la incidencia. Solo el backlog determina la ejecución. `CLAUDE.md` enlaza las tres guías y `domain.md` contempla que aún falten glosario o ADR.
2. **Recorridos en seco.** Apliqué los pasos 2–6 de `docs/harness.md` con los permisos comunicados para `Cmouthong/Semillero` (`WRITE`, `main` sin protección). Contrasté los eventos `pull_request` y `push` y los jobs `harness` y `analizador` con `.github/workflows/ci.yml`.
   - Enlace interno R0: revisión independiente, cierre local, commit con H y propósito, referencia si procede, envío directo y confirmación en `origin/main`. Un envío fallido deja pendiente la publicación.
   - Cambio funcional R2: rama y PR con pruebas e informes. La revisión del cambio final no requiere segunda cuenta. CI roja o pendiente impide fusionar; un defecto exige retomar la H, probar y revisar de nuevo. Si falla tras integrar, se detienen entregas y se corrige o revierte. La incidencia espera integración y CI verde; se enlazan commit, ejecución y PR.
   - Enlace externo sin escritura: fork y PR incluso para R0. Si el líder no puede completar la rama ajena, enlaza una PR de integración con la aportación original. La guía mantiene los informes a cargo del equipo.
3. **Clon y formato.** `git diff --check HEAD` limpio. Con `python -B -` leí los trece archivos en UTF-8, comprobé salto final y ausencia de espacios finales, resolví con `pathlib` y `unquote` 121 referencias Markdown locales (19 con ancla contrastada con encabezados), validé ambos bloques YAML con `yaml.safe_load` (`name`, `about`, `labels`) y las cuatro secciones con comentarios de la PR. `gh issue edit --help` reconoce ambas opciones de dependencias documentadas. `.\init.ps1` pasó al inicio y al cierre en el clon: cuatro pruebas, 57 features, solo H-057 activa, avisos de Tesis.exe, Arduino y puertos.

**Límites.** El `origin` del ensayo es local. No publiqué ni probé la interfaz de GitHub o CI remota. Permisos y etiquetas reales son evidencia aportada por el líder. Sin cambios de validadores, secretos ni residuos de prueba observados. Al líder le corresponde sincronizar backlog, sesión e historial, repetir el control final y comunicar por separado la publicación y la CI.
