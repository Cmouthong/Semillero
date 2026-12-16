# H-054 · implementación del arnés

## Alcance

`AGENTS.md` concentra el mapa y las guardas; `docs/harness.md` contiene el ciclo. `CLAUDE.md`, `.agents/README.md`, `.agents/leader.md`, `.agents/implementer.md` y `.agents/reviewer.md` remiten a él. `CHECKPOINTS.md` distingue comprobaciones de entrega y cierre. Se aplicó `writing-for-agents` para organizar las entradas por tarea. El flujo publicado se puede seguir con los archivos rastreados.

## Evidencia por criterio

1. **Ciclo y roles.** Recorrido documental desde ambas entradas y los tres roles. Casos comprobados por lectura, sin cambiar estados:
   - El backlog real tiene H-054 activa, H-020 bloqueada y H-047 pendiente de participantes: se retoma H-054. Una petición en conflicto se aclara antes de cambiar estado.
   - Sin activa, el encargo explícito precede a la selección por prioridad e ID entre tareas viables. Sin candidatas se informan requisitos. Una interrupción conserva la activa; un bloqueo externo exige `blocked_by`.
   - Frente a rechazo corregible, el implementador corrige y otro revisor independiente del autor comprueba la nueva versión. Sin evidencia o revisión no hay `done`. Sin automatización se traspasan informes por archivo. Matt Pocock, pstack y gstack no confieren permisos ni sustituyen pruebas.
   - Con aprobación y controles verdes, el líder comprueba el estado y aísla el diff. Ante cambios ajenos inseparables se detiene; un fallo de push deja pendiente la publicación.
2. **Operación e historia.** Cotejo con `docs/architecture.md`, `docs/verification.md` y parámetros de `macs_esp01.ps1`: COM variable por dispositivo, captura exclusiva, MAC de nodo frente a destino, auditoría con captura reciente. El par del avatar ausente o incompatible exige permiso; si se omite, se indican pruebas pendientes. Hay limpieza también en caso de fallo. `git cat-file -s 5487e922bd6b5ad2a187bf6e634fd429ef7d5e4d:AGENTS.md` confirmó el original histórico (41 156 bytes).
3. **Referencias y verificación.** Con Python sobre `git ls-files -z`, resolví rutas Markdown relativas, decodifiqué URL y contrasté fragmentos con encabezados normalizados. Pasaron 80 enlaces locales de salida o entrantes, incluidos los dos destinos de hardware de README y arquitectura. Excluí el sufijo privado de Claude y enlaces externos. SHA-256 desde `## Agent skills` idéntico antes y después: `4999c419f9ee91d0ab8c4d37670d8582437d44a810ecb4fce59a1dd180bd66c5`.

`git diff --check -- AGENTS.md CLAUDE.md CHECKPOINTS.md docs/harness.md .agents/*.md` devolvió 0. `git status --short` inicial y `git diff --stat` distinguen cambios previos en Unity, estado del líder y recursos locales. `.\init.ps1` al inicio y tras los cambios: salida 0, 54 features, una activa, tres suites aprobadas. Avisos por Tesis.exe, arduino-cli y puertos de ejemplo ausentes. Cambio documental, sin pruebas físicas ni Editor.

**Traspaso:** el líder verifica el clon sin skills y gestiona revisión, estado y publicación. Seleccionar solo la cabecera de `CLAUDE.md` antes de `## Agent skills`. No preparé archivos ni ejecuté commit o push.
