# H-022 — Estudio de movimiento: Preparación y Captura

## Entrega

- **Preparación:** el ejercicio y la condición de carga encabezan la vista. El campo del receptor queda visible encima de la lista editable de segmentos. La lista mantiene las seis filas del perfil y permite recorrer las trece del modo manual, con barra y desplazamiento al enfocar. **Inicio**, **Ajustar ejes** y **Guardar e iniciar** quedan fuera del área desplazable.
- **Captura:** la vista 3D conserva la cámara de escena a pantalla completa. Los controles de vista y sensibilidad quedan a un lado; la otra columna reúne señal, telemetría por sensor, **Grabar / Detener** en el mismo botón, el estado del CSV y **Comparar esta sesión**. En ultrapanorámico las columnas se acercan al centro con un ancho máximo de 1040 unidades lógicas. La señal indica `Sin señal`, `Señal parcial` o `En línea` con el recuento de asignaciones según las lecturas recientes de la conexión. Los avisos de grabación, guardado y vídeo conservan los estados del grabador. Se reutiliza la comprobación de existencia del CSV y la entrega de la ruta y el perfil a Comparación.
- **Ejes:** el mapa global se distingue del mapa por segmento. El ajuste conserva las ediciones de MAC aún sin confirmar y vuelve al panel de procedencia, con foco en **Ajustar ejes**. Los ejes y el reinicio de Captura se bloquean durante la grabación o el cierre del vídeo.

`EscenaCapturaMoCap.unity` enlaza la presentación local `VistaCapturaMoCap.cs` y reutiliza Barlow Semi Condensed e IBM Plex Sans de Comparación. `FocoCapturaMoCap.cs` dibuja un contorno cian y desplaza las filas enfocadas. `Controlador_paneles.cs`, `GestorConfiguracionInicial.cs`, `FilaConfiguracionSensor.cs`, `GestorUI_MoCap.cs` y `Mostrar_dato.cs` conectan la presentación a los controles y datos existentes. `GrabadorDatosCSV.cs` comparte el criterio existente de MAC asignada con el indicador de señal. `ControladorSensibilidadUI.cs` acorta la etiqueta del deslizador. El botón F11 de los tres paneles usa el controlador de ventana vigente; el botón flotante se suprime en esta escena porque tapaba la lista de ejes y la acción de comparar.

La primera revisión visual mostró un avatar de perfil de unos 93 px de alto en la ventana de 480 px, por debajo del centro. La escena usa ahora un campo visual de 38° y `ControladorVistaCamara.cs` aplica una corrección vertical propia de la escena de −1,9 unidades. Se mantienen vista inicial, distancia y altura configuradas por perfil. Las flechas quedan disponibles para el control con foco; las cuatro acciones de vista llaman a los métodos de cámara existentes. El Canvas sigue siendo Overlay y el grabador de vídeo conserva su cámara y su ruta de render.

## Verificación

- `.\init.ps1 -RequireUnity` pasó al inicio y al cierre, con las dos suites de PowerShell y el preflight estático. La aplicación instalada, Arduino CLI y los puertos COM3/COM6 figuran como advertencias. Evidencia final: `H009-d115f886\cierre-init-H022.log`.
- `.\tests\run_perfil_ejercicio.ps1 -PythonPath "$env:LOCALAPPDATA\Temp\opencode\H006-c3e644ed\python"` (timeout 900 s): la copia nueva `%LOCALAPPDATA%\Temp\opencode\H009-7ee9e927` importó y compiló en Unity 6000.5.8f1 (`importar.log:1712`). Pasaron `perfiles.log:3646` y `reinicio.log:909`. El banco cubrió los seis segmentos de perfil y trece manuales, escritura y restauración de MAC/ejes, grabación con telemetría asignada, intento sin señal, señal parcial, detención por pérdida de señal con tramo válido, intento sin muestras, fallo de guardado y espera del vídeo. Verificó que un fallo no habilita un CSV anterior y que **Comparar esta sesión** entrega el CSV exacto y la referencia del perfil que grabó aun si cambia la selección global (`perfiles.log:2473,2486,2596`). Este banco terminó antes del último ajuste tipográfico de las lecturas; ese ajuste se probó en el mismo recorrido Overlay sin repetir la importación.
- `tests/VerificarVistaCaptura.cs` amplía el banco. La opción `-VerificarOverlayCaptura` usa `tests/Invoke-UnityDesktop.ps1` para seleccionar un tamaño fijo de Game View en un escritorio aislado. En `%LOCALAPPDATA%\Temp\opencode\H009-d115f886`, `repetir-H022.ps1` reutilizó la copia para las mismas fases. En cada tamaño se verificaron `Screen`, `Canvas.pixelRect` y los límites del Overlay, los raycasts sobre controles, el contorno de foco, la última MAC accesible con flechas y rueda en manual, ejes globales, guardado y regreso conservando la MAC pendiente. Se ejercitaron **Guardar e iniciar**, **Grabar / Detener** con posición fija, **Comparar esta sesión**, **Reiniciar** y la acción de ventana F11 con su preferencia. Se midió el encuadre del avatar de perfil y manual y se comprobó que no solapa las columnas. Por separado, el banco base proyecta la geometría de anclajes. Los raycasts y `move`/`submit`/`cancel` usaron el `EventSystem` real; no se inyectaron teclas físicas.

| Game View efectivo | Altura proyectada de huesos, con margen (perfil / manual) | Pasada final |
|---|---:|---|
| 640 × 480 | 143 / 142 px | `h022-640x480-20261207-193413.log:655,880,1254,1355` |
| 1536 × 864 | 244 / 242 px | `h022-1536x864-20261207-193528.log:660,886,1260,1361` |
| 3840 × 1080 | 301 / 299 px | `h022-3840x1080-20261207-193528.log:661,887,1261,1362` |

El banco realiza el guardado de CSV y el enlace a Comparación, con telemetría sintética y el puerto físico deshabilitado en la copia. Para vídeo se simuló el proceso de espera y se renderizó un fotograma de la cámara a 1280 × 720, como en el grabador. El fotograma contiene el avatar y ninguna interfaz Overlay; no se codificó MP4 ni se verificó hardware.

### Capturas y correcciones verificadas antes de añadir los atajos

El directorio `H009-d115f886\H022-PNG-antes-de-atajos` conserva las capturas de esa entrega, hechas mediante `ScreenCapture.CaptureScreenshot`: `preparacion-*`, `manual-*`, `captura-*`, `guardada-*` y `ejes-*`, a resolución nativa. `fotograma-*` corresponde al render aislado de la cámara a textura, con dimensión 1280 × 720.

- `H022-PNG-previo` y `H022-PNG-encuadre` conservan pasadas anteriores. En `H022-PNG-encuadre` se ven el botón F11 sobre contenido, campos sin glifos y las etiquetas de vista y sensibilidad truncadas. Era la disposición de esa revisión en el Game View. El ajuste separó el texto del puerto de su estado, reservó el alto tipográfico de campos y desplegables, ubicó F11 en cada panel, y mostró **Izquierda** y **Sensibilidad: 50%** completas. Los PNG a 640 × 480 muestran `COM3`, las seis MAC, el mapa global y los valores X/Y/Z, con F11 fuera de esos controles.
- `H022-PNG-antes-de-telemetria` conserva la pasada en que se veía la elipsis al final de la tarjeta de lectura. El ajuste dio a los cuaterniones y la temperatura altura y espaciado propios. En los tres `guardada-*` se ven los cuatro valores y `Temp. 25.0 °C`. Las tres pasadas de la tabla incluyen esa aserción de glifos visibles.
- Las pruebas intermedias detectaron una excepción al buscar el botón de grabación en un panel inactivo y un error de compilación del comparador de colores de la prueba; ambos corregidos. Unity también registró su excepción de indexación de `SearchDatabase` al arrancar, sin impedir las pasadas aprobadas.
- `H009-d115f886\snapshot-H022.sha256` registra las huellas de los 15 archivos de escena, scripts y pruebas de esa versión. `H009-d115f886\png-H022.csv` inventaría dimensiones y SHA-256 de sus 18 PNG. `git diff --check` pasó en los archivos de H-022, y el análisis sintáctico de PowerShell pasó para el lanzador.

### Limpieza

Después de cerrar todos los Unity de las copias de H-022, eliminé exclusivamente `Proyecto MoCap\Library` en `H009-d115f886`, `H009-752c682b` y `H009-7ee9e927`, bajo `%LOCALAPPDATA%\Temp\opencode`. Cada `limpieza-H022.log` confirma cero procesos de su copia, ausencia de su `Library` y presencia de `Tesis Unity\Library` en el workspace. Se conservaron los PNG de todas las pasadas, los CSV de `Registros_MoCap` y sus archivos anteriores, logs y scripts.

## Ajuste tras la revisión: atajos de vista

**1 Frente**, **2 Atrás**, **3 Izquierda** y **4 Derecha** aparecen en los botones de vista y funcionan desde el teclado en Captura, aunque **Grabar** tenga el foco. Los números llaman a los mismos cuatro métodos que los botones y no seleccionan ningún control. Con un control enfocado, las flechas se quedan en la navegación de la interfaz; sin selección, conservan el cambio de vista directo. La guía antigua conserva sus flechas. En Preparación y Ejes, la escena no lee atajos de cámara. F11 y el bloqueo de controles durante el cierre del vídeo conservan su comportamiento revisado.

El recorrido Overlay añade un teclado sintético mediante `InputSystem.QueueStateEvent`, encola y observa el estado durante la actualización `Dynamic` del Player y mide la orientación del `Transform` real de la cámara. Recorre 1–4 con el foco en **Grabar**, comprueba que Abajo con foco navega sin girar la cámara y que Izquierda sin selección gira sin tomar el foco. También comprueba que MAC y puerto siguen en edición y que en Ejes no gira la cámara con el foco libre.

El escritorio aislado queda inactivo. Para esta prueba se usa una copia en memoria de `InputSettings` que enruta el dispositivo al Game View. Los intentos que observaban el estado desde el ciclo del Editor no confirmaron la entrada; los eventos se trasladaron al ciclo `Dynamic`. La primera apertura agotó los 180 s al rehacer `Library`; se conservó su log y se reutilizó esa misma copia con un plazo de apertura mayor.

Pasaron los atajos y el recorrido Overlay completo en los tres tamaños efectivos de Game View, reutilizando `H009-d115f886` con `repetir-H022.ps1`:

| Game View | Log: dimensiones, entrada de teclado, recorrido completo |
|---|---|
| 640 × 480 | `h022-640x480-20261207-200213.log:644,880,1373` |
| 1536 × 864 | `h022-1536x864-20261207-200213.log:662,898,1391` |
| 3840 × 1080 | `h022-3840x1080-20261207-200213.log:659,896,1388` |

`H022-PNG\captura-640x480.png` muestra las cuatro teclas en cian y los nombres completos; `png-atajos-H022.csv` registra los 18 PNG de esta pasada y `snapshot-atajos-H022.sha256` confirma que la escena, scripts y prueba del ajuste coinciden con el workspace. `.\init.ps1 -RequireUnity` pasó al inicio y al cierre (`cierre-init-atajos-H022.log`), al igual que `git diff --check` para el ajuste. Se conservaron los logs, PNG y CSV. Tras comprobar cero procesos Unity de esta copia, se eliminó únicamente su `Proyecto MoCap\Library`; la activa sigue presente (`limpieza-atajos-H022.log`).
