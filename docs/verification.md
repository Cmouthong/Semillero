# Verificación

## Obligatoria al iniciar y al cerrar

```powershell
cd C:\Semillero
.\init.ps1
```

Debe terminar con `[OK] Entorno listo` y código de salida 0.

`init.ps1` comprueba:

- PowerShell 5.1+.
- Archivos base del arnés.
- `feature_list.json` bien formado, IDs únicos y máximo una feature `in_progress`.
- `presets/presets_ejes.json` con 13 slots y ejercicios de 6 slots.
- `tests/test_presets.ps1` en verde.
- Presencia de `Tesis.exe`, `arduino-cli`, COM3 y COM6 (solo advertencias).

## Todos los tests

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run_all.ps1
```

## Tests del gestor de presets

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\test_presets.ps1
```

Cubre:

- Estructura del JSON.
- Ejercicios de 6 slots, sin duplicados y con slots existentes.
- Mapas válidos.
- Resolución de nombres sin distinguir mayúsculas.
- Dry-run de aplicación.
- Round-trip de registro temporal.
- Captura de calibración.
- Aplicación a un registro temporal.

## Dry-run manual

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\aplicar_preset_ejes.ps1 `
  -Ejercicio "Press banca plano" -DryRun
```

No escribe en el registro. Si quieres aplicar de verdad, cierra `Tesis` y quita `-DryRun`.

## Hardware

1. `macs_esp01.ps1 -Modo Receptor -Segundos 30` debe detectar los 6 nodos (o los que estén encendidos).
2. `macs_esp01.ps1 -Modo Auditoria` compara la captura con cada módulo leído en el flasher.
3. Monitor Serie de Arduino a 1.000.000: deben salir líneas `{MAC,...}`.
4. `Tesis MoCap`: COM3, MACs correctas, `SENSOR FUERA DE LÍNEA` desaparece.
5. `Player.log` no debe mostrar `Conectado ... COM4/COM5/COM6`.

## Criterio de done

Una feature solo se marca `done` si:

- `init.ps1` pasa.
- El test específico pasa.
- `progress/impl_<id>.md` y `progress/review_<id>.md` existen.
- `CHECKPOINTS.md` se cumple.
- No hay archivos temporales ni debug sin contexto.

## Cómo agregar un test

1. Crea `tests/test_<tema>.ps1`.
2. Usa assertions simples con `[OK]`/`[FAIL]` y `exit 1` si falla.
3. Agrégalo a `init.ps1` o a `tests/run_all.ps1`.
4. Documenta el comando en este archivo.
