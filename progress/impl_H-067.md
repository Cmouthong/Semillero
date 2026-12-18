# H-067 · Composición y preferencias

**Base:** `20aa28e`, rama `feat/H-067-ui-preferencias`. **Riesgo observado: R3**, por la compatibilidad con preferencias de versiones anteriores y la composición de siete vistas. Usé `codebase-design` para mantener dos interfaces: operaciones de preferencias por dominio y composición que devuelve los controles que consumen las vistas.

**Archivos principales:** [`CompositorMoCap` y sus parciales](../Tesis%20Unity/Assets/Scripts/CompositorMoCap.cs), [`PreferenciasMoCap`](../Tesis%20Unity/Assets/Scripts/PreferenciasMoCap.cs), las tres [escenas operativas](../Tesis%20Unity/Assets/Scenes), [`VerificarPreferenciasMoCap`](../tests/VerificarPreferenciasMoCap.cs) y [`run_perfil_ejercicio.ps1`](../tests/run_perfil_ejercicio.ps1). El contrato y los comandos quedan en [arquitectura](../docs/architecture.md#composición-de-las-vistas-h-067), [convenciones](../docs/conventions.md#registro-de-windows) y [verificación](../docs/verification.md#unity).

## Composición y foco

| Recorrido | Antes | Después |
|---|---|---|
| Inicio | `MenuPrincipal.unity` fijaba identidad y botones; `GestorMenuPrincipal` volvía a dimensionarlos y construía selectores y acciones. | La escena fija identidad, marco y ancho y posición horizontal de los botones existentes. `CompositorMoCap.Inicio` compone selectores y acciones y dispone la fila en altura según la carga externa. |
| Historial | El parcial de `GestorMenuPrincipal` creaba la hoja y colocaba rótulos, selectores y botones al consultar las sesiones. | El mismo compositor de Inicio construye la hoja e instala los estilos. El parcial consulta, filtra, pagina, presenta avisos y devuelve el foco a Inicio. |
| Preparación, Captura y Ejes | `EscenaCapturaMoCap.unity` colocaba controles y `VistaCapturaMoCap` los recolocaba; `FilaConfiguracionSensor` montaba un layout provisional que la vista desactivaba. | La escena mantiene el Canvas, paneles raíz, interiores de las tres listas y controles dentro del mapa global. El compositor fija hojas y columnas, enmarca las listas y coloca los controles adoptados, cuyos rectángulos en escena son neutros. Reutiliza el título serializado de Ejes. Las filas compactas omiten el layout provisional; sus prefabs siguen sirviendo como plantillas y las llamadas públicas conservan la presentación anterior fuera de la vista compuesta. |
| Comparación y Resultados | `EscenaComparacion.unity` colocaba roles, campos, botones y paneles; `ComparadorSesionesMoCap` los recolocaba y construía bandas, resumen y visor. `GraficoSimilitudMoCap` construía su propio layout. | La escena fija los controles de selección y las zonas de estado y detalle. El compositor alinea las bandas con los roles de la escena y compone resumen, visor, exportación y gráfico. Comparación conmuta el visor de estado a Resultados y conserva transiciones, foco, selección y callbacks. El gráfico mantiene el relleno y las filas visibles según los datos. |

Los parciales de `CompositorMoCap` comparten paleta, tipografía, estados visuales y montaje de controles. `FocoCapturaMoCap` conserva los bordes y Tab y concentra el desplazamiento hasta el foco; `ControladorModoVentana` conecta los botones con F11 y el modo global. Las vistas mantienen los estados de navegación y de sesión. Se conservaron los identificadores, jerarquías serializadas, referencias a prefabs y callbacks de las tres escenas.

## Inventario de preferencias

Las cinco clases runtime tenían 29 llamadas directas. Ahora las cinco consumen `PreferenciasMoCap`, único acceso de producción a `PlayerPrefs`.

| Consumidor anterior | Acceso actual y contrato |
|---|---|
| `ConfigurarEscenaEjercicio` (4 llamadas) | Perfil seleccionado por nombre de asset en `MoCap_PerfilEjercicio` (`String`, vacío por defecto); manual elimina la clave. La carga externa sigue en memoria. |
| `GestorConfiguracionInicial` (9) | Puerto en `MoCap_COM` (`String`, vacío; lectura recortada y en mayúsculas invariantes). Aplica y guarda `MoCap_MAC_<Slot>`, `MoCap_MapX/Y/Z_<Slot>` y sus equivalentes `MoCap_Perfil_<asset>_<campo>_<Slot>` (`String`); por defecto usa los datos del asset y `x`, `z`, `-y` si faltan ejes. El perfil descarta ejes persistidos inválidos, no hereda manual, y borra overrides iguales al valor del perfil; manual conserva el valor previo o guarda el editado. La MAC vacía se distingue de la ausencia; los ejes vacíos no se escriben. Puerto y asignaciones se confirman juntos al iniciar; guardar solo Ejes confirma su propio lote. `MapW` nunca tuvo clave. |
| `ControladorHuesosMoCap` (3) | `MoCap_MontajeV1_<Slot>_<Hueso>_<MAC>` (`String` JSON, vacío por defecto). El nombre de clave cacheado en `VinculoSensor` no está serializado; la comparación de vínculos y la serialización y validación de orientaciones permanecen en el controlador. Montaje confirma después del lote y no distingue perfiles. |
| `ControladorModoVentana` (9) | `MoCap_ModoVentana` (`Int`, `0` por defecto, solo `1` es ventana). F11, Alt+Enter y botones siguen la misma ruta y guardan el modo solicitado. |
| `SuperposicionAngulosArticulares` (4) | `MoCap_AngulosOverlay` (`Int`, solo `1` es visible, respaldo `1` para una clave que existe; si falta, conserva el `mostrar` serializado o público). H-065 no aplica esta preferencia ni la sobrescribe. |

Los presets `scripts/aplicar_preset_ejes.ps1` y `scripts/capturar_preset_ejes.ps1`, vía `scripts/presets_lib.ps1` y `scripts/presets_ejes.ps1`, conservan `-RegistryPath`, la ruta predeterminada `HKCU:\Software\DefaultCompany\Tesis` y los nombres y tipos de los tres mapas manuales. Los bancos `H005CapturaEditor`, `MedirCapturaH039`, `VerificarPerfilEjercicio`, `VerificarVarianteH045`, `VerificarVistaCaptura`, `VerificarVistaHistorial`, `VerificarGuiaAngular` y `VerificarPlayerBeta` siguen usando claves literales en sus identidades aisladas, como lectores/escritores independientes del contrato. `tests/test_presets.ps1` mantiene su clave de registro de prueba. H-020 conserva la marca visible SINCO, `DefaultCompany` / `Tesis`, los datos de usuario y las rutas de sesión y auxiliares. CSV, JSON, PNG e HTML conservan sus lectores y formatos.

## Evidencia y reproducción

- `.\preparar_desarrollo.ps1 -DryRun`: par original del avatar válido. `.\init.ps1 -RequireUnity`: cinco pruebas PowerShell y preflight, sin usar el Editor del proyecto de trabajo.
- `dotnet run --project tests/ContinuidadToma.csproj --artifacts-path $salida`: pasó, incluidos H-064 (índice y perfiles), H-065 (validación) y H-066 (informe puro). `$salida` fue un directorio temporal exclusivo, retirado al terminar.
- `python -B tests/verificar_contrato.py`: pasó con dependencias del analizador en una ruta de prueba. Cotejó CSV y lector Python, legado y resultado parcial.
- Comprobación estática: un único archivo usa `PlayerPrefs`, GUID nuevos de 32 dígitos sin colisiones, mismos IDs, componentes, jerarquías, callbacks y fuentes de prefab en las tres escenas. Las posiciones y offsets trasladados a escena coinciden con el cálculo previo de `RectTransform` para Comparación, Resultados, los tres visores de lista de Captura y el mapa global. `git diff --check -- 'Tesis Unity/Assets/Scripts' 'Tesis Unity/Assets/Scenes' tests docs progress/impl_H-067.md` pasó para el alcance de la implementación.
- `.\tests\run_perfil_ejercicio.ps1 -VerificarPreferencias`: pasaron defaults, datos legados, guardado/borrado y recuperación tras reinicio con dos procesos de Editor por lotes sobre la misma identidad aislada. Los dos `PASS` finales quedan en `preferencias.log` y `reinicio.log` en `%LOCALAPPDATA%\Temp\opencode\H067-3a17b0dd`; el runner retiró el proyecto y las preferencias.
- `.\tests\run_perfil_ejercicio.ps1 -VerificarHistorial`: `[H-064] PASS Historial` en 640×480, 1536×864 y 3840×1080. Evidencia en `%LOCALAPPDATA%\Temp\opencode\H064-df1d9299`; copia y preferencias retiradas.
- El primer diagnóstico de guía (`H065-fff3936b`) y el banco general con overlays (`H009-29a5746a`) agotaron los 600 s de importación mientras coincidían con otras tareas en copias independientes. Terminaron antes del recorrido gráfico; se conservaron `importar.log` y se retiraron las copias y sus identidades. Para la prueba focal de preferencias se redujo el proyecto aislado a los scripts del adaptador y sus dependencias, manteniendo el backend real de Unity. La comprobación estática también detectó una escala de 2,75 heredada en los selectores de ejes globales: la escena ahora serializa la escala unitaria que antes aplicaba el compositor.
- La repetición de `.\tests\run_perfil_ejercicio.ps1 -VerificarGuiaAngular` pasó en 640×480, 1536×864 y 3840×1080. Los `PASS` de H-065 cubren fases, intervalos, foco, cobertura, modo manual y CSV. Evidencia en `%LOCALAPPDATA%\Temp\opencode\H065-5d2a7fe5`; copia y preferencias retiradas.
- El auxiliar autónomo se empaquetó desde una copia de las fuentes sin cambios. Se detuvo la suite complementaria del binario después de que generara 20 carpetas de gráficas sintéticas, sin un `PASS` integral. Se conservaron `H067-auxiliar-evidencia.log` y `H067-auxiliar-graficos/` bajo `%LOCALAPPDATA%\Temp\opencode`; se retiraron la copia de fuentes, la ejecución temporal, el binario y las dependencias de ese ensayo.

Comandos del banco final del líder con el avatar preparado, Unity 6000.5.8f1 y `python.exe` con las dependencias del analizador y PyInstaller. Queda pendiente completar la corrida general de perfiles y overlays. Ejecuta los bancos en serie. Si los módulos están en una ruta adicional, indica `-PythonPath <directorio-de-modulos>`; si están instalados en Python, omítelo. `$auxiliarActual` apunta a un `analizador_mocap_dtw.exe` empaquetado desde una copia aislada de `Tesis Unity/codigos python/` con `python -B "$fuentesAisladas\compilar_analizador.py"`.

```powershell
.\preparar_desarrollo.ps1 -DryRun
.\init.ps1 -RequireUnity
.\tests\run_perfil_ejercicio.ps1 -VerificarPreferencias
.\tests\run_perfil_ejercicio.ps1 -VerificarHistorial
.\tests\run_perfil_ejercicio.ps1 -VerificarGuiaAngular
.\tests\run_perfil_ejercicio.ps1 -VerificarOverlayInicio -VerificarOverlayCaptura `
    -VerificarOverlayComparacion -AuxiliarActual $auxiliarActual
.\init.ps1 -RequireUnity
```

Los tres overlays se verifican a 640 × 480, 1536 × 864 y 3840 × 1080 en un escritorio desbloqueado. Exigir `PASS` de foco (H-044), Inicio (H-021 y H-046), Captura (H-022, H-038 y H-042), Historial (H-064), guía angular (H-065), Comparación (H-024, H-042 y H-043) y exportación (H-066). Conservar los logs de perfiles/reinicio, capturas, CSV sintéticos e informes HTML. Tras cerrar el banco general, usar como `$bancoGeneral` la carpeta `H009-<id>` que anunció ese comando:

```powershell
if ((Split-Path -Leaf $bancoGeneral) -notmatch '^H009-([0-9a-f]{8})$' -or
    (Split-Path -Parent $bancoGeneral) -ne (Join-Path $env:LOCALAPPDATA 'Temp\opencode')) {
    throw 'Se requiere la carpeta exacta del banco general cerrado.'
}
$producto = 'MoCapHarnessH009_' + $Matches[1]
$proyecto = Join-Path $bancoGeneral 'Proyecto MoCap'
foreach ($evidencia in @('Registros_MoCap', 'Videos')) {
    $original = Join-Path $proyecto $evidencia
    if (Test-Path -LiteralPath $original) { Move-Item -LiteralPath $original -Destination $bancoGeneral }
}
$caches = @(Get-ChildItem -LiteralPath $bancoGeneral -Directory -Filter 'Temp-*' | Select-Object -ExpandProperty FullName)
foreach ($ruta in @($proyecto, "HKCU:\Software\MoCapHarness\$producto",
        "HKCU:\Software\Unity\UnityEditor\MoCapHarness\$producto",
        "$env:USERPROFILE\AppData\LocalLow\MoCapHarness\$producto", "$env:LOCALAPPDATA\Temp\MoCapHarness\$producto",
        (Join-Path $bancoGeneral 'auxiliar'), (Join-Path $bancoGeneral 'build'),
        (Join-Path $bancoGeneral 'analizador_mocap_dtw.spec')) + $caches) {
    if (Test-Path -LiteralPath $ruta) { Remove-Item -LiteralPath $ruta -Recurse -Force }
}
```

## Correcciones de revisión y banco del líder

- `H009-aca3fe39` pasó los tres overlays completos, perfiles, reinicio y H-066 antes de las correcciones de escena. Se retiraron la copia y las preferencias, preservando logs y registros de prueba.
- En Comparación, los siete controles serializados dejan los estados de color al compositor; no se duplican sus `ColorBlock` en la escena. En Captura, el visor de las tarjetas recuperó los offsets `(4, 4)` y `(-13, -4)` de la versión anterior. `tests/test_composicion_ui.ps1` sigue ambas referencias en las escenas y detecta si reaparecen las dos regresiones.
- Pasaron las seis pruebas de `.\init.ps1 -RequireUnity`, la suite C# y la comprobación de wiki con las correcciones.
- **Banco final `H009-05362ce1`:** pasó perfiles y reinicio, y foco y geometría de Inicio, Captura (incluidos Ejes y la precarga de Comparación), Comparación y Resultados en 640×480, 1536×864 y 3840×1080. La exportación H-066 también pasó en los tres tamaños; a 640×480 se comprobó con Python y el auxiliar autónomo, un CSV legado, una demostración y un fallo de escritura recuperable. Las huellas de las escenas coinciden con las que cotejó la revisión independiente en esa copia.
- Se retiraron el proyecto aislado, sus preferencias, las cachés del banco y los binarios y dependencias de prueba. Se conservaron logs, PNG, HTML y registros de prueba.
