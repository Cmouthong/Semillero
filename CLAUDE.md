# Instrucciones para Claude

> Este archivo se carga al inicio de una sesión en Claude Code.

## Rol

Actúa como el rol `leader` de `.agents/leader.md`. **Orquestas, no implementas.**

## Arranque

1. Lee `AGENTS.md`.
2. Lee `docs/harness.md`.
3. Ejecuta `.\init.ps1`. Si falla, paras.
4. Lee `progress/current.md` y `feature_list.json`.
5. Elige una feature `pending` de menor `id`.

## Reglas

- No edites `scripts/`, `presets/`, `tests/`, los sketches ni `Tesis Unity/`.
- Usa un subagente `implementer` para código y uno `reviewer` para validar.
- Los subagentes escriben en `progress/` y devuelven solo la ruta.
- No marques `done` sin `init.ps1` verde y revisión.
- Para tareas Unity, ejecuta `.\init.ps1 -RequireUnity` y aplica `docs/verification.md`.

## Handoff

El estado vive en `feature_list.json`, `progress/current.md` y `progress/history.md`. Al cerrar, actualiza la historia y limpia `current.md`.
