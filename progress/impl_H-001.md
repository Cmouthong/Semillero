# Implementación H-001 — Arnés base

- **Feature:** H-001
- **Estado:** implementado y verificado
- **Fecha:** 2026-12-02

## Archivos creados

- `init.ps1`
- `feature_list.json`
- `CHECKPOINTS.md`
- `README.md`
- `progress/current.md`, `progress/history.md`
- `docs/architecture.md`, `docs/conventions.md`, `docs/verification.md`, `docs/harness.md`
- `.agents/leader.md`, `.agents/implementer.md`, `.agents/reviewer.md`, `.agents/README.md`
- `tests/run_all.ps1`
- `.gitignore`

## Verificación

```powershell
.\init.ps1
```

Resultado: `[OK] Entorno listo`, código 0. `tests/run_all.ps1` pasa.

## Decisiones

- Arnés adaptado a Windows/PowerShell (el ejemplo era bash).
- `AGENTS.md` se conserva como contexto y se le agregó el mapa del arnés.
- Roles en `.agents/` para DSH; se pueden copiar a `.claude/agents/` si se usa Claude Code.
- `init.ps1` solo advierte por hardware; no falla si COM6 no está conectado.
