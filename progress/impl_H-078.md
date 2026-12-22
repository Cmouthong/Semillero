# H-078. Montaje fijo en Captura

Captura usa el mapa del catálogo para orientar el avatar con perfil y en modo manual. **Centrar en T (C)** vuelve a tomar la referencia de sesión sin alterar los registros de montaje de H-005. La T temporal queda hasta H-079.

**Riesgo R2.** El cambio afecta a los huesos mostrados y, por tanto, a las columnas angulares de nuevas tomas. Base de producto `a15d649` (`origin/main`). H-077 restableció localmente el mismo grabador de esa base. El piloto H-072 está en su rama local de investigación y no se copió al worktree de H-078.

## Decisión

- `GestorConfiguracionInicial` conserva el catálogo `SensorConfig` al configurar la escena. Manual y perfil comparten la copia de asignaciones con `Conexion`, avatar y grabador. El mapa de pose se resuelve contra el catálogo por segmento, independientemente de la MAC y de los valores editados.
- `Conexion` publica la orientación en los ejes del sensor junto con la telemetría remapeada. Para las tramas crudas usa el filtro 6-DoF de montaje; para las antiguas, el cuaternión antes de remapear. `ControladorHuesosMoCap` aplica el mapa del catálogo al giro relativo respecto de la primera orientación válida. **C** vuelve a tomar esa referencia en la sesión; para datos crudos conserva la comprobación de quietud. Los recorridos que no seleccionan montaje fijo pueden leer y escribir la referencia persistente mediante el mecanismo anterior.
- **Ajustar ejes** sigue editando y guardando los ejes de la telemetría del segmento, en el espacio de preferencias correspondiente. En montaje fijo, solo se aplica un mapa que use una vez cada componente (`x`, `y`, `z`, `w`) con cualquier signo. Un mapa malformado o con ejes repetidos usa el predeterminado para toda la secuencia y conserva las preferencias. La edición no reinicia el centrado fijo. Se conservan el formato CSV y los Euler remapeados. No hay cambios de firmware ni migración de datos.

Archivos: esos tres scripts, `SensorConfig`, `PreferenciasMoCap`, `CompositorMoCap.Captura`, `VistaCapturaMoCap`, las pruebas de Captura y su lanzador bajo `tests`, y `docs/architecture.md` y `docs/presets.md`.

Sustituir los ejes en la copia de ejecución habría cambiado los Euler de nuevas tomas y la lectura de **Detalles del sensor**. Mantener allí los valores editables preserva su uso histórico; el catálogo original basta para seleccionar el montaje de la pose.

Se usó `codebase-design` para localizar la selección en la composición de Captura. **Model the Domain** guio el uso del catálogo como selección de ruta y de su slot como mapa de cada vínculo. **Test Behavior, Not Implementation** guio las aserciones sobre la rotación visible del hueso y el valor persistido, además del control positivo de cambiar el mapa del catálogo. **Prove It Works** guio la comprobación en el Editor aislado con el avatar real.

## Verificación

- `.\preparar_desarrollo.ps1 -DryRun`: par de avatar original válido. `.\init.ps1 -RequireUnity` inicialmente informó GUID de paquetes ausentes. Se resolvieron en una importación batch aislada con Unity 6000.5.8f1, con salida `0` (`%LOCALAPPDATA%/Temp/opencode/H078-preflight/importar.log`). Con el caché local de paquetes, el preflight y las seis pruebas del arnés pasaron antes de editar.
- `.\init.ps1 -RequireUnity` al cierre y `git diff --check` salieron con código `0`; `HEAD` y `origin/main` permanecen en `a15d649`.
- **T02:** las fuentes y escenas de la base no contienen el piloto H-072. El recorrido simulado entra desde Inicio, guarda la preparación y mide directamente con los controles de Captura.
- **T03, caso focal:** [`VerificarMontajeFijo.cs`](../tests/VerificarMontajeFijo.cs) repite la misma secuencia cruda con el nodo 2 en `Brazo Izquierdo`, en manual y con perfil, con y sin referencia histórica. Exige igualdad de pose en cuatro puntos con tolerancia de 0,1°, una media vuelta válida aunque un mapa de telemetría editable la anule, y el sentido, eje y amplitud esperados cuando se cambia solo el mapa del catálogo en la copia. Comprueba el retorno a T con el botón después de mover el avatar y coteja el valor guardado de la referencia.
- **Captura y caso focal:** `%LOCALAPPDATA%/Temp/opencode/H009-dc837240/perfiles-reintento.log` salió con código `0`. Pasaron H-078, H-009, H-029 y los seis marcadores de H-053, incluida la relectura del CSV exacto en Comparación. Se conservaron logs y grabaciones sintéticas y se retiraron el proyecto y las preferencias aisladas.
- **Banco desde copia nueva:** `.\tests\run_perfil_ejercicio.ps1 -PythonPath <dependencias> -VerificarOverlayCaptura` salió con código `0`. Pasaron importación, telemetría, continuidad, intervalos, presentación, DTW, perfiles, H-078 y reinicio. Pasaron también Captura, conexión, ejes, centrado temporal con botón, rechazo durante giro con `C` y comparación en 640 × 480, 1536 × 864 y 3840 × 1080. En `%LOCALAPPDATA%/Temp/opencode/H009-c078b687` quedaron los logs, `Registros_MoCap` y `H022-PNG/montaje-centrado-*.png`. Se retiraron el proyecto, las preferencias aisladas, el caché temporal de paquetes del worktree y las dependencias de prueba.
- La primera ejecución de perfiles registró una excepción del indexador de Unity (`SearchInit.IndexationOnStartup`), también presente en el banco base de H-077. En el caso nuevo, el primer intento de volver a Inicio desde Captura se corrigió pasando por Preparación, como en el recorrido normal de la aplicación.
- **T04:** [`docs/presets.md`](../docs/presets.md#montaje-físico-estándar) coteja las caras y bordes de la placa en las fotos de referencia con las [dos rondas de H-070](impl_H-070.md#seis-caras-y-repetición-de-d): A componentes `+Z`, B correa `−Z`, C pines IMU `−X`, D ESP `+X`, E antena `+Y`, F bornera `−Y`. No se comprobó un montaje sobre la persona en esta tarea.
- **Compatibilidad H-005:** `.\tests\unity_h005.ps1 -Directorio <temporal>` produjo `[H005] PASS guardar` y `[H005] PASS recuperar` en procesos separados. El ensayo final terminó con código `0` y limpió la copia y sus preferencias (`%LOCALAPPDATA%/Temp/opencode/H078-H005-final/Guardar.log` y `Recuperar.log`).
- **Preferencias H-067:** `.\tests\run_perfil_ejercicio.ps1 -VerificarPreferencias` pasó preferencias y reinicio, con registro aislado retirado (`%LOCALAPPDATA%/Temp/opencode/H067-2ce12fb5`).
- **Contrato CSV y analizador:** `dotnet run --project tests/ContinuidadToma.csproj --artifacts-path <temporal>`, `python -B tests/verificar_contrato.py` y `python -B tests/verificar_analizador.py` pasaron. Python usó `fastdtw==0.3.4` en un directorio de dependencias temporal. Cubrieron formatos de sesión completa, parcial y solo telemetría, compatibilidad de CSV antiguos, DTW e informes.

## Alcance del ensayo físico

La validación de los gestos, los signos anatómicos, la postura inicial de pie y la primera toma corporal corresponden a [H-079](../docs/plan-captura-simple.md#h-079-guardar-la-primera-toma-del-brazo-derecho).

## Seguimiento de H-078

- [`docs/app_flow.md`](../docs/app_flow.md) y [`docs/verification.md`](../docs/verification.md#unity) describen el centrado temporal, el alcance de **Ajustar ejes** y las pruebas de Captura y del montaje legado.
- [`docs/presets.md`](../docs/presets.md#qué-resuelve) distingue el catálogo de Unity, con ambos pies, y el JSON de presets manuales, con ambas manos. Los catálogos mantienen sus slots; la discrepancia pasa a H-081.

## Corrección de los hallazgos de revisión

- `Conexion.cs` decide el respaldo por los cuatro ejes. Un cambio de norma por muestra ya no puede cambiar la base de los Euler. `PreferenciasMoCap.cs` conserva los ejes editados del perfil en Captura fija para que la decisión use el mapa completo. La ruta legada conserva su respaldo por eje de perfil, su remapeo y su rechazo de cuaterniones anulados.
- `Controlador_paneles.cs` y `GestorConfiguracionInicial.cs` usan la misma guarda de ocupación al abrir y al guardar los ejes. `Conexion` vuelve a mapear la última lectura al guardar, antes de permitir otra toma. El filtro conserva su estado y la lectura conserva su vigencia y su orientación para el avatar.
- `ControladorHuesosMoCap.cs` usa la interpolación existente para llegar al objetivo también en reposo con montaje fijo. El ajuste no añade zonas muertas ni cambia la pose en reposo de los vínculos legados.
- `tests/VerificarMontajeFijo.cs` lee los Euler del CSV publicado para 179,9°, 180° y 180,1° con el mapa repetido `(-y,z,-y,w)`. Comprueba la continuidad y la orientación predeterminada. Prueba también un mapa de perfil malformado sin cambiar sus preferencias y un mapa válido aplicado a la última lectura antes de otra toma. Una secuencia a 1 % exige que la pose todavía esté interpolándose en el primer fotograma quieto y que llegue al objetivo.
- **Laziness Protocol** guio el uso de la guarda de ocupación y la interpolación existentes. **Test Behavior, Not Implementation** guio la comprobación del CSV publicado y la distancia al objetivo en la pose visible.

`.\init.ps1 -RequireUnity` pasó con las seis pruebas del arnés y el preflight estático, y `git diff --check` no señaló problemas de espacios. `python -B tests/verificar_contrato.py` pasó con `fastdtw` del entorno de prueba temporal.

En el árbol corregido, `%LOCALAPPDATA%/Temp/opencode/H009-16b5d0bb/perfiles.log:3377` acredita el caso focal H-078, incluidas las nuevas comprobaciones del CSV y del reposo a baja sensibilidad. Los seis marcadores H-053 pasaron en el mismo log. El banco completo pasó perfiles y reinicio, y los overlays de Captura a 640 × 480, 1536 × 864 y 3840 × 1080. H-005 pasó `guardar` y `recuperar`, incluido el par de cuaterniones legado aceptado/rechazado (`%LOCALAPPDATA%/Temp/opencode/H078-H005-correccion`). Se retiraron las copias y preferencias de ensayo.

La primera comparación del candidato corregido se invalidó en `H078-medicion-final-candidato/compilar.log`: al extraer un método para reutilizar la interpolación, la instrumentación H-039 de la copia temporal quedó fuera del alcance de `datos`. La prueba de producto y los bancos anteriores compilaron. Se movió solo el punto de instrumentación del candidato a la llamada que muestra la pose, antes de repetir la medición. La medición preliminar anterior tampoco se usa: la tercera toma perdió el foco.

## Medición final de un módulo

Se adaptó el banco H-039 en un temporal para ejecutar la misma secuencia de Brazo Derecho por el puerto simulado en dos Players de Windows, a 1536 × 864 y con límite de 60 FPS. Se midió con Unity Frame Timing, tres ventanas de 60 s por versión tras 10 s de calentamiento, sin grabar. Las tres tomas de cada lado mantuvieron el foco y aceptaron las 3.600 tramas ofrecidas, sin rechazos ni descartes de cola. Los resúmenes también distinguen las muestras sobrescritas antes de mostrarse de las que alcanzaron la pose.

| Versión | p95 de cada toma (ms) | Mediana de p95 (ms) |
|---|---|---:|
| `origin/main` (`a15d649`) | 16,676 · 16,674 · 16,677 | 16,676 |
| H-078 corregida | 16,684 · 16,681 · 16,683 | 16,683 |

La variación fue de +0,007 ms (+0,04 %), por debajo del límite de +10 % del plan. El límite de 60 FPS domina los tiempos de este escenario. La medición solo comprueba ese presupuesto de fotograma con un módulo; no cuantifica cuánto tarda el código de orientación por separado ni su margen con seis módulos. Evidencia en `%LOCALAPPDATA%/Temp/opencode/H078-medicion-base` y `H078-medicion-final2-candidato`. Ambas copias temporales se retiraron; los CSV de tiempos, resúmenes y capturas se conservaron.

## Entrada física a Captura

- Se identificó el CP210x en COM5. El lector de comprobación recibió 291 tramas normales del nodo 2 en cinco segundos antes de cerrar el puerto. Se usó el firmware habitual.
- La foto del operador muestra la placa sujeta a la cara externa del brazo derecho, con componentes hacia fuera, antena hacia el hombro y bornera hacia el codo. El recorte se conserva fuera de Git.
- En un Player Windows temporal de Unity 6000.5.8f1 con preferencias separadas y transporte serie real, se ejecutó Inicio → Preparación manual → **Guardar e iniciar**. Captura abrió con el nodo 2 como único módulo en **Brazo Derecho**, COM5 abierto y mapa fijo activo. En diez segundos recibió 602 tramas aceptadas del nodo 2. La captura muestra **En línea · 1/1**, sin panel ni solicitud de gesto del piloto. El operador confirmó que lo vio. La opción **Centrar en T** quedó visible y sin usar.
- El ensayo no calibró ni grabó movimientos y no acredita precisión anatómica. Evidencia local en `%LOCALAPPDATA%/Temp/opencode/H078-fisico-8a895cb5`: `compilar.log`, `player.log`, `entrada-captura.txt`, `captura.png`, `foto-montaje.png` y `recepcion-mesa.txt`.
