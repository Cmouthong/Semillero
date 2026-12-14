# Revisión independiente H-044 — Disposición compacta, foco y contraste

**Veredicto: aprobado. Recomendación: `done`.**

Revisé el diff respecto a `f2c60d7`, [la implementación](impl_H-044.md), los tres criterios de `feature_list.json` y los puntos aplicables de [CHECKPOINTS](../CHECKPOINTS.md), según la [evidencia por área](../docs/verification.md#ci-y-evidencia-por-área). Repetí el preflight y las comprobaciones de archivos; la evidencia del Editor y del Player permitió revisar el cambio sin relanzar Unity.

## Hallazgos por severidad

- **Bloqueantes, mayores y menores:** no encontré regresiones concretas en el cambio revisado.
- **Alcance:** el diff preparado pasa `git diff --cached --check`. El árbol local tiene cambios ajenos sin preparar: el ajuste de antialiasing en `QualitySettings.asset`, espacios finales en `UniversalRenderPipelineGlobalSettings.asset`, la escena borrador y los archivos locales de skills. No los cuento como parte de H-044. El runner del Player repone los dos assets de configuración desde `HEAD` y excluye la escena borrador. El diff de H-044 no modifica firmware, gestor de presets, parser serial ni contrato del analizador.

## Evidencia de aceptación

Las rutas de ensayo siguientes son relativas a `%LOCALAPPDATA%\Temp\opencode`.

### 1. Modo de pantalla fijo, sin solapamientos en tres tamaños

Inspeccioné los tres montajes `H044-evidencia/vistas-*.png` y, a 640 × 480, los PNG individuales de Preparación, Archivos y el estado cancelado. En las capturas revisadas se distinguen el avatar, el estado, los avisos y las acciones. En Inicio el botón de pantalla tiene su propio espacio respecto de **Comparar archivos**; en Archivos, el aviso de cancelación ocupa dos líneas a su izquierda; en Resultados el botón y el resumen quedan fuera del visor de barras e informe. Verifiqué de forma independiente las dimensiones efectivas y SHA-256 de los **18 PNG** contra `dimensiones-y-sha256-png.txt`. Los tres logs `comparacion-*` pasan la prueba que desplaza el informe y compara la posición del resumen y de **Modo de pantalla (F11)**.

### 2. Tab, Mayús+Tab, retorno del foco, estados y contraste

Leí los nueve logs finales en `H009-190e6d27` y cotejé las líneas con `H044-evidencia/marcadores-finales.txt`. El banco envía eventos de teclado al Game View y verifica el `EventSystem`; los recorridos registrados son tramos representativos por vista, no una enumeración de todas las filas dinámicas.

| Tamaño efectivo | Inicio (`overlay-*`) | Preparación, Captura y detalle (`captura-*`) | Archivos y Resultados (`comparacion-*`) |
|---|---|---|---|
| 640 × 480 | H-044 l. 1050; H-021 PASS | H-044 ll. 739, 1036, 1579; H-041 PASS l. 1594 | H-044 ll. 876, 1218; H-024/H-042/H-043 PASS |
| 1536 × 864 | H-044 l. 1050; H-021 PASS | H-044 ll. 758, 1055, 1598; H-041 PASS l. 1613 | H-044 ll. 879, 1220; H-024/H-042/H-043 PASS |
| 3840 × 1080 | H-044 l. 1051; H-021 PASS | H-044 ll. 764, 1061, 1604; H-041 PASS l. 1619 | H-044 ll. 881, 1222; H-024/H-042/H-043 PASS |

Los nueve logs también llegan a `PASS flujo de perfiles`. Captura conserva los PASS de puerto, caducidad, montaje y traspaso del CSV; verifiqué las huellas de los tres CSV sintéticos retenidos. El log previo fallido de 1536 × 864 queda como antecedente del banco: el diff sincroniza con una marca posterior en la cola antes de medir el efecto de las tramas inválidas. No cambia el transporte de producción. Se ejercitaron flechas y cancelación en Inicio, Escape y Enter en los campos de Comparación, y retorno al botón de origen con Escape y con **Cerrar** en el detalle. Los estados se expresan con texto y las barras destacadas se identifican también mediante el asterisco y su leyenda.

Recalculé las muestras de píxeles con `H044-evidencia/medir-png.py` y cotejé los pares declarados en los logs con los umbrales. Texto normal (mínimo 4,5:1): **Iniciar comparación** 10,39:1, aviso demo 5,49:1, **Detener** 7,43:1, **Comparar esta sesión** 5,71:1; el banco registra 4,58:1 en el campo con foco y 5,72:1 en la ruta seleccionada. Una muestra adicional de **Guardar e iniciar** en Preparación da 5,16:1. Texto grande (mínimo 3:1): título de Comparación 15,87:1. Foco (mínimo 3:1): **Modo de pantalla** 7,58:1 frente al exterior y 7,95:1 frente al relleno; **Cambiar archivos** 10,39:1 y 4,74:1, respectivamente. Las muestras acreditan los pares medidos, no una auditoría exhaustiva de contraste.

### 3. Player Windows x64, F11, selector nativo y 125 % efectivo

En `H044-evidencia/nativo-28b28fab/`, `compilar.log` termina con `Build Finished, Result: Success`. Revisé `player.log` ll. 35–48, la sonda `VerificarSelectorH044.cs`, las cuatro capturas y `dpi-hkcu.txt`. El HWND tiene conciencia por monitor (`awareness=2`), DPI de ventana y de sistema de 120 y DPI efectivo de monitor de 120 × 120; el cliente es 640 × 480 tanto en el contexto original como en Per-Monitor V2 y coincide con `Screen`. `AppliedDPI=120` antes y después del ensayo; la lectura independiente de `HKCU:\Control Panel\Desktop\WindowMetrics` también dio 120. Con dos eventos F11 del Input System, el Player pasó a pantalla completa de 1920 × 1080 y volvió a ventana de 1280 × 720, conservando el control seleccionado.

Los dos diálogos Win32 reales cancelaron con la precarga, eligieron sendos archivos homónimos de carpetas distintas y cancelaron de nuevo sin perder las rutas ni el foco. La sonda verifica nombre, procedencia y ruta del CSV. El gancho del Editor solo sustituye el retorno del selector; esta comprobación nativa usa el comparador de producción. El diff conserva uGUI/TMP y las capturas muestran la identidad **Estudio de movimiento**.

## Arnés, paridad y cierre

- `.\preparar_desarrollo.ps1 -DryRun` confirmó el avatar preparado. Repetí `.\init.ps1 -RequireUnity`: terminó en `[OK] Entorno listo`, tres suites verdes y preflight Unity correcto. Las advertencias de puertos, Arduino CLI y ejecutable instalado no afectan a este ensayo.
- `feature_list.json` y `progress/current.md` identifican una única feature activa: H-044. `progress/history.md` conserva el cierre de H-043. El comportamiento y su verificación están documentados en `docs/app_flow.md` y `docs/verification.md`.
- Recalculé los hashes de los seis scripts de producción y los tres del banco. Coinciden con `H044-evidencia/paridad-final.txt` y, para los seis de producción, con `nativo-28b28fab/paridad-fuentes.txt`. La única excepción declarada para el Editor es el hash del comparador con el gancho; `paridad-editor.txt` corresponde a una ronda anterior y no sustituye a la paridad final.
- Cotejé `limpieza.log` con el estado actual: no quedan las copias, builds, binarios de ensayo, preferencias de las seis identidades probadas ni procesos de esas corridas. Se conservan logs, PNG, CSV sintéticos y las sondas de reproducibilidad fuera del repositorio. No encontré secretos ni instrumentación de ensayo en el código de producción revisado.
- Quedan fuera de esta verificación el receptor y los nodos físicos, el MP4, el instalador y el escalado al 150 %. Captura se verificó con puerto y telemetría sintéticos; el criterio de escalado queda cubierto por el 125 % nativo.
