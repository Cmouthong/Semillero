# Revisión H-004 — MACs y auditoría ESP-01S

- **Revisor:** leader
- **Veredicto:** aprobado
- **Fecha:** 2026-12-02

## Checklist

- [x] `macs_esp01.ps1` tiene modos Flasher, Receptor y Auditoria.
- [x] `macs_esp01.bat` expone 1, 2 y 3.
- [x] La auditoría compara contra `macs_detectadas.csv`.
- [x] Guarda `macs_auditoria.csv`.
- [x] No requiere Arduino para el modo Flasher.
- [x] Documentado en `AGENTS.md` 8.4.

## Observaciones

- La captura del 2026-12-02 18:09 detectó 5 MACs; el sexto módulo queda pendiente de auditoría física.
- Hay una posible MAC mal digitada en la app (`CC:5D...` vs `CC:50...`), documentada en 6.1.

## Recomendación

`done`.
