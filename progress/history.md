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

## 2026-12-02 — Control de versiones y sincronización de `AGENTS.md`

- Se inicializó el repositorio git (rama `main`, 136 archivos) y se respaldó `Assembly-CSharp.dll` en `backups\` con SHA256 verificado y manifiesto de restauración.
- Se excluyó el build de Unity (261 MB) y se conservaron las fuentes de referencia `.cs` y los scripts de Python.
- Se sincronizó `AGENTS.md` con el disco:
  - rutas reales de los `.ino` (`sketch_oct23a\`, `sketch_oct23b\`) y compilación directa con `arduino-cli`;
  - ruta real del visor HTML (dentro del repo viejo, no en la raíz);
  - nueva §5.6 sobre las dos copias de fuentes (`Tesis_Data` vs `Scripts_Unity`: 12 de 17 archivos distintos);
  - documentadas las dos instalaciones de la app (`Program Files (x86)` y la copia del workspace) y el `Player.log` compartido;
  - corregida §8.5.5: el build 5.1.2 ya trae auto-calibración T-pose (`CalibrarTPose`, tecla `C`);
  - estado real de las MACs: 10 de las 12 registradas son valores de ejemplo;
  - `MoCap_COM` está guardado como `COM3`.
- Se alinearon `README.md`, `docs/architecture.md`, `docs/unity-roadmap.md`, `progress/current.md` y `backups/MANIFEST.md`.
- Verificado: `sketch_oct23a` compila (880.332 bytes flash, 46.072 bytes RAM); el core `esp8266` **no** está instalado en este equipo.

## 2026-12-03 — Recuperación y preparación de Unity para Git

- Se integraron los doce scripts faltantes desde `Scripts_Unity` conservando sus GUID; se mantuvieron los siete scripts existentes. Se recuperaron las fuentes Python que faltaban.
- Se añadió `init.ps1 -RequireUnity`, una prueba automatizada de sus diagnósticos y el procedimiento de verificación desde un clon limpio.
- El build instalado, los respaldos binarios, el ZIP, las fotos sueltas y los datos locales quedaron en `C:\Semillero-local\`. Los manuales quedaron en `docs/manuales/` y el firmware de referencia en `references/firmware-legacy/`.
- H-005 y H-006 siguen bloqueadas por archivos originales ausentes y por la validación pendiente del proyecto Unity.
