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

`PreferenciasMoCap` es el acceso de Unity a estas claves. Conserva sus nombres, tipos y valores por defecto:

| Clave lógica | Tipo | Si falta |
|---|---|---|
| `MoCap_COM` | String | `""`; la lectura del puerto recorta espacios y convierte a mayúsculas invariantes. |
| `MoCap_PerfilEjercicio` | String | `""` (modo manual); seleccionar manual borra la clave, que guarda el nombre del asset. |
| `MoCap_ModoVentana` | Int | `0`; solo `1` inicia en ventana. |
| `MoCap_AngulosOverlay` | Int | Conserva `mostrar` del Inspector. Una clave existente se lee con respaldo `1` y solo `1` activa la superposición. La guía de perfil no lee ni escribe esa clave. |
| `MoCap_MAC_<Slot>` y `MoCap_MapX/Y/Z_<Slot>` | String | MAC y ejes del `SensorConfig`; un eje sin valor en el asset usa `x`, `z`, `-y`, respectivamente. |
| `MoCap_Perfil_<asset>_MAC_<Slot>` y `MoCap_Perfil_<asset>_MapX/Y/Z_<Slot>` | String | MAC y ejes resueltos para el perfil. En Captura fija se valida el [mapa completo](architecture.md#calibración). En la ruta legada, un eje guardado inválido vuelve al del perfil. Ninguna ruta busca la clave manual. |
| `MoCap_MontajeV1_<Slot>_<Hueso>_<MAC>` | String (JSON) | `""` (sin referencia guardada). |

Un eje vacío no se escribe. En perfiles, una MAC vacía se guarda si difiere del valor del asset; volver al valor del asset elimina el override. En manual se guarda la asignación aunque coincida con el asset, incluida una MAC vacía. El montaje es independiente del perfil y su MAC ya está normalizada. Los [presets PowerShell](presets.md) siguen leyendo y escribiendo los tres mapas manuales directamente.

El banco de Unity usa su propia identidad `MoCapHarness` / `MoCapHarnessH009_<id>`; las pruebas PowerShell de presets usan `HKCU:\Software\DefaultCompany\TesisHarnessTest_<PID>`. Al cerrar se borran esas claves aisladas.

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
