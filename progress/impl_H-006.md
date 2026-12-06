# H-006 — Selector de perfil de ejercicio

El menú permite elegir **Press banca plano**, **Sentadilla** o **Configuración manual**. La selección se guarda inmediatamente en `MoCap_PerfilEjercicio`. Captura aplica seis slots con sus MAC del inventario (o MAC explícitas) y mapas de ejes. Tanto los paneles como la conexión, el avatar y el grabador reciben la misma copia de `SensorConfig` para la escena.

- Los ajustes manuales existentes `MoCap_MAC_*`/`MoCap_Map*` siguen disponibles en **Configuración manual**. Los cambios hechos desde Captura con un perfil activo se guardan en claves propias de ese perfil. Los valores que coinciden con el asset no se copian a las preferencias, para que una edición posterior del asset pueda actualizar sus valores iniciales.
- El perfil conserva el nombre y hueso originales del slot. La calibración sigue usando el vínculo H-005 `slot + hueso + MAC`; al reasignar el sensor a otro slot no se arrastra el montaje. El selector no crea referencias de montaje.
- El perfil aplica vista, distancia y altura de cámara y el ajuste de estabilización del avatar. Comparación precarga su referencia CSV y destaca las articulaciones configuradas que estén en ambos archivos. La referencia incluida se prepara en la caché temporal; el diálogo de selección manual sigue disponible.
- Los perfiles se duplican o crean en el Inspector. Se eligieron dos perfiles iniciales según los grupos de slots del proyecto, con los mapas predeterminados de Captura. Sus CSV son demostrativos y están señalados como sintéticos; no son patrones biomecánicos de referencia. Véase `Tesis Unity/Documentacion/Perfiles de ejercicio.md`.

## Archivos

- `Tesis Unity/Assets/Scenes/MenuPrincipal.unity`
- `Tesis Unity/Assets/Scripts/PerfilEjercicio.cs` y su `.meta`
- `Tesis Unity/Assets/Scripts/{GestorMenuPrincipal,GestorConfiguracionInicial,SensorConfig,ControladorVistaCamara,ControladorHuesosMoCap,ComparadorSesionesMoCap,GraficoSimilitudMoCap}.cs`
- `Tesis Unity/Assets/Resources/PerfilesEjercicio/`: dos assets de perfil y sus dos CSV con sus `.meta`
- `Tesis Unity/Documentacion/Perfiles de ejercicio.md`
- `tests/run_perfil_ejercicio.ps1` y `tests/VerificarPerfilEjercicio.cs`

## Verificación

- `.\init.ps1 -RequireUnity` al inicio y después de implementar: código 0, dos suites de arnés y preflight estático de Unity correctos.
- Unity 6000.5.8f1 importó la copia limpia desde cero. El log `importar.log` incluye ambos assets y ambos CSV importados y cierre normal del Editor sin errores de C#.
- `.\tests\run_perfil_ejercicio.ps1 [-PythonPath <carpeta-de-fastdtw>]`: crea una copia local sin `Library` ni ajustes personales, reutiliza el FBX de terceros del workspace, separa PlayerPrefs con un nombre único de producto, bloquea la apertura serial solo en la copia e importa con Unity 6000.5.8f1. El segundo proceso comprueba la restauración y abre Comparación; requiere `python.exe` con NumPy, pandas, SciPy, matplotlib y fastdtw.
- `PASS perfiles`: en Play Mode se eligieron Press banca y Sentadilla desde el desplegable y se abrieron por los botones del menú. Captura cargó los seis slots, MACs y mapas esperados, y aplicó la cámara. Se inyectó una trama de prueba al parser, se verificaron seis paneles y se guardó una MAC de prueba mediante **Guardar**. Una referencia sintética ya existente del sensor #2 se cargó para su combinación y no se transfirió al cambiar la MAC o el slot/hueso. Al regresar a configuración manual se recuperaron sus 13 slots y sus preferencias.
- `PASS reinicio`: un proceso nuevo de Unity restauró el perfil y su MAC de prueba. En **Comparación → Iniciar**, el CSV precargado y el evaluado sintético produjeron el reporte, cuatro barras y el resaltado de los codos. La prueba corrió sin visualización gráfica del Editor (`-batchmode -nographics`) y sin acceder a COM ni calibrar el sensor #4.
- Evidencia en `%LOCALAPPDATA%\Temp\opencode\H006-1fed5da7\{importar,perfiles-verificado,reinicio-verificado}.log` y `Proyecto\Registros_MoCap\Graficos\`. Los procesos del Editor registraron al arrancar una `ArgumentOutOfRangeException` de `UnityEditor.Search.SearchDatabase` y terminaron con ambos `PASS`. Los ocho scripts de H-006 en la copia probada coinciden por hash con los del workspace.
- Se validaron las cabeceras y muestras de ambos CSV incluidos. El analizador Python, ejecutado aparte con el CSV sintético de Sentadilla, devolvió las cuatro articulaciones esperadas (caderas y rodillas).
- `git diff --check` para los cambios de H-006 y la validación de espacios de los archivos nuevos: correctos.
- Se mantiene el motor DTW. Su reporte detallado todavía contiene secciones de pedaleo de la aplicación original. Los perfiles configuran la referencia y el resaltado de articulaciones; no cambian el cálculo de similitud.
- Build distribuible de Windows y validación física de H-005 pendientes por instrucción del usuario.

## Correcciones tras la revisión

- `Tesis Unity/Assets/Scenes/EscenaCapturaMoCap.unity`: el botón **Guardar ejes y volver** está anclado al borde inferior del panel de ejes y conectado a su propia acción. Esta acción guarda los ejes mediante las mismas claves que usa la configuración general, vuelve al panel anterior y aplica la configuración con el reinicio de recepción y la recarga del avatar que ya usa Captura. Conserva las preferencias de COM, MAC y las referencias de montaje.
- `PerfilEjercicio` valida que exista un CSV con datos. El menú excluye el perfil inválido e indica cuál es y qué falta en el log. Si Comparación se abre con una selección obsoleta que perdió su CSV, muestra el motivo y requiere elegir una referencia manual antes de iniciar.
- El banco amplía el recorrido normal con **Cambiar EJES → Guardar ejes y volver** en modo manual y en Press banca. También duplica Sentadilla sin referencia en la copia aislada para probar el rechazo en el menú y el aviso de Comparación.
- `PASS perfiles` tras la revisión: el botón cerró el panel y aplicó el mapa X de Pecho en ambos modos. Press banca guardó `-x` en su propia clave; Sentadilla conservó `x`. Manual conservó sus ajustes al entrar, cambió su mapa de `-x` a `x` y lo restauró al reabrir Captura. El menú rechazó el duplicado sin CSV, limpió esa selección y mostró el diagnóstico con nombre del perfil en el log.
- `PASS reinicio` tras la revisión: otro proceso de Unity 6000.5.8f1 recuperó `-x` en Press banca mientras el mapa manual seguía en `x`. Comparación completa conservó el reporte y las barras. Al abrir con la selección inválida, explicó la falta de CSV y no inició el análisis hasta elegir un archivo base. Evidencia: `%LOCALAPPDATA%\Temp\opencode\H006-1fed5da7\{perfiles-revision,reinicio-revision}.log`; los cuatro archivos Unity corregidos y la prueba coinciden por hash con la copia aislada. Sin puertos abiertos, calibración del #4 ni build distribuible.
- Una segunda copia desde cero (`.\tests\run_perfil_ejercicio.ps1`) también importó y obtuvo `PASS perfiles` y `PASS reinicio`; logs en `%LOCALAPPDATA%\Temp\opencode\H006-2226018d\`. Esa ejecución incluye el botón, la persistencia y el aviso sobre el CSV faltante. La comprobación de que **Iniciar** exige elegir un CSV cuando falta la referencia se añadió después de tomar esa copia y pasó en la ejecución de revisión indicada arriba.
- `.\init.ps1 -RequireUnity` volvió a pasar antes y después de estas correcciones; `git diff --check` restringido a H-006 pasó.
- El cambio de espacios en `Tesis Unity/Assets/UniversalRenderPipelineGlobalSettings.asset` ya estaba en el árbol antes de H-006. Se conservó tal como estaba; su investigación queda a cargo del líder.
