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

## 2026-12-03 — Preparación de la compilación Unity

- Reconstruidos el manifiesto, la versión del editor (6000.5.8f1) y el orden de escenas del último build; recuperados GUID originales y recursos de TextMesh Pro.
- Corregida la incompatibilidad entre `GrabadorDatosCSV` y `SuperposicionAngulosArticulares`. Roslyn generó `Assembly-CSharp.dll` y `Assembly-CSharp-Editor.dll` de diagnóstico con referencias locales.
- El editor instalado (6000.5.9f1) no dispone de licencia activa; el build de Windows y la prueba de escenas quedan pendientes.

## 2026-12-03 — Comparación sin EasyChart

- La gráfica de similitud muestra los porcentajes de cada articulación con uGUI y TextMesh Pro. Se sustituyeron también las referencias ausentes al botón **Iniciar** y al reporte de `EscenaComparacion`.
- La copia parcial de EasyChart quedó archivada fuera del proyecto. El auxiliar de comparación archivado se ejecutó con dos CSV sintéticos y emitió los porcentajes esperados por articulación.
- Se recuperó el `HumanM_Model.fbx` original desde Human Basic Motions FREE. En Unity 6000.5.8f1 se verificaron el prefab reconstruido, los huesos, la malla y los enlaces de la cámara, el grabador, la configuración de sensores y el botón de Captura. El empaquetado de Windows quedó en pausa.
- Con un nodo conectado, COM3 recibió 664 tramas en 11 s. En Play Mode, la escena de Captura recibió lecturas de la MAC `A4:CF:12:E8:A8:EA` y registró 8,9° de giro en el brazo izquierdo, asignado solo en la copia de prueba. Unity registró el resultado, aunque la salida automatizada del Editor agotó su tiempo.
- Se regeneraron el pipeline URP de PC y su renderer conservando los GUID originales. La vista Game de Captura mostró el avatar, el suelo y las paredes sin magenta tras actualizar los assets.
- COM3 recibió tramas de los seis nodos durante una muestra de 30 s: `5C:CF:7F:12:80:EF`, `5C:CF:7F:12:85:17`, `A4:CF:12:E8:A8:EA`, `CC:50:E3:3B:C4:81`, `CC:50:E3:6E:56:C8` y `D8:F1:5B:15:3D:F1`. La MAC `5C:CF:7F:12:80:EF` no figuraba en la captura anterior de cinco nodos.
- En Unity se vincularon los seis nodos a huesos con un mapa temporal y se grabaron 240 muestras CSV. Se comprobaron las 18 columnas Euler, tres por nodo, sin valores vacíos. Falta comprobar el mapa según el montaje físico y los contadores de descartes del receptor.
- Se asignaron números fijos del 1 al 6 a las MAC físicas. En Unity se verificó la entrada por número o MAC, la reasignación a otra parte del cuerpo, la conservación del número y el rechazo de duplicados y números desconocidos. La tabla de etiquetas quedó en `docs/presets.md`.

## 2026-12-03 — Validación de captura y entrega en pausa

- `macs_esp01.bat` muestra número y MAC desde el inventario de Unity. El modo Receptor se verificó con los seis nodos y exportó el número al CSV.
- Se guardó el montaje real en las preferencias locales del Editor. Los sensores #1, #2, #3, #5 y #6 movieron los segmentos correctos; la prueba del #4 (cadera) se aplazó hasta poder cargarlo. La grabación previa con seis nodos usó un mapa temporal.
- El flujo Captura → Comparación pasó con cinco nodos: dos CSV de 300 y 301 muestras, un reporte y cuatro barras. `init.ps1 -RequireUnity` y las dos suites pasaron.
- Los cambios de Unity quedaron en el commit local `3da8d6e`. Se detuvo el build de Windows desde el clon limpio a petición del usuario, sin generar un ejecutable nuevo. Solo se reanudará por indicación expresa.
- El usuario confirmó que el sensor #4 (cadera) funciona correctamente; la prueba de movimiento de la cadera queda aplazada hasta que pueda cargarlo, sin bloquear el resto del trabajo.
- **Cierre de sesión:** el usuario pidió dejar H-007 en pausa y terminar la sesión. No se modificó el firmware del receptor; el contador de paquetes rechazados por tamaño sigue pendiente. H-007 permanece como única feature `in_progress` y es el punto de retoma. El build abortado en `C:\Semillero-local\tesis-release-3da8d6e` terminó con Unity exit=1 y sin `Tesis.exe`; no es una entrega.
- Se fijó en `docs/harness.md` y `.agents/leader.md` la regla de una feature por sesión, trabajada hasta cerrarla o declararla `blocked`, sin mezclar trabajo de otras features.
