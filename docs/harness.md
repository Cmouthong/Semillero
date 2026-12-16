# Arnés de SINCO

Para consultas de lectura, responde desde las fuentes del [mapa](../AGENTS.md). Para cambios, usa este ciclo desde la raíz del repositorio en Windows PowerShell. El [backlog](../feature_list.json) manda sobre el estado de cada H-###; [current](../progress/current.md) explica dónde continuar y [history](../progress/history.md) conserva el historial.

## Ciclo de una feature

1. **Arrancar.** Ejecuta `.\init.ps1`. Si falla, detén el trabajo y comunica el error. Las advertencias de dispositivos o del ejecutable histórico no bloquean tareas independientes. Lee el backlog, `current` y `git status --short`; identifica cambios previos y protege los del usuario. Para Unity aplica las [guardas del avatar y del Editor](../AGENTS.md#preparar-un-clon-para-trabajar-en-unity).
2. **Reanudar o elegir (líder).** Una sola feature por sesión. Si hay una `in_progress`, retómala desde su último informe; si el encargo entra en conflicto, acláralo antes de cambiar el estado. Sin activa, atiende la petición explícita; si es nueva, registra ID, alcance y criterios observables. Sin petición concreta, elige entre las `pending` con requisitos disponibles por prioridad (menor número primero), y a igualdad por menor ID. Una `blocked` solo vuelve a ser elegible tras verificar y retirar `blocked_by`. Si no hay candidata, informa los requisitos pendientes. Registra la elegida como `in_progress` y deja en `current` el plan, pruebas y límites. Anota hallazgos ajenos para otra sesión.

   **Antes de delegar**, si hay una incidencia, [vincula su especificación y criterios](agents/issue-tracker.md). El líder [clasifica el riesgo R0–R4 y elige las ayudas necesarias](agents/skill-routing.md). Registra en `current` el nivel, motivo, evidencia prevista y ayudas por rol o «sin skills». Repite la decisión si cambia el alcance o aparece un riesgo mayor.

   **Elige la ruta antes de editar.** Comprueba remoto, permisos y base `Cmouthong/Semillero:main`. Con `WRITE` y `main` sin protección, reserva la entrega directa para ajustes internos menores R0–R1 sin efecto funcional. Para cambios funcionales, R2–R4, ramas protegidas o [contribuciones externas](../CONTRIBUTING.md), usa una rama corta desde `main` actualizada y PR a `main` (fork si falta escritura). Si ya hay PR, trabaja sobre su revisión exacta; si necesitas añadir el cierre y no puedes escribir en esa rama, prepara una rama de integración con la aportación y enlaza ambas PR.

3. **Implementar.** El líder entrega a un único [implementador](../.agents/implementer.md) la decisión, ID, criterios, rutas permitidas y pruebas. El implementador modifica solo ese alcance, ejecuta `.\init.ps1` y las [pruebas específicas](verification.md#ci-y-evidencia-por-área), aplica la [limpieza](../AGENTS.md#limpieza-de-verificaciones) y escribe `progress/impl_<id>.md` con el riesgo observado, ayudas usadas y evidencia.
4. **Revisar.** El líder pasa la decisión y el informe a un [revisor independiente](../.agents/reviewer.md) para contrastar el nivel y la evidencia con el diff, los archivos nuevos y los [checkpoints](../CHECKPOINTS.md). El revisor registra el veredicto y evidencia por criterio en `progress/review_<id>.md`. Si rechaza por un defecto corregible, conserva `in_progress`, devuelve el hallazgo al implementador y repite pruebas y revisión del cambio. Sin revisión independiente o evidencia exigida no hay aprobación.
5. **Cerrar (líder).** Lee ambos informes. Con aprobación del cambio final, criterios cubiertos y pruebas verdes, ejecuta `.\init.ps1` de cierre (`-RequireUnity` para Unity) antes de marcar `done`. Ante un impedimento externo registra `blocked` con `blocked_by`, evidencia y condición para retomar. Si solo se interrumpe el trabajo, deja `in_progress` y el siguiente paso. Sincroniza `current` con la activa o indica que no hay ninguna, conserva bloqueos vigentes y enlaza informes. Añade el resultado a `history` sin reescribir entradas. Comprueba de nuevo el estado final con `.\init.ps1` y la variante aplicable; si falla, corrige el estado antes de publicar.

   **Reflexión de cierre.** ¿Qué hubo que repetir o corregir y qué prueba lo habría detectado antes? Si hay una lección, enlaza la evidencia en la misma entrada de `history`. Comprueba si toca [retrospectiva](#retrospectiva).
6. **Publicar (líder).** `done` acredita el cierre local. Salvo restricción explícita, prepara solo la entrega. Revisa `git diff --cached --check` y `git diff --cached`, incluido lo ya preparado. Si no puedes aislarla, detente. Identifica la H y el propósito en el commit; referencia `#n` si existe incidencia. Envía a la rama verificada de la ruta elegida. Si falta destino o permiso o falla el envío, informa que la publicación queda pendiente; evita forzar el push.

   **Con PR**, enlaza en la [plantilla](../.github/pull_request_template.md) la H, incidencia si existe y ambos informes con las pruebas. Antes de fusionar, comprueba la revisión independiente del cambio final y los dos jobs de [CI](verification.md#ci-y-evidencia-por-área) sobre la última versión de la PR. La revisión del arnés queda en el informe; no exige autoaprobación en GitHub ni una segunda cuenta. Respeta las reglas vigentes del remoto.

   **En ambas rutas**, confirma el commit integrado en `origin/main` y su CI de `push`. Comunica por separado integración y resultado de CI. Enlaza commit, ejecución y PR si aplica en la respuesta y en la incidencia; ciérrala cuando sus criterios estén integrados y la CI verde. No generes otro commit para guardar su propio hash.

   **CI pendiente o fallida:** deja la PR sin fusionar. Si ya llegó a `main`, informa «integrado, CI pendiente» o «integrado, CI fallida» y detén nuevas entregas. Examina el job, reproduce el fallo con la guía de CI y reintenta si fue transitorio. Ante un defecto, el líder retoma la H como única activa, corrige o revierte con pruebas y revisión, y verifica de nuevo la CI.

## Retrospectiva

El líder revisa cada 5–10 entregas desde el último corte en `history`, o antes tras un incidente o release. Basta con la bitácora, sin skill ni informe adicional.

1. Contrasta los informes de implementación y revisión con los fallos y pruebas del tramo. Comprueba primero la acción del corte anterior. Distingue los hechos de las hipótesis y prioriza por impacto y repetición.
2. Elige una mejora: para errores mecánicos, una prueba que rechace el defecto; para decisiones, aclara la guía donde se toman. Conserva en la [wiki](wiki/AGENTS.md) solo conclusiones reutilizables con fuentes y límites. Si el cambio excede el alcance revisado, el líder lo vincula a una H pendiente del mismo backlog, sin activar otra.
3. Anota en `history` el corte, las fuentes, el resultado anterior y la acción elegida con responsable, señal de éxito y momento de comprobación. Si nada justifica un cambio, registra el motivo. En la siguiente revisión enlaza la evidencia y decide si mantener, ajustar o retirar la medida.

## Roles y herramientas

Los [roles](../.agents/README.md) se pueden asignar a personas o agentes distintos mediante los archivos del repositorio. Sin delegación automática, entrega el encargo y espera el informe de la persona o sesión independiente. Los subagentes devuelven solo la ruta del informe, incluso ante un bloqueo.

Las skills de Matt Pocock, pstack y gstack son auxiliares opcionales para preparar preguntas, planes o comprobaciones. Un clon funciona sin instalarlas, sin cuentas de esos servicios y sin copiar configuración local. Sus propuestas no cambian el backlog, los permisos del rol, las pruebas, la revisión ni el proceso de publicación.
