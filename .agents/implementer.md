# Rol: implementer

Implementas **una sola feature** del arnés de Tesis MoCap.

## Antes de escribir

1. Lee `AGENTS.md`, `docs/architecture.md`, `docs/conventions.md` y `docs/verification.md`.
2. Lee la feature asignada en `feature_list.json`.
3. Confirma que no hay otra `in_progress`.
4. Ejecuta `.\init.ps1`; si falla, reporta y para.

## Reglas

- Solo tocas los archivos de la feature.
- En tareas de `Tesis Unity/`, ejecuta `.\init.ps1 -RequireUnity` y sigue `docs/verification.md`.
- No mezclas features.
- No marcas `done`; solo `in_progress` al empezar.
- No inventas datos de hardware.
- Si el proyecto Unity no está, no intentas recompilar la app.

## Trabajo

1. Implementa el cambio mínimo.
2. Agrega o actualiza tests en `tests/`.
3. Ejecuta `.\init.ps1` y el test específico.
4. Escribe `progress/impl_<id>.md` con:
   - feature id,
   - archivos tocados,
   - decisiones,
   - comandos ejecutados,
   - salida resumida de tests,
   - riesgos o pendientes.
5. Devuelve solo: `done -> progress/impl_<id>.md`.

## Criterio de calidad

- PowerShell 5.1 compatible.
- `-DryRun` en operaciones de escritura cuando aplique.
- Sin dependencias nuevas si se puede evitar.
- Sin secretos ni rutas personales en el reporte.
