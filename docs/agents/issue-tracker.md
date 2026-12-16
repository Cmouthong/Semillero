# Gestor de incidencias: GitHub Issues

Recibe [errores y propuestas](../../CONTRIBUTING.md) en [Cmouthong/Semillero](https://github.com/Cmouthong/Semillero/issues). El líder aplica las [cinco etiquetas de triaje](triage-labels.md) y concreta en la incidencia el problema, alcance, exclusiones y criterios observables. Usa el [vocabulario del dominio](domain.md). Si la especificación es extensa, enlázala desde la incidencia.

Al aceptar trabajo, el líder busca primero una H existente. Registra en `refs` la URL de la incidencia y la especificación si es aparte; en `acceptance`, los criterios verificables acordados. Comenta el ID en la incidencia. Si cambia el acuerdo, actualiza los criterios antes de delegar. La [selección del arnés](../harness.md#ciclo-de-una-feature) gobierna la única H activa, incluso si hay varias incidencias listas.

## Operaciones opcionales con GitHub CLI

Las skills pueden preparar borradores. Antes de publicar, el líder comprueba con `gh repo view --json nameWithOwner` que el destino sea `Cmouthong/Semillero`. En un fork indica `-R Cmouthong/Semillero` en cada operación.

- Publicar: `gh issue create --title "Título" --body-file <archivo> --label needs-triage`.
- Consultar un ticket: `gh issue view <número> --json number,title,body,labels,comments`.
- Listar: `gh issue list --state open` con `--label` según las [etiquetas de triaje](triage-labels.md).
- Clasificar: `gh issue edit <número> --add-label <etiqueta>` o `--remove-label <etiqueta>`. Para cerrar, comenta el motivo antes de ejecutar `gh issue close <número>`.
- Agrupar y ordenar trabajo: usa subincidencias y dependencias nativas. Con `gh` 2.94 o posterior, se pueden añadir con `gh issue edit <padre> --add-sub-issue <hijo>` y `gh issue edit <hijo> --add-blocked-by <bloqueo>`. Si no están disponibles, usa `Part of #<padre>` y `Blocked by: #<bloqueo>` en el cuerpo. Un ticket queda desbloqueado cuando todos sus bloqueos se cierran.
- Para `/wayfinder`, usa una incidencia `wayfinder:map` como mapa y `wayfinder:<tipo>` en el título si falta esa etiqueta. Propón al líder el primer hijo abierto sin responsable ni bloqueos. Tras la selección del líder, asigna el hijo; al resolverlo, comenta el resultado y enlázalo en las decisiones del mapa.

## Pull requests

**PRs as a request surface: no.** Las PR externas se revisan como contribuciones, fuera de la cola de triaje. Si plantean una necesidad nueva que requiere discusión, enlaza una incidencia para acordar el alcance.
