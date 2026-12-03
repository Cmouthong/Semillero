# Convenciones

## PowerShell

- Compatible con Windows PowerShell 5.1.
- Sin dependencias externas (no Pester, no módulos de terceros).
- Parámetros con `[CmdletBinding()]` y `param(...)` al inicio.
- Operaciones destructivas deben aceptar `-DryRun` cuando sea razonable.
- Las rutas por defecto se calculan desde `$PSScriptRoot`, no desde el directorio actual.
- Los scripts de automatización usan ASCII para evitar problemas de codificación en consola.
- Los errores se lanzan con `throw`; los scripts de entrada capturan y muestran un mensaje claro.

## JSON

- UTF-8.
- `presets/presets_ejes.json`:
  - `body_parts`: 13 slots.
  - `mapX`, `mapY`, `mapZ`: uno de `x, -x, y, -y, z, -z`.
  - `calibrated`: booleano.
  - `exercises`: cada uno con exactamente 6 `slots` existentes.
- `feature_list.json`:
  - IDs `H-###`.
  - Estados `pending`, `in_progress`, `done`, `blocked`.
  - Máximo una `in_progress`.
  - `blocked_by` obligatorio para `blocked`.

## Registro de Windows

Unity PlayerPrefs:

```
HKCU\Software\DefaultCompany\Tesis
```

Claves usadas:

```
MoCap_COM
MoCap_MAC_<Slot>
MoCap_MapX_<Slot>
MoCap_MapY_<Slot>
MoCap_MapZ_<Slot>
```

- No escribir en la clave real durante tests.
- Usar `HKCU:\Software\DefaultCompany\TesisHarnessTest_<PID>` en pruebas y borrarla al final.

## Firmware

- Receptor: `sketch_oct23a.ino`, ESP32, core 3.x, 1 Mbps.
- Emisor: `sketch_oct23b.ino`, ESP-01S, 60 Hz, 22 bytes.
- No mezclar con el código viejo de 20 bytes.
- La MAC destino del emisor debe ser la del receptor (`68:09:47:9E:79:6C`).

## Documentación

- `AGENTS.md` es el mapa, no una biblia.
- Los detalles van en `docs/`.
- Cada cambio de comportamiento actualiza `docs/` y, si aplica, `CHECKPOINTS.md`.
- `progress/` es append-only para historia; `current.md` se limpia al cerrar sesión.

## Nombres

- Features: `H-###` + título corto.
- Reportes: `progress/impl_H-###.md`, `progress/review_H-###.md`.
- Scripts: verbo + objeto, por ejemplo `aplicar_preset_ejes.ps1`.
