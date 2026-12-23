# Guía técnica de SINCO

Para usar la aplicación, empieza por la [guía de usuario](../Tesis%20Unity/Documentacion/Perfiles%20de%20ejercicio.md). Esta guía describe las fuentes que se abren en Unity, sus dependencias y cómo comprobarlas.

## Versiones y almacenamiento

| Entrega | Qué contiene |
|---|---|
| **SINCO**, proyecto actual | `Tesis Unity/` contiene escenas, scripts, perfiles y auxiliares editables. **SINCO** es la marca visible. El nombre de la carpeta del repositorio y el de GitHub (`origin`) siguen siendo `Semillero`; el renombre efectivo está pendiente en H-020. |
| **Tesis MoCap 5.1.2** | Aplicación de una entrega anterior, instalada por separado en el equipo de operación. Su código en ejecución está compilado en `Tesis_Data/Managed/Assembly-CSharp.dll`. Editar las fuentes de SINCO no la actualiza. Su copia de archivo se conserva fuera de Git; véase [el manifiesto](../backups/MANIFEST.md). |
| Beta de Windows x64 | El [distribuible de SINCO](distribucion-windows.md) incluye el Player y el analizador autónomo. |

El cambio de marca conservó la identidad de Unity `DefaultCompany` / `Tesis`. Las preferencias siguen en `HKCU\Software\DefaultCompany\Tesis`, incluidas las asignaciones y mapas manuales; las preferencias del Editor pueden usar esa misma identidad. `codigos python/` se resuelve junto a `Assets` en el Editor y junto al ejecutable en Windows. La beta escribe las sesiones y gráficas en los datos de usuario de Unity; el Editor y los builds habituales conservan sus carpetas `Registros_MoCap/` y `Videos/` junto al proyecto o ejecutable. Usa una identidad de prueba independiente en pruebas automatizadas (el [banco del proyecto](verification.md#unity) ya lo hace).

## Arranque desde una copia limpia

1. En **Windows**, instala **PowerShell 5.1 o superior**, Unity Hub y el Editor indicado en [`ProjectVersion.txt`](../Tesis%20Unity/ProjectSettings/ProjectVersion.txt): **6000.5.8f1**. Activa la licencia de Unity, también necesaria para el banco batch. Obtén una copia del repositorio. No necesitas trasladar `Library`, `Temp`, `Logs`, `UserSettings`, builds ni grabaciones.
2. Con Unity cerrado, ejecuta [`preparar_desarrollo.ps1`](../preparar_desarrollo.ps1) para [restaurar el avatar original](#restaurar-el-avatar-original). Es el único recurso de terceros que debes colocar manualmente para abrir las escenas del proyecto.
3. Prepara [el analizador](../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md#preparar-el-analizador) para Comparación y, si necesitas MP4, [el codificador de vídeo](../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md#preparar-el-codificador-de-vídeo). Para la ruta Python asegúrate de que el Editor herede el `PATH` del entorno que contiene las dependencias. La demostración de Comparación no requiere receptor, flasher, nodos ni codificador.
4. Añade `Tesis Unity/` en Unity Hub y ábrelo con ese Editor. Permite que Unity descargue y resuelva los paquetes de [`Packages/manifest.json`](../Tesis%20Unity/Packages/manifest.json), incluidos URP, Input System y uGUI, y complete la importación. Comprueba en la consola que no haya errores de compilación ni referencias faltantes en las escenas habilitadas o el prefab del avatar. No uses un asset sustituto con otro GUID para dar por buena la importación.
5. Desde la **raíz del repositorio**, ejecuta:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1 -RequireUnity
   ```

   Si el Editor no está en la ruta predeterminada de Unity Hub, añade `-UnityEditorPath` con la ruta completa a `Unity.exe`. El preflight comprueba estructura, versión y referencias; no compila ni ejecuta el Editor.
6. Abre `Assets/Scenes/MenuPrincipal.unity` y pulsa **Play**. [`EditorBuildSettings.asset`](../Tesis%20Unity/ProjectSettings/EditorBuildSettings.asset) habilita `MenuPrincipal` como primera escena, `EscenaComparacion` y `EscenaCapturaMoCap`. Recorre la [demostración de usuario](../Tesis%20Unity/Documentacion/Perfiles%20de%20ejercicio.md#demostración-sin-sensores) o ejecuta las [pruebas aisladas](verification.md#unity) desde la raíz. Si falta un recurso o falla la importación, registra el bloqueo; un preflight correcto no sustituye esa comprobación.

### Restaurar el avatar original

El [inventario de desarrollo](recursos-desarrollo.json) registra el modelo, su fuente y los recursos que se resuelven según el uso:

| Recurso | Cómo se obtiene |
|---|---|
| Avatar `HumanM_Model.fbx` y `.meta` | [Human Basic Motions FREE — Kevin Iglesias](https://assetstore.unity.com/packages/3d/animations/human-basic-motions-free-154271) o una copia autorizada del proyecto/traslado. Destino: `Tesis Unity/Assets/Kevin Iglesias/Human Animations/Models/`. GUID: `2faa610713d3b3c439473daa55e8c60a`. |
| Paquetes de Unity | El Editor los resuelve según `Tesis Unity/Packages/manifest.json` y `packages-lock.json` durante la apertura. |
| Python o auxiliar autónomo | Solo para [comparar CSV](../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md#preparar-el-analizador). |
| Codificador MP4 | Solo para [exportar vídeo](../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md#preparar-el-codificador-de-vídeo). |
| Driver Silicon Labs CP210x | Para [captura física](#diagnóstico-del-enlace-serie) si Windows no reconoce el receptor. |

La auditoría de GUID en escenas, prefabs, assets, controladores y materiales rastreados encontró una referencia a esas carpetas externas: `Assets/Prefabs/HumanM_Model.prefab` usa el FBX. EasyChart y RayznGames tampoco aparecen en scripts ni en el manifiesto.

Si no tienes una copia autorizada, añade el paquete a tu cuenta desde su ficha oficial. En el Editor, abre **Window → Package Manager → My Assets**, selecciona el paquete y pulsa **Download**. Puedes hacerlo en un proyecto auxiliar: para preparar SINCO solo hace falta el `.unitypackage` descargado. En Windows, revisa la caché de Asset Store (por defecto `%APPDATA%\Unity\Asset Store-5.x`, o la ruta configurada en **Preferences → Package Manager**).

Se verificó un `.unitypackage` reconstruido con el par autorizado de la versión 2.4.2. Si la descarga actual de Asset Store no pasa la validación, usa una copia autorizada del par comprobado.

Con el Editor del clon cerrado, ejecuta desde la raíz una de estas variantes:

```powershell
.\preparar_desarrollo.ps1 -OrigenAvatar "C:\Ruta\Human Basic Motions FREE.unitypackage"
.\preparar_desarrollo.ps1 -OrigenAvatar "C:\Ruta\Copia autorizada\HumanM_Model.fbx"
.\preparar_desarrollo.ps1 -OrigenAvatar "C:\Ruta\Copia autorizada"
```

Para el FBX, deja `HumanM_Model.fbx.meta` a su lado. La carpeta puede contener el par directamente o ser la raíz del proyecto Unity o del repositorio de traslado, con la ruta del inventario intacta. El modo `.unitypackage` usa `tar.exe` de Windows para leer `pathname`, `asset.meta` y `asset` del GUID indicado; no instala el paquete completo. El script no descarga ni distribuye archivos.

La validación compara el SHA‑256 del FBX con el del modelo comprobado (versión `2.4.2`), y comprueba GUID, generación de `fileID` y configuración Humanoid en el `.meta`, que copia byte a byte. También admite fuentes autorizadas de otras versiones si conservan esos mismos bytes del FBX y los ajustes requeridos. Un modelo con bytes distintos requiere verificar en Unity su rig y los `fileID` que usa el prefab antes de incorporar su huella al inventario.

Usa `-DryRun` para comprobar el origen y el destino sin instalar. Si el par de destino ya es válido, el script lo conserva. Si falta uno de los dos archivos, el otro debe coincidir byte a byte con el origen para completar el par. Un conflicto se informa sin modificar el archivo local. Si no indicas origen y falta el avatar, el script muestra cómo conseguirlo. Tras el `[OK]`, añade **`Tesis Unity/`** en Unity Hub, espera la importación con el Editor de `ProjectVersion.txt` y comprueba las escenas. El script solo verifica los archivos; Unity confirma el enlace con el prefab.

## Arquitectura y flujo de datos

```text
ESP-01S + ICM-20948 → ESP-NOW → ESP32 DevKit V1 → USB serial → Captura Unity
                                                               ↓
                                            Avatar → CSV y vídeo del avatar
                                                       ↓
                                  Referencia CSV + sesión evaluada → FastDTW
                                                       ↓
                                          Reporte y barras en Unity, PNG
```

- **Nodos corporales.** [`sketch_oct23b`](../sketch_oct23b/sketch_oct23b.ino) lee el ICM-20948 por I²C (`GPIO0` SDA, `GPIO2` SCL), compensa el sesgo del giroscopio al arrancar y transmite a unos 60 Hz por nodo. Usa ESP-NOW en canal 1 y paquetes de 22 bytes: secuencia de 16 bits, nueve componentes vectoriales y temperatura, estas últimas como enteros de 16 bits con signo. `receiverAddress` debe coincidir con la MAC del receptor. El ESP-01S se alimenta a 3,3 V.
- **Receptor.** [`sketch_oct23a`](../sketch_oct23a/sketch_oct23a.ino) recibe, verifica el tamaño del paquete, encola y envía una línea ASCII `{MAC,timestamp,ax,ay,az,gx,gy,gz,mx,my,mz,t}` por USB serial a **1.000.000 baudios, 8N1, sin control de flujo**, terminada en `\n`. La MAC identifica al nodo emisor y el tiempo está en ms desde el primer paquete recibido, según el reloj del receptor. Las unidades son g para aceleración, °/s para giro, µT para campo magnético y °C para temperatura. La velocidad de subida de firmware es independiente de este enlace. El receptor requiere el core Arduino ESP32 3.x y el nodo el core ESP8266 (3.1.2 en la receta del proyecto); para conexión y flasheo, véase [la referencia de hardware](../AGENTS.md#8-cómo-flashear-y-probar).
- **Inicio y Captura.** `ConfigurarEscenaEjercicio` resuelve el catálogo y la selección. Captura aplica el perfil a una copia de `SensorConfig`, compartida por `Conexion`, el avatar Humanoid, los paneles y el grabador. `DecodificadorTelemetria` valida cada línea y devuelve la muestra y el timestamp opcional. `Conexion` conserva el estado de intervalo por MAC y delega la regla en `PoliticaIntervaloMuestra`, que recibe el timestamp `uint?` y la llegada `float` sin usar `Time` ni `Mathf`; después aplica Madgwick 6-DoF a los datos crudos y mapea los cuaterniones. Los timestamps se restan en milisegundos enteros; solo el intervalo se convierte a segundos. Véase la [verificación de sesiones largas y cruce del contador](verification.md#precisión-de-los-timestamps-del-receptor-h-052). El magnetómetro llega como telemetría pero el filtro usa acelerómetro y giroscopio. Los cambios de MAC y ejes se guardan por perfil; el modo manual mantiene sus propias claves. El [gestor de presets PowerShell](presets.md) escribe los mapas manuales en PlayerPrefs; no configura los perfiles de Unity.
- **Comparación.** `ComparadorSesionesMoCap` conserva la selección y su procedencia, y presenta el reporte y las barras con `GraficoSimilitudMoCap` (uGUI y TextMesh Pro). **Probar sin sensores** reutiliza la referencia de press banca plano y carga un evaluado sintético de `Resources/Demostracion/` para esa apertura de Comparación. `TrabajoComparacion` recibe rutas y los bytes de los CSV incluidos que se hayan seleccionado; extrae estos últimos dentro de un temporal propio de cada análisis. Valida los CSV y ejecuta el analizador sin depender de la escena: `ProcesoAnalisisWindows` controla el árbol de procesos y sus salidas, y `SalidaAnalizadorDtw` convierte stdout (`__JSON_DATA__:`) en un resultado con reporte, similitudes, rutas o errores. La tarea publica el resultado después de limpiar el temporal y refleja cualquier cancelación solicitada hasta ese momento. El analizador compara ángulos del avatar en grados. La [referencia de sesiones](../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md) centraliza cabeceras, compatibilidad, cálculo, límites y recetas de auxiliares.

### Composición de las vistas (H-067)

`CompositorMoCap` concentra la composición uGUI que no está en escena, la paleta, la tipografía base y los estados visuales de los controles. Instala el foco con `FocoCapturaMoCap` y conecta **Modo de pantalla** con `ControladorModoVentana`. Las vistas conservan los datos, las acciones y el orden de navegación según los controles disponibles.

| Vista | Propietario de la disposición |
|---|---|
| Inicio e Historial | `MenuPrincipal` fija marco, identidad y rectángulos de Inicio que ya están en escena. `CompositorMoCap.Inicio` compone los selectores, acciones añadidas e Historial. Solo cambia la altura de la fila de acciones de Inicio si se muestra el selector de carga. |
| Preparación, Captura y Ajustar ejes | La escena fija Canvas y paneles raíz, el interior de los visores de lista y los controles dentro de la fila de ejes globales. `CompositorMoCap.Captura` dispone las hojas y columnas, adopta sus controles serializados y compone filas, detalle y guía. Los rectángulos adoptados conservan sus referencias y callbacks; su posición inicial en escena no define el layout en ejecución. |
| Comparación y Resultados | `EscenaComparacion` fija el marco, los controles de selección y las zonas de estado y reporte. `CompositorMoCap.Comparacion` compone bandas y textos alineados con los roles de la escena, resumen, informe y gráfico. El visor compartido cambia de zona al mostrar u ocultar Resultados. |

`PreferenciasMoCap` concentra la persistencia de la aplicación; el [contrato de claves](conventions.md#registro-de-windows) sigue siendo el de H-020.

### Exportación de Resultados (H-066)

Al aceptar la comparación, la vista conserva juntos `ResultadoComparacion` y la procedencia fijada al lanzar el análisis. `InformeSesion` usa esa pareja: toma los nombres base de los CSV, el perfil de análisis y los orígenes de la selección aceptada. Presenta el resumen validado y las claves angulares conocidas, el tempo tipado (ida, pausa y vuelta) y el detalle ROM y bilateral que `MovimientoSesion` reconstruye tras validar todo su bloque. La exportación no usa el texto de la vista, las etiquetas libres de fase ni el reporte libre de stdout: pueden contener rutas o afirmaciones que no forman parte de los datos validados.

Al pulsar **Exportar informe**, la vista guarda el HTML UTF‑8 en `Registros_MoCap/Informes/`. `InformeSesion` cierra un temporal de nombre único en esa misma carpeta y publica con `File.Move` sin reemplazo. El documento usa estilos internos para lectura e impresión, sin enlaces a artefactos ni copias de estos. La ruta de salida se muestra solo en la interfaz. Si la escritura falla, la acción queda disponible sobre el mismo resultado.

### Guía angular por perfil (H-065)

`PerfilEjercicio` admite una lista opcional **Guía angular**. Cada fila declara una serie bilateral con lado explícito del catálogo `ColumnaAngular` y una fase (`Inicio`, `Ida` o `Vuelta`), con mínimo y máximo en grados. `CaderaPromedio` queda fuera: el overlay dibuja cada lado por separado. Los límites de representación son finitos y están en `[0°, 180°]`, ambos incluidos, con hasta tres decimales; el mínimo no puede superar al máximo y la pareja serie/fase no se repite. Se admite el `float` que representa cada milésima de grado. La tarjeta muestra ambos extremos con punto decimal, sin redondear a menos precisión ni usar notación científica. El Inspector identifica el perfil y la fila que hay que corregir. Si hay un error se desactiva la guía completa, se registra el motivo y el resto del perfil queda disponible. Los assets anteriores y el modo manual conservan su presentación y sus controles.

Solo Captura con una guía válida instala la superposición configurada en el avatar. **Mostrar ángulos (F9)** abre la tarjeta en lugar de Montaje y **Elegir fase** recorre manualmente las fases que tienen objetivos, incluida la opción de dejarlas sin seleccionar. La sesión de Captura empieza sin fase ni guía abierta. La tarjeta muestra dos objetivos por página y reserva una línea completa para cada intervalo. F9 la cierra para volver a Montaje; si la calibración con **C** devuelve un resultado, se abre Montaje para mostrarlo.

`SuperposicionAngulosArticulares` conserva el cálculo del arco y el redondeo de la lectura. El modo de guía da más separación vertical a los rótulos vecinos y solo dibuja series de la fase elegida con orientación vigente en ambos segmentos requeridos: pelvis y muslo o brazo para cadera u hombro, y los dos segmentos correspondientes para codo, rodilla o tobillo. Reutiliza la señal del grabador (puerto abierto y edad menor de 250 ms) y la comprobación de que la muestra puede mover el hueso vinculado. Distingue **Sin señal** (ningún segmento requerido vigente), **Cobertura parcial** (uno vigente) y **Lectura no disponible** (geometría no disponible). En esos casos la tarjeta conserva el rango, sin atribuir ningún valor a la pose retenida. La lectura y el rango se muestran de forma neutra y la fase no se registra en CSV ni se comunica al analizador. La validación con nuevos usuarios (H-047) y el ensayo físico del [protocolo de precisión angular](protocolo-precision-angular.md) (H-050) siguen pendientes.

El resumen **Señal actual** conserva su ventana de un segundo por segmento; durante una pérdida, la lectura angular puede quedar sin cobertura antes de que se actualice el recuento del resumen.

### Diagnóstico del enlace serie

En Windows, comprueba el controlador Silicon Labs CP210x si no aparece el receptor. Desde la raíz, con la aplicación fuera de Captura y Arduino sin usar ese puerto, puedes identificar un nodo encendido a la vez (sustituye `COM3` por el puerto real):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\macs_esp01.ps1 -Modo Receptor -PuertoReceptor COM3 -Segundos 30
```

El script muestra MAC y número de inventario si existe; sobrescribe `macs_detectadas.csv` en la raíz cuando registra resultados. Para el flasher y la auditoría, consulta [los modos de lectura](../AGENTS.md#84-script-para-obtener-macs-sin-arduino).

En SINCO, `GestorConfiguracionInicial` restaura `MoCap_COM` y solo lo escribe al guardar. `Conexion` abre exclusivamente el COM solicitado; un hilo por intento lee bloques acotados de bytes ASCII, reconstruye las líneas separadas por `\n` y libera el puerto. Una lectura sin bytes o que vence por tiempo de espera no cierra el puerto. El reintento invalida las lecturas anteriores y conserva el estado de orientación; guardar asignaciones inicia una nueva sesión de orientación. Guardar ejes desde Captura aplica el mapa de telemetría también a la última lectura disponible, sin renovar su vigencia. `VistaCapturaMoCap` presenta por separado el estado del puerto, la recepción de tramas válidas y la señal reciente de las MAC asignadas. La consola identifica el puerto abierto con `[SISTEMA CONEXION]` y registra los errores del enlace con `[SERIAL]`.

### Guardado de la toma

`GrabadorDatosCSV` registra una fila numérica en cada `LateUpdate` válido posterior a la pose del avatar. Al detenerse conserva solo el tramo válido; una tarea de fondo formatea sus filas y escribe un temporal en `Registros_MoCap/`. Cuando termina, publica el CSV completo con `File.Move`, sin sobrescribir sesiones. El ID usa la fecha y hora de inicio; si el nombre ya está ocupado por un CSV, diagnóstico o MP4, añade un sufijo. En el flujo de desarrollo con vídeo, los fotogramas se dejan de capturar al detener la toma y se codifican con el mismo ID una vez publicado el CSV.

El archivo `.diagnostico.json` de [H-053](../progress/impl_H-053.md) se publica tras el CSV, desde otro temporal en la misma carpeta. Su esquema 1 incluye el nombre del CSV, versiones de SINCO y Unity, puerto al inicio, duración monotónica observada, tramas aceptadas por slot y MAC, descartes del Player, filas publicadas y recortadas y motivo de corte. La ventana de diagnóstico llega hasta la detención, incluso si el CSV termina antes por recorte. Un reintento reutiliza esa misma observación. Si solo falla el JSON, el CSV sigue disponible para Comparación y Captura muestra un aviso. El formato, las columnas y la correspondencia con el lector están versionados en el [contrato de sesión y análisis](contrato-sesion.md).

`ContinuidadToma` decide si continúa o corta con motivo e instante. Una pausa de al menos 250 ms en tiempo real (`double`) tiene prioridad: se usa la última lectura aceptada más antigua sin consultar nuevas lecturas. Fuera de pausa, `TryLeerSensor` decide la vigencia con `Time.time` (`float`, edad estrictamente menor de 250 ms). Una brecha de al menos 250 ms entre lecturas da motivo de falta de señal aun si también se pierde orientación. El corte es la última lectura aceptada más antigua entre los sensores perdidos; en empate se informa el primero en el orden de la toma. El grabador conserva las filas de instante menor o igual al corte.

Si el guardado falla, **Reintentar CSV** vuelve a usar los datos de esa toma. **Descartar CSV** libera los datos y permite volver a grabar o reiniciar; si se capturaron fotogramas, se codifican con un ID de vídeo independiente. **Comparar esta sesión** se ofrece cuando el CSV con ángulos está disponible y el vídeo ha finalizado. Si retiras el CSV de su carpeta, Captura oculta el botón hasta que el archivo vuelva a su ruta. Si intentas cerrar SINCO mientras escribe, puedes volver a cerrarlo cuando termine el intento.

### Historial local (H-064)

`HistorialSesiones` mantiene `Registros_MoCap/Historial/historial_v1.json` (`Version: 1`, `Sesiones`) y una ficha `<nombre.csv>.v1.json` por sesión. El identificador es el nombre completo del CSV en la raíz de registros, incluido el sufijo de colisión. No se guardan rutas absolutas ni se consultan subcarpetas para importar sesiones. Cada JSON se escribe en un temporal del mismo directorio y se publica con `File.Move` si es nuevo o `File.Replace` si ya existe. La ficha se publica primero; no hay una transacción entre archivos. Una revisión por sesión permite elegir la copia más nueva tras una escritura parcial. En Windows, la lectura comparte `Delete` para admitir la sustitución y las publicaciones reintentan dos veces un fallo de E/S si sigue disponible el temporal.

Una cola de tareas del proceso ordena las lecturas y escrituras. El bloqueo solo protege la admisión. Comparación encola al aceptar un resultado y muestra Resultados sin esperar al disco; una consulta posterior queda detrás de esa escritura, aunque se cambie de escena. La tarea de guardado de Captura espera su propia ficha. Al cierre normal, `Application.quitting` espera la cola pendiente. Una terminación forzada puede interrumpir el trabajo.

Al iniciar la toma se fija el perfil aplicado (nombre del asset y nombre visible, vacíos en manual). Tras publicar el CSV, el grabador registra la sesión aunque falle el diagnóstico. La fecha local procede del nombre `yyyy-MM-dd_HH-mm-ss[-fff]`; sin fecha reconocible se muestra el nombre. Se lee `SinCargaExterna` y se calcula la duración como último menos primer `Tiempo(s)` si el intervalo es positivo, finito y sin retrocesos. La ausencia de marca no acredita que hubiera peso. Tamaño y fecha de modificación permiten reutilizar esos datos mientras el CSV no cambie.

Si falta el reloj en un CSV angular legado, la duración queda sin dato y se conserva la marca si todas las filas la confirman. Si cambia el tamaño o la fecha de modificación, se vuelve a leer el archivo. Ante un CSV ausente o ilegible se conserva la ficha con aviso. Si el archivo cambiado se puede leer, se trata como otra sesión **Sin perfil**, sin las métricas anteriores; incluso tocar solo la fecha puede provocar este reinicio. El control no detecta sustituciones que conserven tamaño y fecha. `TrabajoComparacion` guarda ambos valores antes del análisis para no aplicar el resultado si cambian mientras se analiza o se espera en la cola.

**Cuándo Historial acepta una sustitución.** El lector separa campos por coma y omite líneas en blanco fuera de campos entrecomillados, también antes de la cabecera. Admite cabeceras y valores entre comillas dobles, `""` como comilla escapada, comas y saltos de línea dentro de esos campos. Exige al menos una muestra. Rechaza comillas mal formadas, caracteres NUL, filas con más campos que la cabecera y nombres repetidos de ángulos del catálogo, `Tiempo(s)` o `SinCargaExterna` tras quitar las comillas. Compara nombres exactos. En caso de rechazo muestra **CSV ilegible** y conserva la ficha previa, incluso al reconstruir sin índice.

- **CSV angular:** una misma columna del catálogo debe contener números finitos en todas las muestras. Valen signos, punto decimal y exponentes, sin limitar a 0–180°. Una celda ausente, booleana, no numérica o no finita descarta esa columna. Sin una serie completa no hay sustitución. Puede haber filas cortas, otras series incompletas o campos auxiliares repetidos, omitidos o no numéricos. No se exigen Euler ni reloj. La carga solo se confirma con `1` en todas las filas. Este filtro no certifica un par: [DTW valida todas las series que use](contrato-sesion.md#requisitos-del-par-para-dtw-y-csv-legados).
- **Sin ángulos del catálogo:** para identificar una toma de telemetría no basta un reloj o una cabecera desconocida. Se exige tiempo finito sin retrocesos y al menos una serie Euler completa y finita con sufijo del escritor (`_EulerX(deg)`, `_EulerY(deg)` o `_EulerZ(deg)`), sin nombres Euler duplicados.

Tras aceptar el resultado en Comparación se reemplazan la similitud y la cobertura de la sesión evaluada local. Las repeticiones completas y las medias en grados solo se sustituyen si la definición de ciclos procede del mismo identificador de perfil que la captura. Una comparación manual, sin definición o con otro perfil conserva esas métricas; nunca asigna el perfil del menú a una sesión legada. Se excluyen demo, rutas externas, errores, cancelaciones y resultados descartados. `MovimientoSesion` entrega el resumen solo si valida el bloque completo de H-063. Por cada serie se promedian las amplitudes y por cada par las diferencias bilaterales medias, con igual peso por ciclo disponible y recuento de ciclos por clave. Cero y dato ausente son distintos. El último análisis puede usar otra referencia; no se infiere una mejora técnica.

Al abrir Historial, una tarea de fondo reúne índice, fichas válidas y CSV locales. Las fichas permiten recuperar perfil y métricas aunque falte el índice. Si se pierden ambas copias quedan solo los datos deducibles del CSV. Las sesiones sin perfil comparten el grupo **Sin perfil**. Si se retira un CSV, la ficha sigue visible con aviso; un archivo ilegible no impide consultar los demás. La lectura no modifica grabaciones, diagnósticos ni gráficas. No hay red ni preferencias nuevas. El filtro de Historial es independiente del de Inicio.

## Calibración

La escena de Captura selecciona el [montaje fijo](presets.md#montaje-físico-estándar) antes de resolver las asignaciones. Cada vínculo del avatar usa el mapa del segmento en el `SensorConfig` original, aunque la copia de ejecución tenga un mapa manual o del perfil distinto. Con tramas crudas, `Conexion` conserva la orientación del filtro 6-DoF en ejes del sensor. El avatar toma como referencia la primera orientación válida de la sesión, calcula el giro relativo y le aplica el mapa del segmento. Si recibe el cuaternión directamente, usa ese cuaternión antes del remapeo de telemetría.

**Centrar postura (C)** toma de nuevo la referencia de los segmentos con orientación válida para la pose de pie, brazos abajo y palmas hacia los muslos. Sin señal válida, cada segmento conserva la rotación neutra relativa a su padre; por ejemplo, el antebrazo y la mano acompañan al brazo. Para centrar con tramas crudas se requiere además una ventana de quietud. La referencia de sesión se pierde al reinicializar la orientación o cerrar Captura. El camino fijo no lee ni escribe las referencias antiguas por **slot + hueso + MAC**. En los bancos que usan el controlador sin seleccionar montaje fijo sigue disponible el [montaje persistente H-005 en T](unity-roadmap.md#h-005--calibración-de-montaje-persistente-por-slot). En 6-DoF la gravedad aporta inclinación: centrar no fija el rumbo absoluto ni elimina la deriva.

Ambos modos requieren al menos **0,65 s** de muestras continuas (intervalo máximo y antigüedad de la última muestra: **0,15 s**), magnitud de gravedad dentro de **±8 %** y alineación con la gravedad del filtro de aproximadamente **3°** o menos. Captura fija admite hasta **6 °/s de pico**, **0,75 °/s de media vectorial**, **3 °/s RMS** y **2°** de cambio de dirección de la gravedad respecto a la primera muestra de la ventana. H-005 conserva los límites de **3 °/s**, **0,35 °/s**, **1,25 °/s** y aproximadamente **1,1°**, respectivamente. El control de sensibilidad no cambia estas condiciones.

**Ajustar ejes** conserva sus preferencias manuales y de perfil. En Captura fija, el mapa editable de telemetría se usa solo si asigna una vez cada componente (`x`, `y`, `z`, `w`), con cualquier signo. Si un componente falta, se repite o es inválido, **Detalles del sensor** y los Euler del CSV usan el mapa predeterminado en toda la secuencia, sin corregir las preferencias guardadas. Solo se puede guardar una edición fuera de la toma. La última lectura se remapea al guardar, de modo que la siguiente toma arranca con la misma base que sus muestras nuevas.

La sensibilidad parte de 50 %. En montaje fijo regula la velocidad de interpolación incluso para giros pequeños y al volver al reposo; 100 % aplica el objetivo directamente. No cambia el mapa ni la orientación de destino. El filtro crudo de la pose conserva el giro relativo sin aplicar las zonas muertas de telemetría. El control sigue ajustando las zonas muertas de telemetría como antes. Las columnas angulares que miden el avatar siguen su pose.

Para **Brazo Derecho**, los campos `mapaFijoX/Y/Z` del catálogo separan el mapa de la pose de los `mapX/Y/Z` que sirven de valores iniciales para la telemetría. Según el [montaje propuesto](presets.md#montaje-físico-estándar), la parte vectorial del giro relativo pasa de `(xs, ys, zs)` a `(-zs, -ys, -xs)` y conserva `w`. Los demás segmentos mantienen su mapa fijo anterior.

El [protocolo de precisión angular](protocolo-precision-angular.md) define una prueba independiente del codo izquierdo frente a un encoder; la verificación visual y los resultados DTW no sustituyen esa medición.

## Añadir un perfil

1. Duplica un asset de `Assets/Resources/PerfilesEjercicio/` o usa **Create → MoCap → Perfil de ejercicio** en esa carpeta. Conserva un nombre de archivo único y estable: identifica la selección y los ajustes. Puedes cambiar el **Nombre** visible y la **Familia**.
2. Selecciona seis slots distintos de `ConfiguracionSensores`, con sus nombres exactos, huesos y MAC sin duplicados (por inventario o explícitas). Los ejes del perfil se usan para la telemetría. El avatar usa el catálogo compartido; los mapas predeterminados `x, z, -y` no constituyen una calibración.
3. Define vista, distancia y altura de la cámara; habilita **Admite Sin Carga Externa** si es útil ensayar el mismo gesto sin peso añadido. Asigna un CSV de referencia sin datos personales y marca **Referencia Sintética** si es un ejemplo. Identifica las articulaciones a destacar por sus encabezados exactos.
4. Comprueba el menú y prueba la comparación. El menú omite un perfil si falla la resolución de slots o el CSV no tiene filas de datos; consulta `[MoCap Perfil]` en la consola. La comprobación de columnas y ángulos finitos ocurre al comparar. Solo se destacan articulaciones presentes en ambos CSV.

El perfil permite combinar los slots que ya existen, elegir sus asignaciones y mapas iniciales, elegir una de las cuatro vistas de cámara con su distancia y altura, y proporcionar una referencia. El asset va directamente bajo `Resources/PerfilesEjercicio/`: el nombre de archivo sin extensión es el identificador utilizado para recuperar la selección y sus ajustes. Renombrarlo cambia la clave; los valores guardados conservan precedencia sobre los valores iniciales del asset mientras se mantenga su identificador. El modo manual usa sus propias claves. **Sin carga externa** se ofrece si el perfil lo habilita, se conserva al navegar con ese perfil y se reinicia si se cambia de perfil o se vuelve a abrir la aplicación.

Un asset no puede variar el número de seis slots, añadir un slot o hueso fuera de la configuración existente, ni definir nuevas fórmulas de ángulo o columnas de análisis. Captura decide qué ángulos puede escribir según sus segmentos con señal; DTW usa las columnas admitidas comunes a ambos CSV. Comprueba que el montaje y la toma puedan producir las series de la referencia. El [ensayo H-045](verification.md#variante-de-ejercicio-por-datos-h-045) muestra cómo validar la extensión con datos sintéticos antes de incorporarla al catálogo.

## Referencias de trabajo

- [Contrato de sesión y análisis — versión 1](contrato-sesion.md): cabeceras CSV, columnas angulares, `SinCargaExterna`, diagnóstico, JSON del analizador y compatibilidad con CSV legados.
- [Plan incremental de calidad y arquitectura](plan-calidad-arquitectura.md): prioridades ISO/IEC 25010, secuencia de cambios y criterios para proteger el flujo de captura y comparación.
- [Evaluación arquitectónica y prioridades deportivas](evaluacion-arquitectura.md): mapa de módulos, deuda técnica priorizada, funcionalidades H-061–H-067 y secuencia recomendada sobre la revisión `a21712d`.
- [Verificación y evidencia](verification.md): comprobaciones estáticas, banco aislado, suite DTW y criterios de cierre.
- [Traslado en Windows](traslado-unity.md): recursos de la copia USB y protocolo pendiente del sensor #4.
- [Manuales y archivos históricos](manuales/README.md): contexto de las entregas anteriores y enlaces a las guías vigentes.
- [Convenciones](conventions.md) y [arnés](harness.md): flujo de contribución.
