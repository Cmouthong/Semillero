# Implementación H-002 — Gestor de presets de ejes

- **Feature:** H-002
- **Estado:** implementado y verificado
- **Fecha:** 2026-12-02

## Archivos creados

- `presets/presets_ejes.json`
- `scripts/presets_lib.ps1`
- `scripts/aplicar_preset_ejes.ps1`
- `scripts/capturar_preset_ejes.ps1`
- `scripts/presets_ejes.ps1`
- `presets_ejes.bat`
- `tests/test_presets.ps1`
- `docs/presets.md`

## Funcionalidad

- 13 slots corporales con `mapX/mapY/mapZ`, `calibrated`, `group` y descripción de montaje.
- 11 ejercicios de 6 slots para powerlifting/calistenia.
- Captura de los mapas actuales desde `HKCU\Software\DefaultCompany\Tesis`.
- Aplicación de un ejercicio a PlayerPrefs sin recompilar Unity.
- Dry-run para revisar sin escribir.
- Menú interactivo y `.bat` para doble clic.
- Bloqueo si `Tesis` está abierto (salvo `-Force`).

## Verificación

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run_all.ps1
```

Resultado: 142 assertions, todas en verde.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\aplicar_preset_ejes.ps1 `
  -Ejercicio "Press banca plano" -DryRun
```

Resultado: tabla con los 6 slots, sin escritura.

## Limitaciones

- Los mapas iniciales son `x,y,z` y `calibrated=false`; el usuario debe calibrar una vez cada grupo en la app y ejecutar `capturar_preset_ejes.ps1`.
- La app solo acepta permutaciones/signos; no corrige rotaciones arbitrarias.
- El offset automático de cuaternión queda para H-005, bloqueado por falta del proyecto Unity.
