# Historia — append-only

## 2026-12-02 — Arnés base y gestor de presets

- Se creó el arnés adaptado desde `ejemplo-harness-subagentes-main`.
- Se implementó `presets/presets_ejes.json` con 13 slots y 11 ejercicios de 6 sensores.
- Se implementaron:
  - `scripts/presets_lib.ps1`
  - `scripts/aplicar_preset_ejes.ps1`
  - `scripts/capturar_preset_ejes.ps1`
  - `scripts/presets_ejes.ps1`
  - `presets_ejes.bat`
- Se agregó `tests/test_presets.ps1` (142 assertions) y `init.ps1`.
- Se documentó el arnés en `docs/harness.md`, `docs/architecture.md`, `docs/conventions.md`, `docs/verification.md`, `docs/presets.md` y `docs/unity-roadmap.md`.
- Estado del hardware: 5 de 6 MACs detectadas en la última captura; falta auditar el sexto módulo.
- Pendiente: H-007 (integración 6 nodos), H-008 (manuales), H-005/H-006 (Unity, bloqueadas por falta del proyecto).
