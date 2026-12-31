# Verificación

## Obligatoria al iniciar y al cerrar

Ejecuta los comandos de PowerShell de esta guía desde la raíz del repositorio.

```powershell
.\init.ps1
```

Debe terminar con `[OK] Entorno listo` y código de salida 0.

`init.ps1` comprueba:

- PowerShell 5.1+.
- Archivos base del arnés.
- `feature_list.json` bien formado, IDs únicos `H-###` (tres dígitos ASCII), estados válidos, causa textual no blanca en `blocked_by` para `blocked`, criterios de aceptación no vacíos y máximo una feature `in_progress`.
- `presets/presets_ejes.json` con 13 slots y ejercicios de 6 slots.
- `tests/run_all.ps1` ejecuta las pruebas de backlog (incluidos casos inválidos en memoria), presets, verificación estática de Unity y preparación del avatar.
- Presencia de `Tesis.exe`, `arduino-cli`, COM3 y COM6 (solo advertencias).

## CI y evidencia por área

[GitHub Actions](../.github/workflows/ci.yml) ejecuta dos jobs en cada `push` y `pull_request`. Antes de fusionar, comprueba ambos sobre la última versión de la PR. Ninguno requiere Editor, avatar ni sensores.

**`harness` (Windows).** Ejecuta la base y después compila los módulos puros `ContinuidadToma.cs`, `ContratoSesion.cs`, `TomaCsv.cs` y `ReglasPerfilEjercicio.cs` y el lector de resultados (`ResultadoComparacion.cs`, `RepeticionesSesion.cs` y `MovimientoSesion.cs`). Reproduce el segundo paso con el SDK .NET 10 o 11 (CI instala 10; el proyecto usa la versión mayor del SDK activo). `init.ps1` no instala ni requiere este SDK. El ejecutable sin argumentos prueba continuidad, contrato, esquema y ángulos, cabecera, `TomaCsv`, reglas de perfiles y lectura del JSON de Comparación, incluidos auxiliares legados y extensiones inválidas; con `--emitir <carpeta>` escribe `contrato.json` y CSV sintéticos para la prueba Python.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1
$salida = Join-Path $env:TEMP ([guid]::NewGuid())
try {
    dotnet run --project tests/ContinuidadToma.csproj --artifacts-path $salida
    if ($LASTEXITCODE) { throw 'Fallo de continuidad' }
} finally {
    if (Test-Path $salida) { Remove-Item -LiteralPath $salida -Recurse -Force }
}
```

**`analizador` (Linux).** Comprueba la [navegación de la wiki](#navegación-de-la-wiki), las referencias de perfiles, la suite de CSV, DTW, gráficas e informes y el [contrato de sesión](contrato-sesion.md). Instala el SDK .NET 10 para emitir el contrato C#. Para repetirlo en un entorno virtual limpio de Python 3.13:

```powershell
python -B tests/verificar_wiki.py
python -m pip install pip==25.3
python -m pip install --build-constraint tests/requirements-analizador.txt -r tests/requirements-analizador.txt PyYAML==6.0.2
$env:MPLBACKEND = 'Agg'
python -B tests/verificar_referencias.py
python -B tests/verificar_analizador.py
python -B tests/verificar_contrato.py
```

El control estático lee los `.asset` de `Resources/PerfilesEjercicio`, resuelve `referenciaCsv` por GUID de `.csv.meta` en `Assets` y exige muestras y columnas destacadas exactas. Admite `Cadera(deg)` calculable con **ambos** lados según H-010. También prueba la variante H-045 y errores en datos temporales. La suite de fuente de `verificar_analizador.py` ejecuta `verificar_repeticiones.py` para comprobar límites de fase, tempo, parciales y cobertura con CSV sintéticos; ambas comprobaciones de perfiles leen los assets con PyYAML. La suite de CLI prueba las mismas entradas con y sin la extensión y exige similitudes idénticas. `verificar_contrato.py` ejecuta `dotnet run` con artefactos y archivos en un temporal aislado, compara constantes y CSV emitidos con el lector Python, prueba CSV legados y casos negativos, y ejecuta `comparar_sesiones.py`; no toca datos de usuario ni deja temporales.

La importación del proyecto real, el auxiliar empaquetado y las pruebas físicas se verifican aparte según el cambio:

| Área cambiada | Evidencia adicional para el cierre |
|---|---|
| Arnés o presets | Prueba del comportamiento que cambió. Si se modifica una validación, comprobar también que un caso inválido falle. |
| Escenas, scripts o perfiles de Unity | `.\init.ps1 -RequireUnity`, banco de perfiles en una copia aislada y resultado del recorrido afectado en el Editor. |
| Comparación DTW o compatibilidad de CSV | `python .\tests\verificar_analizador.py` y `python -B tests/verificar_contrato.py`. Si se entrega un auxiliar actualizado, repetir con `--ejecutable`. |
| Firmware, enlace serial o montaje físico | Compilación para la placa afectada y mediciones del banco aplicable: puerto, nodos, muestras, descartes o ángulos, según los criterios de la tarea. |
| Distribuible de Windows | Build en copia limpia y [prueba del ejecutable e instalador](#distribuible-de-windows). |

En el informe de revisión, asocia cada criterio de aceptación a un comando u observación y su resultado. Indica qué quedó sin verificar y por qué. Cuando la prueba use telemetría sintética, deja explícito qué parte del recorrido se ejercitó. Para citar CI como evidencia, enlaza una ejecución del mismo commit.

### Navegación de la wiki

Ejecuta `python -B tests/verificar_wiki.py` desde la raíz. Solo usa la biblioteca estándar. Recorre los `.md` de `docs/wiki/`, comprueba los destinos relativos dentro del repositorio y exige un enlace directo desde `index.md` a cada otra página. Una wiki temporal prueba rutas codificadas, anclas locales y externas a la wiki, destinos ausentes o fuera del árbol, anclas rotas y páginas sin entrada.

El control reconoce enlaces Markdown en línea `[texto](ruta#ancla)` y títulos simples con `#` a `######`, incluidas tildes y repeticiones. No consulta URL externas ni interpreta todo Markdown (referencias indirectas, HTML o títulos complejos). La [revisión de fuentes](wiki/AGENTS.md#revisar) comprueba esos formatos, vigencia, cifras y alcance de las conclusiones.

## Todos los tests

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run_all.ps1
```

## Tests del gestor de presets

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\test_presets.ps1
```

Cubre:

- Estructura del JSON.
- Ejercicios de 6 slots, sin duplicados y con slots existentes.
- Mapas válidos.
- Resolución de nombres sin distinguir mayúsculas.
- Dry-run de aplicación.
- Round-trip de registro temporal.
- Captura de calibración.
- Aplicación a un registro temporal.

## Dry-run manual

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\aplicar_preset_ejes.ps1 `
  -Ejercicio "Press banca plano" -DryRun
```

No escribe en el registro. Si quieres aplicar de verdad, cierra `Tesis` y quita `-DryRun`.

## Hardware

1. `macs_esp01.ps1 -Modo Receptor -Segundos 30` debe detectar los 6 nodos (o los que estén encendidos).
2. `macs_esp01.ps1 -Modo Auditoria` compara la captura con cada módulo leído en el flasher.
3. Monitor Serie de Arduino a 1.000.000: deben salir líneas `{MAC,...}`.
4. `Tesis MoCap`: COM3, MACs correctas, `SENSOR FUERA DE LÍNEA` desaparece.
5. `Player.log` no debe mostrar `Conectado ... COM4/COM5/COM6`.

Para verificar descartes en H-007, captura 32 s de COM3 a 1.000.000 baudios con los seis nodos transmitiendo. Comprueba que las seis MAC esperadas aparecen en las tramas y que `rx` avanza en los informes `[STATS]` de cada nodo. Registra los contadores globales de descartes por tamaño y por cola llena: ambos deben indicar cero durante la prueba. Si el firmware no muestra un contador, su ausencia no demuestra que esté en cero.

## Unity

Para tareas del proyecto Unity, al iniciar y al cerrar:

```powershell
.\init.ps1 -RequireUnity
```

Verifica los archivos de proyecto, la versión exacta del editor de `ProjectVersion.txt`, la lista de escenas habilitadas y las referencias externas por GUID de escenas y prefabs. Usa `-UnityEditorPath` con la ruta completa a `Unity.exe` si el editor correcto no está bajo la ruta predeterminada de Unity Hub. Las dependencias deben estar presentes localmente para resolver sus GUID; en una copia recién clonada, Unity todavía tiene que descargar los paquetes del manifiesto.

Para verificar cambios en el Editor, sigue el [arranque desde una copia limpia](architecture.md#arranque-desde-una-copia-limpia). La comprobación estática no inicia el Editor ni acredita una compilación; si falta un recurso externo o la licencia, registra el bloqueo.

Para probar la preparación del avatar sin Unity ni descargar el modelo real, ejecuta `.\tests\test_preparar_desarrollo.ps1` con `tar.exe` de Windows. Prueba el recurso faltante, hash y metadatos incompatibles, colisiones, completado de pares, repetición y lectura selectiva del `.unitypackage` en una copia temporal.

Para probar el catálogo sin sensores, instala las [dependencias del analizador](../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md#preparar-el-analizador) en el `python.exe` accesible en `PATH` y ejecuta:

```powershell
.\tests\run_perfil_ejercicio.ps1
```

El banco crea una copia de Unity con PlayerPrefs independientes. El simulador registra la enumeración y la E/S de prueba antes de cargar escenas. Usa `Conexion.cs` tal como se copia: el hilo, la reconstrucción de líneas, el parser y la publicación de muestras son los de la aplicación. La codificación de vídeo se desactiva en la copia. El recorrido cubre navegación, ampliación por asset, persistencia, montaje fijo, captura CSV, comparación y copia de auxiliares sin generar un build. También comprueba que el catálogo rechace una referencia nula o con solo cabecera. Conserva los logs `importar.log`, `telemetria.log`, `perfiles.log` y `reinicio.log` de la carpeta temporal que anuncia el comando. `-UnityEditorPath` admite un Editor instalado en otra ruta y `-PythonPath` permite aportar un directorio adicional de módulos Python (no la ruta a `python.exe`).

Para H-067, `.\tests\run_perfil_ejercicio.ps1 -VerificarPreferencias` usa dos procesos de Editor por lotes en un proyecto temporal con el adaptador real y sus dependencias de código, sin importar escenas ni el avatar. Siembra datos legados con los nombres y tipos originales, comprueba defaults, escritura y borrado de overrides y vuelve a leerlos tras el reinicio. Busca `[H-067] PASS preferencias` y `[H-067] PASS reinicio`. El proceso de prueba rechaza la identidad de producción; el runner retira el proyecto temporal y su registro al cerrar. Complementa este banco con los tres overlays generales y los modos independientes de Historial y guía angular, que comprueban los controles reales de las escenas en 640 × 480, 1536 × 864 y 3840 × 1080.

`telemetria.log` registra las pruebas del decodificador en el Editor sin abrir escenas de la aplicación: JSON crudo y con cuaternión, CSV 5/7/10/11/12, prefijo `[OK]`, cultura invariante, giro legado en rad/s, timestamps `uint` (incluido cero) y rechazo de tramas inválidas. Para repetir perfiles, reinicio y Captura simulada sin probar el centrado opcional, ejecuta `.\tests\run_perfil_ejercicio.ps1 -OmitirMontaje -VerificarOverlayCaptura`. Se siguen comprobando el mapa fijo, el enlace y la persistencia de ajustes en la copia; no se precisa hardware.

`perfiles.log` exige `[H-078] PASS mapa fijo`. Repite la misma secuencia en manual y con perfil y verifica la igualdad de pose con mapas de telemetría distintos y una referencia histórica intacta. Cambiar solo el mapa del catálogo debe reorientar el segmento. El banco guarda una toma con un mapa de ejes repetidos y coteja los Euler del CSV antes, durante y después de los 180°. Verifica que guardar un mapa válido actualiza la última lectura, que **Ajustar ejes** no abre durante la toma y que la pose a 1 % sigue interpolándose al entrar en reposo.

`perfiles.log` exige también `[H-079] PASS brazo derecho`. Carga el avatar original y asigna un solo módulo por número, primero el 2 y luego el 5. Inyecta rotaciones sintéticas con gravedad coherente en cada muestra y coteja elevación lateral, frontal, giro axial y retorno con la orientación del hombro, el codo y la palma del avatar. Comprueba la pose local de los segmentos sin señal, los giros de 0,8 °/s con sensibilidad a 1 %, 50 % y 100 %, y el centrado repetido por botón y C sin modificar mapas ni asignaciones. Este banco comprueba la geometría y el software; el [ensayo T09](plan-captura-simple.md#h-079-guardar-la-primera-toma-del-brazo-derecho) valida el montaje real.

En cada `captura-*.log`, los dos `PASS` de H-034 verifican el cambio del único segmento faltante y el vencimiento de la señal con el puerto abierto, y la actualización de las asignaciones al regresar de Ejes. `-OmitirMontaje` también omite el caso de pérdida de orientación del segmento con señal reciente.

`continuidad-toma.log` registra `VerificarContinuidadToma.Ejecutar`, que se ejecuta sin escena antes de perfiles. Comprueba vigencia, demora inicial, pérdida selectiva, cierre sin recuperación y un corte dentro del mismo bloque de lectura, incluido el cruce del contador del receptor. En CI, `VerificarLogicaPura.Ejecutar` añade las pruebas puras de contrato, esquema y ángulos, cabecera, `TomaCsv` y `ReglasPerfilEjercicio`, sin Editor, avatar ni hardware.

Para H-080, ejecuta `.\tests\run_perfil_ejercicio.ps1 -VerificarContinuidad` con las dependencias del analizador instaladas (o indica `-PythonPath`). En `continuidad.log`, busca `[H-080] PASS` para 1, 3 y 6 módulos, límites de toma, arranque tardío, reintento y Resultados. El banco entra a Captura desde el menú y conserva tomas de la ruta normal de serie en `Registros_MoCap/H080`. Comprueba la primera trama pendiente al detener, un módulo que se incorpora tarde, un corte durante la pausa del hilo principal, saturación de pose y reintento del mismo puerto tras un fallo de transporte. Coteja avisos, líneas originales durante cambios de sensibilidad, huecos y celdas ausentes. Inyecta un fallo de publicación y una colisión de CSV con el TSV bloqueado; el reintento conserva los datos y el CSV ajeno no referencia el TSV de esa toma. `protocolo-comparacion.log` comprueba con un ejecutable de prueba la compatibilidad y el respaldo Python; no sustituye la prueba del analizador autónomo empaquetado. El runner conserva la salida y retira el proyecto y las preferencias aisladas. El banco simulado no acredita el ensayo físico de T10–T13.

`trabajo-comparacion.log` registra la prueba de orquestación DTW sin abrir Comparación. Invoca `TrabajoComparacion` con rutas y bytes de CSV, fuerza el respaldo con el analizador Python real y verifica el reporte, las similitudes y los errores por fila. Comprueba además que un nombre embebido inválido no alcanza un archivo preexistente y que cancelar durante un diagnóstico descarta el resultado y limpia el temporal. El mismo banco ejecuta esta prueba antes de cargar las escenas, también sin `-VerificarOverlayComparacion`.

Para H-029 el banco pausa y hace fallar el guardado después de cerrar el temporal. Verifica que Captura siga actualizándose sin exponer un CSV incompleto, que se recupere el mismo contenido al reintentar, que se respeten CSV y MP4 preexistentes y que el CSV publicado llegue a Comparación. Comprueba el ID entregado al grabador de vídeo sin generar un MP4.

Para [H-053](../progress/impl_H-053.md), `perfiles.log` exige seis marcadores de diagnóstico: toma nominal, pérdida selectiva, pausa/orientación, ausencia de CSV, fallo del diagnóstico y reintento con colisiones y traspaso exacto. Coteja las filas del CSV por separado de las tramas aceptadas y de los descartes observables del Player. La prueba usa transporte simulado y no mide pérdidas de radio, firmware, USB ni driver.

Para repetir la comprobación de foco, listas y navegación de Inicio a 640 × 480, 1536 × 864 y 3840 × 1080, añade `-VerificarOverlayInicio`. El banco comprueba las dimensiones efectivas del Game View en un escritorio Windows aislado y envía eventos del teclado de Unity. Al terminar las pruebas y cerrar los procesos de la copia, se puede eliminar su `Library` conservando logs y capturas.

Para H-046, `-VerificarOverlayInicio` exige también `[H-046] PASS Inicio y selección` en cada tamaño. Comprueba **Probar sin sensores** junto a **Comparar archivos**, la ayuda de carga, ambas procedencias y la sustitución o cancelación por fila. Después de la demo, **Comparar archivos** debe precargar la referencia del perfil vigente y dejar vacío el evaluado. En un Player Windows x64 aislado, repite desde modo manual y con otro perfil guardado: ejecuta el análisis con el auxiliar empaquetado, comprueba ambas etiquetas en Resultados y coteja las preferencias y los CSV de grabación antes y después.

Para repetir el recorrido de Preparación y Captura con telemetría sintética en el Game View efectivo de 640 × 480, 1536 × 864 y 3840 × 1080, añade `-VerificarOverlayCaptura`. Comprueba fallos de apertura y lectura simulados, reintento, cierre demorado entre escenas, validación de tramas y estados por fila; usa el hilo y el parser de la aplicación. También cubre ejes, foco, atajos, encuadre y entrega del CSV a Comparación. Cada tamaño exige `[H-023] PASS Connection` y `[H-022] PASS Overlay`. El banco simula la espera de vídeo y comprueba un fotograma de cámara; no codifica un MP4.

Cada tamaño exige también `[H-038] PASS Captura`: 0, 1, 5 y 6 sensores en línea; tramas de una MAC sin asignar; **Ver sensores sin señal** con la primera fila afectada fuera del área visible; foco y ediciones conservados. El banco comprueba la acción destacada al grabar, detener, reintentar el CSV y comparar, y coteja los bytes del tramo publicado con el temporal del primer intento y la ruta que recibe Comparación. Los PNG de Preparación y Captura quedan en `H022-PNG/`.

Para H-041, `presentacion-sensores.log` comprueba los textos de estado y el formato de los datos técnicos sin abrir una escena. Cada tamaño exige `[H-041] PASS tarjeta y detalle`: distingue una MAC sin tramas, una lectura vigente y una que venció; abre **Detalles del sensor** con Enter durante una toma; coteja MAC, cuaterniones y temperatura con la lectura; y verifica que **Cerrar** y Escape devuelvan el foco al origen. El log registra filas y brecha máxima del CSV alrededor de la interacción. Los PNG `detalle-sensor*` muestran la hoja, el aviso térmico y el regreso a la tarjeta.

Sin `-OmitirMontaje`, `-VerificarOverlayCaptura` exige también `[H-025] PASS Captura` en cada tamaño. Comprueba que **Centrar postura (C)** ajusta la sesión con señal sintética quieta, explica la falta de señal o de reposo y no deja una solicitud pendiente al salir. No se escribe una referencia de montaje. Desde ambos orígenes de **Ajustar ejes**, el banco comprueba la edición individual y global de la telemetría, el descarte, el guardado y el regreso al foco de origen. Conserva los PNG del resultado de centrado junto a los de Captura. Para comprobar el recorrido legado, ejecuta `.\tests\unity_h005.ps1 -Directorio <ruta-nueva-fuera-del-repositorio>` sin `-CsvReposo`: guarda y recupera una referencia en procesos distintos y verifica que siga rechazándose un cuaternión anulado por su mapa.

En esa misma ejecución, `Guardar.log` registra `[H-079] PASS quietud fija y legado`. Con el receptor desactivado, inyecta las mismas señales crudas en las dos políticas: Captura fija admite el sesgo de 0,487 °/s, la oscilación de 1,8 °/s RMS, un pico de 3,8 °/s y una variación de gravedad de 1,4°; H-005 los rechaza. Ambas rechazan el giro sostenido de 1 °/s, la oscilación de 3,5 °/s RMS, el pico de 7 °/s, la variación de 2,5° y la gravedad fuera de rango. El caso combinado de reposo moderado pasa a sensibilidad de 1 % y de 100 %. La repetición física de **Centrar postura** sigue siendo necesaria para comprobar el ajuste en uso.

Para caracterizar el rumbo del montaje estático sin sensores (H-069), usa una ruta corta, nueva y fuera del repositorio:

```powershell
.\tests\unity_h005.ps1 -Directorio C:\Semillero-local\H69 -CaracterizarRumbo
```

El banco abre Captura en modo edición y pasa tramas crudas sintéticas por el decodificador, el Madgwick de montaje y el controlador de la escena. Ejecuta **C** en reposo y repite una elevación de 36° desde T y vuelta para ambos `UpperArm`, con rumbo inicial de 0°, 45°, 90° y 180°, montaje alineado u oblicuo y raíz a 0° o 37°. Usa sensibilidad 100 para aplicar la pose directamente. Exige la firma estática: elevación, mezcla de ejes, giro sobre el brazo e inversión, respectivamente. El oráculo ideal parte del gesto y la geometría en T, y exige por separado un error geodésico menor de 1° respecto a esa trayectoria. `correccion_ideal=no` en los casos desviados es evidencia de la limitación actual; el `PASS caracterizar` verifica que se reproduzca.

`H069-traza.csv` conserva las entradas (incluidos los 12 campos de cada trama), la orientación fija, la rotación ideal, la candidata reconstruida a partir de la relativa guardada antes de restringir, el objetivo post-restricción y la pose del `Transform`. Las rotaciones del brazo se expresan en el marco del avatar. El CSV incluye la dirección hombro–codo esperada y visible (X lateral, Y vertical, Z frente), el cambio de altura firmado desde T y las proyecciones del giro pre en el eje de elevación, el ortogonal horizontal y el vertical. La altura es la componente vertical de un vector unitario. En reposo previo a **C** quedan vacías las columnas de pose de montaje. Conserva `Caracterizar.log`, `Guardar.log` y `Recuperar.log` con los tres `PASS`; el runner retira la copia y sus preferencias aisladas también si falla. La prueba no mide hardware ni el suavizado de Play Mode.

Para verificar la alineación funcional de rumbo de un `UpperArm` (H-071), usa Unity 6000.5.8f1 y una ruta corta, nueva y fuera del repositorio:

```powershell
.\tests\unity_h005.ps1 -Directorio C:\Semillero-local\H71 -VerificarAlineacionRumbo -CaracterizarRumbo
```

Busca `[H071] PASS verificar` en `Verificar.log`, el `PASS` de H-069 y los dos `PASS` de H-005. Conserva `H071-reservados.csv`: compara orientación en avatar y dos ejes en mundo, además de las componentes firmadas del vector hombro–codo. El banco ajusta `H` con tres bajadas laterales. Luego verifica elevaciones laterales y frontales desde el costado, con vuelta, sin volver a ajustar. Prueba los 32 montajes de H-069 con orientaciones ideales y con tramas crudas procesadas por el decodificador y el Madgwick de montaje. En los ideales cambia el signo de los cuaterniones y el rumbo libre del filtro, añade un giro compuesto y repite con montaje invertido y vertical inclinada en el filtro. La cota geodésica es estrictamente menor de 1° en los ideales. La rama filtrada tiene su propia cota sintética, menor de 2,5°. Ninguna mide exactitud física.

El módulo `AlineacionRumboBrazo` recibe una traza cronológica completa y cuatro ventanas por índice inclusivo: la T inicial y tres bajadas no solapadas. El tiempo de adquisición y `ahoraMs` usan el mismo reloj transcurrido, en milisegundos. La última muestra de la traza determina la edad, no la hora de llegada de un lote. El llamador aporta la época y la cambia si reinicia el filtro, reasigna el nodo o recoloca el sensor. Cada muestra trae `Q` de sensor a filtro ya en base Unity, aceleración en g y giro en °/s en esa misma base. Al convertir desde telemetría cruda, la aceleración usa `(x,z,y)` y el giro usa `-(x,z,y)`. No vuelvas a convertir `orientacionFija`.

| Comprobación | Umbral del banco |
|---|---|
| Traza completa | Misma época no vacía, muestras finitas, aceleración no nula, norma de `Q` en `[0,98; 1,02]`, adquisición creciente sin fechas futuras, hueco y edad final de hasta 150 ms, salto de hasta 25° incluso fuera de las bajadas. |
| Referencia del brazo | `B_T` finito con norma en `[0,98; 1,02]`. Vector hombro–codo a no más de 10° del lateral del lado indicado. |
| T inicial | Al menos 3000 ms; aceleración a no más de 0,08 g de 1 g; giro pico de hasta 5°/s y RMS de hasta 2°/s ponderado por tiempo; deriva de pose y de vertical respecto a la primera muestra de hasta 2°. Vertical media del filtro a no más de 3° de `+Y`. |
| Cada bajada | Empieza a no más de 5° de `Q0`. Arco proyectado neto de 25° a 110°. Se admite hasta el 15 % del arco fuera del cono firmado de 15°, hasta el 10 % de retroceso sobre el arco proyectado y hasta 20° de inclinación del eje respecto a la horizontal. |
| Tres bajadas | Separación máxima entre pares de ejes horizontales firmados de 12°. Cada bajada aporta un voto. |

Los extremos de las cotas pasan, con margen de redondeo de 0,001° para las comparaciones de ángulos expresadas en grados, `0,000001 g` para la norma en reposo y `0,00001` para las fracciones. El banco prueba los límites de quietud, hueco, edad, inclinación, arco, salto, retroceso, arco fuera del cono y consenso. El ajuste usa solo los incrementos de bajada. Valida las pausas y retornos como parte de la continuidad de la traza, sin deducir las fases ni imponer su duración o quietud. Si las tres bajadas están mal etiquetadas del mismo modo, el ajuste interno puede pasar; los gestos reservados comprueban ese caso por separado.

Solo una aceptación entrega `Ajuste`, con `Q0`, `H` y la referencia del brazo en T. `Predecir` comprueba época y vigencia. Calcula `H · (Q · inv(Q0)) · inv(H) · B_T` en el marco del avatar. La raíz queda a cargo del llamador. No hay integración con Captura, persistencia ni cambios de filtro.

Para repetir Comparación en esos tres tamaños efectivos, añade `-VerificarOverlayComparacion`. Requiere PyInstaller, además de las dependencias de DTW, accesible desde `python.exe` (puede estar en `PYTHONPATH`). El banco compila un auxiliar `--onefile` de prueba dentro de la carpeta aislada. Comprueba frames y foco durante una espera lenta, drenaje de stdout y stderr, terminación de los PID del padre y su trabajador al cancelar, al cambiar programáticamente la selección y al salir, y borrado de su extracción. También comprueba errores por fila, fallo del auxiliar, respaldo Python y un reintento con DTW real; cada tamaño exige `[H-024] PASS Overlay`. Conserva `comparacion-*.log` y las capturas de la espera, cancelación y resultados. El banco no genera un ejecutable de SINCO.

Para H-043, cada tamaño exige `[H-043] PASS resumen`. En la primera vista de Resultados se deben leer **100 %**, **1 de 4**, **2.00 s**, **20.00 s**, la procedencia de ambos CSV y el aviso de demostración. La rueda desplaza las barras y el informe sin mover el resumen. La prueba coteja las series omitidas, el PNG y una segunda salida sin el porcentaje estructurado ni datos de cobertura o duración: el porcentaje anunciado en el informe se mantiene, así como su texto y la barra disponible.

`trabajo-comparacion.log` comprueba que el orden de las propiedades JSON no cambie el porcentaje global y que una clave anidada no se confunda con él. A 640 × 480, el mismo banco usa Python real para verificar que **<0.01 s** se lea en la referencia, en la evaluada y en ambos CSV, conservando la otra duración cuando se publica.

Añade `-AuxiliarAnterior <ruta-al-analizador_mocap_dtw.exe>` para repetir a 640 × 480 con un auxiliar autónomo anterior, sin respaldo Python. Para reproducir con la beta.2, extrae solo el auxiliar del [instalador publicado](https://github.com/Cmouthong/Semillero/releases/tag/v0.1.0-beta.2) a una carpeta temporal, sin instalar, y verifica la huella de ambos. El caso usa un CSV evaluado sin tiempo: referencia **2.00 s**, evaluada **duración no disponible**. Exige `[H-043] PASS auxiliar anterior` y conserva el informe y los dos PNG.

Para H-062, `trabajo-comparacion.log` exige `[H-062] PASS lector` y `[H-062] PASS respaldo`. A 640 × 480 el banco de Comparación comprueba una repetición con **0.250 s** de pausa en Resultados y guarda `tempo-h062.txt`. Con un auxiliar anterior a H-062 debe aparecer **métricas no disponibles**, sin conteo. Para ensayar también el auxiliar actual sin respaldo en ese mismo recorrido, empaquétalo en una carpeta de fuentes aislada y ejecuta, desde la raíz, con las rutas de cada binario:

```powershell
python -B "$fuentesAisladas\compilar_analizador.py"
$auxiliarActual = Join-Path $fuentesAisladas 'analizador_mocap_dtw.exe'
python -B tests/verificar_analizador.py --ejecutable $auxiliarActual
.\tests\run_perfil_ejercicio.ps1 -OmitirMontaje -VerificarOverlayComparacion `
    -AuxiliarActual $auxiliarActual -AuxiliarAnterior $auxiliarAnterior
```

`$fuentesAisladas` es una copia de `Tesis Unity/codigos python/` con las fuentes de la revisión; `$auxiliarAnterior` es el `.exe` anterior extraído. El banco comprueba el tempo mediante el respaldo Python y, si se indica `-AuxiliarActual`, también con ese binario y sin respaldo. El empaquetado requiere PyInstaller y las dependencias del analizador.

Para H-063, el mismo recorrido a 640 × 480 exige `[H-063] PASS Resultados respaldo Python` y, si se aporta el binario actual, `[H-063] PASS Resultados auxiliar actual`. Coteja ROM de 40° en los codos y diferencia bilateral de 7°, cobertura de cadera, procedencia y desplazamiento del informe. Guarda `movimiento-h063-python.txt` y, cuando aplica, `movimiento-h063-actual.txt`. `-AuxiliarAnterior` admite un binario sin tempo o con H-062: además del recorrido sin tiempo, el auxiliar que publica H-062 debe conservar el ciclo con pausa y anunciar que no hay ROM ni diferencia bilateral. Busca `[H-063] PASS auxiliar anterior` y, para H-062, `auxiliar-anterior/informe-con-tempo.txt`. El banco .NET prueba la degradación del bloque ausente o dañado; la suite Python coteja los cálculos, la independencia de la referencia y el presupuesto de stdout.

Para H-066, ejecuta el mismo banco con `-VerificarOverlayComparacion -AuxiliarActual <ruta-al-exe>` y busca `[H-066] PASS` en los tres logs `comparacion-*.log`. El recorrido coteja geometría, teclado, puntero, ruta visible, cobertura parcial y salida legada en los tres tamaños. A 640 × 480 activa **Exportar informe** sobre una carpeta obstruida por un archivo, retira la obstrucción y comprueba el reintento sobre los mismos Resultados. Comprueba también el HTML de la demo completa, el CSV legado sin tiempo, la sesión de prueba con ROM y tempo por Python y, sin respaldo disponible, con el auxiliar real. Guarda `informe-h066-*.html` y capturas; lee otra vez los CSV y PNG originales y coteja sus bytes. El banco .NET (`ContinuidadToma.csproj`) comprueba escapado, exclusión de rutas y texto libre, métricas ausentes frente a cero y publicación sin reemplazo en un directorio temporal.

Para H-065, ejecuta `.\tests\run_perfil_ejercicio.ps1 -VerificarGuiaAngular` por separado. Usa el Editor y el escritorio aislado, sin Python, sensores ni codificación de vídeo. Crea una variante sintética de banca dentro de la copia, verifica el diagnóstico de un duplicado y recorre los tres tamaños efectivos. Comprueba F9, Tab, Mayús+Tab y Enter, selección explícita de fase, paginación, foco, posición y contraste de texto. Coteja que los intervalos `89.999°–90.001°` y `178.999°–179.001°` se dibujen completos en los controles reales y que los rótulos 3D vecinos del hombro y el codo no se solapen en la pose sintética. Retira primero uno y luego ambos sensores del codo sin reiniciar el enlace; deben desaparecer el valor y los trazos y el rango debe seguir visible. Repite con un perfil sin objetivos y en modo manual. Exige `[H-065] PASS Guia angular` por tamaño, conserva `guia-angular-*.log`, `H022-PNG/h065-*.png` y `H065-CSV/` con dos CSV nominales por resolución, de cabecera idéntica y filas numéricas del contrato. La prueba .NET anterior exige, además, `[H-065] PASS validacion de guia angular` para perfiles vacíos, series y fases aceptadas, límites, precisión en milésimas, no finitos y duplicados.

Para H-042, `-VerificarOverlayComparacion` exige también `[H-042] PASS archivos` en los tres tamaños y guarda `archivos-homonimos-*.png`. El banco coteja el texto renderizado para las carpetas `u0041` y `U00000041` y la ruta original seleccionada por **Copiar**. Envía **Escape** y **Enter** a Game View con el campo activado para comprobar la restauración de la procedencia y la confirmación de otra ruta, además del borrado aislado, la cancelación y el retorno desde Resultados y los avisos por fila. El recorrido base comprueba la precarga exacta desde **Comparar esta sesión**; `-VerificarOverlayCaptura` exige además `[H-042] PASS precarga desde Captura` en los tres tamaños y coteja la ruta, los bytes del CSV y la procedencia mostrada.

El selector se prueba aparte en un Player Windows x64 temporal, con los botones **Elegir referencia** y **Elegir sesión evaluada**. En cada diálogo cancela, selecciona un CSV y vuelve a cancelar; comprueba el foco de vuelta, la ruta exacta, el nombre y la procedencia de ambas filas. Usa dos copias de un CSV con el mismo nombre en carpetas distintas y una identidad de prueba para las preferencias. El banco del Editor sustituye únicamente el retorno del selector dentro de su copia aislada y no acredita esta prueba nativa.

Para H-044, combina `-VerificarOverlayInicio -VerificarOverlayCaptura -VerificarOverlayComparacion`. Busca `[H-044] PASS teclado` por vista y tamaño: el banco encola pulsaciones de Tab y Mayús+Tab, comprueba el objeto seleccionado por el `EventSystem` y comprueba ambos bordes del foco. Conserva las capturas de Inicio, Preparación, Captura, detalle y Comparación. En Resultados, **Modo de pantalla (F11)** queda fijo al desplazar el reporte; un asterisco identifica las series destacadas además del color. Los logs de contraste indican los pares medidos y el umbral aplicado (4,5:1 para texto normal, 3:1 para texto grande y foco).

En el Player Windows x64, repite el selector nativo y pulsa F11 dos veces, comprobando los modos efectivos y el foco. Registra `GetDpiForWindow` para el HWND de Unity y el tamaño cliente junto a `Screen.width`/`Screen.height`. Si el HWND no es consciente de DPI, mide el monitor desde un proceso consciente de DPI y registra la relación entre el tamaño virtualizado y el físico. El entorno Windows debe estar realmente al 125 % (120 DPI) o al 150 % (144 DPI); cambiar la resolución del Game View o el contexto de lectura de DPI por sí solo no cambia el escalado.

Para comprobar los resultados de DTW con los ejemplos y CSV antiguos, ejecuta `python .\tests\verificar_analizador.py`. Añade `--ejecutable <ruta-al-analizador_mocap_dtw.exe>` para repetir la prueba con una copia del auxiliar empaquetado. La prueba cubre una muestra frente a sí misma y frente a varias, y sigue rechazando CSV sin muestras o con valores no finitos. Para el contrato versionado y la comparación C#–Python, ejecuta `python -B tests\verificar_contrato.py`; requiere `dotnet` en `PATH` y las dependencias del analizador.

### Historial local (H-064)

La prueba pura de `ContinuidadToma.csproj` (comando con `--artifacts-path` en [CI y evidencia por área](#ci-y-evidencia-por-área)) usa un directorio temporal. Exige `[H-064] PASS indice` y comprueba versión, orden, condición, duración, métricas, exclusión de errores, cancelaciones y rutas externas, reconstrucción sin índice, ficha dañada, CSV ausente o ilegible y conservación de bytes. El lector H-063 comprueba además las medias y el descarte completo del bloque inválido. El banco general de perfiles comprueba la ficha al guardar y comparar una captura real del simulador y al elegir un sustituto homónimo en otra carpeta (`[H-064] PASS ficha de captura`).

`[H-064] PASS corrupcion angular` comprueba que una cabecera válida con la única serie rota o truncada mantiene el aviso y el respaldo byte por byte antes y después de borrar el índice. Incluye dos series con huecos alternos y controles positivos de telemetría y legado sin reloj con otra serie incompleta.

`[H-064] PASS duplicadas` cubre ambigüedad de cabeceras, filas sobrantes en anchura, comillas inválidas y telemetría insuficiente con la misma comprobación de recuperación. Verifica también números y cabeceras entrecomillados, líneas en blanco, comas, comillas escapadas y saltos dentro de campos auxiliares, filas cortas, signos, exponentes, ángulos fuera de 0–180° y reloj ausente o regresivo.

`[H-064] PASS perfiles` comprueba dos perfiles distintos y una reevaluación manual, el legado sin reloj, la sustitución del CSV sin volver a registrarlo y una cola con E/S retenida. La prueba detiene una lectura en su aviso de escritura fallida, admite otras publicaciones y una consulta, cambia un CSV antes de liberar la cola y comprueba que solo se aplica el resultado vigente. El banco general espera la publicación asíncrona antes de cotejar la ficha en disco.

Para probar solo la vista, con el avatar preparado y la sesión de Windows desbloqueada:

```powershell
.\tests\run_perfil_ejercicio.ps1 -VerificarHistorial
```

El modo independiente importa una copia con identidad de prueba. En un escritorio inactivo, crea registros sintéticos, elimina el índice de prueba y recorre Inicio → Historial → páginas y filtro → Sin perfil → Inicio. Comprueba geometría del Canvas Overlay, texto, foco, Tab y Mayús+Tab, métricas de dos fechas, CSV antiguo y dañado, preferencias de prueba y bytes de CSV, diagnóstico y PNG. No requiere sensores ni Python. Busca `[H-064] PASS Historial` en `historial-640x480.log`, `historial-1536x864.log` e `historial-3840x1080.log`. La carpeta `H064-…` anunciada conserva logs y capturas; el bloque `finally` retira proyecto, cachés y preferencias de esa copia.

### Variante de ejercicio por datos (H-045)

Con el avatar preparado, `.\init.ps1 -RequireUnity` aprobado y las dependencias de DTW disponibles para `python.exe`, ejecuta:

```powershell
.\tests\run_perfil_ejercicio.ps1 -VerificarVariante
```

El banco copia [el asset y el CSV de ensayo](../tests/fixtures/h045/) al catálogo de una copia aislada. El perfil **Descenso con apoyo** combina seis slots de tronco y extremidades, MAC sintéticas y su propio encuadre. Esta modalidad no aplica los parches de prueba de grabación o selector: usa las escenas y los scripts copiados, con un puerto simulado para no abrir hardware. La sesión evaluada se genera como CSV sintético aparte y se indica en el campo de Comparación; el analizador Python real ejecuta DTW. `-PythonPath` permite especificar módulos adicionales.

Busca los `PASS` de H-045 en `variante.log` y `variante-reinicio.log`. El banco comprueba **Inicio → Preparación → Captura → Inicio → Comparación → Resultados → Inicio**, con referencia del perfil precargada, **100 %**, **2 de 3** series y **Tobillo Izq** destacado. Comprueba también la configuración manual independiente, que **Sin carga externa** se conserva al navegar con el perfil y se reinicia al cambiar de perfil o de proceso, y que la MAC editada sigue aplicada después de reiniciar Unity. Esta prueba usa Captura para aplicar slots y guardar asignaciones; no mide señal, montaje ni grabación.

La carpeta temporal anunciada conserva `importar.log`, los dos logs del recorrido, `resultados.txt`, el CSV evaluado y las gráficas PNG de DTW. Al cerrar se eliminan la copia con sus cachés, los assets importados y las preferencias de ensayo. Los datos de ensayo del repositorio permanecen fuera del catálogo.

### Línea base de Captura con seis nodos simulados (H-039)

Con el avatar restaurado, el preflight de Unity aprobado, el escritorio Windows desbloqueado y el Player en primer plano, ejecuta:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run_captura_h039.ps1 -Revision 36219fd
```

Usa Unity **6000.5.8f1** con soporte Windows x64 y D3D11; `-UnityEditorPath` permite indicar otra ruta al mismo Editor. No requiere Python, puerto, nodos ni vídeo. Para H-040 usa `-Revision <commit-candidato>` con el mismo banco; se toman las fuentes y la configuración gráfica versionadas de esa revisión. Si el candidato aún no está en un commit, añade `-IncluirArbolTrabajo`: superpone los archivos de trabajo de `Tesis Unity/Assets` sobre la exportación, excluye la escena borrador local y deja `arbol-trabajo.txt` en la evidencia con el resumen del diff y el SHA-256 de cada archivo superpuesto. Sin esa opción, el modo por revisión no cambia. Si un punto de instrumentación cambió, el comando falla: restablece el punto equivalente antes de interpretar una comparación.

El banco importa y compila un Player Windows x64 sin Development Build en una copia aislada. Abre **Inicio → Captura** para **Press banca plano**, muestra el avatar y los paneles reales en una ventana de **1536 × 864** con foco, vSync desactivado y objetivo de 60 FPS; conserva el nivel de calidad del Player. Hace dos tomas en procesos nuevos con preferencias independientes, cada una con 5 s de calentamiento y 60 s de carga. El emisor usa un hilo independiente de Unity: escalona seis tramas ASCII crudas uniformemente en cada período de 1/60 s, una por nodo. Cada toma ofrece 3.600 tramas medidas por nodo. Entrega cada línea como un bloque al puerto simulado de H-032; el hilo de `Conexion`, el parser, la fusión, los huesos y `GrabadorDatosCSV` siguen su recorrido normal. La definición de distribución desactiva MP4.

En la ruta `H039-*` anunciada, se conservan `compilar.log`, `equipo.json`, el lock de paquetes y, por toma, `player.log`, `captura.png` (después de guardar), `muestras.csv`, `frames.csv`, `memoria.csv`, `sesion.csv` y `resumen.txt`. La copia, su `Library`, el Player, las preferencias y los datos temporales del banco se eliminan al cerrar. Los resultados y presupuestos de la base están en [el reporte H-039](../progress/impl_H-039.md).

- **Latencia:** `Stopwatch.GetTimestamp` en el mismo proceso para ambos hilos. Empieza justo al volver de `leer()` con el bloque ASCII completo, antes de reconstruir la línea. Termina inmediatamente después de escribir `Transform.rotation` en el `LateUpdate` del controlador del hueso en la rama guiada por el sensor. Cada línea tiene identidad propia. Tras actualizar la lectura vigente se conserva esa identidad junto al slot y se marca solo la primera aplicación de esa muestra; escribir de nuevo desde una lectura vigente no crea otra muestra. El p95 (rango más próximo) usa solo las muestras aplicadas y debe leerse junto con las sobrescritas antes de uso. El filtro puede haber consumido una muestra sobrescrita. La escritura puede conservar el ángulo previo por las restricciones o el suavizado, y la marca no indica cuándo converge el suavizado.
- **Balance:** `muestras.csv` registra también el calentamiento (primeras 1.800 filas de datos), la oferta y las etapas de lectura, cola, parser, aceptación y pose. Cero significa etapa no observada. Motivo de rechazo: `1` decodificador, `2` norma de cuaternión inválida, `3` excepción de procesamiento. Se cuentan por separado descartes de la cola de `Conexion`, aceptaciones sobrescritas antes de aplicar y trabajo pendiente. El resumen usa las muestras programadas en la ventana de 60 s; las tasas de lectura/aceptación en ventana cuentan los eventos de esa cohorte que ocurrieron antes del cierre. Un drenaje de al menos 1 s distingue pendientes al corte de pendientes finales. La tasa de oferta usa el intervalo entre primera y última oferta; su p95 de retraso respecto al horario muestra desviación del emisor.
- **Fotograma y CSV:** p95 del tiempo de pared entre comienzos consecutivos de `Update` del banco, incluidos ritmo, espera y coste de los demás sistemas entre ambas marcas. No mide exclusivamente trabajo CPU/GPU ni presentación del monitor. La frecuencia del CSV viene del número de intervalos y del lapso de `Tiempo(s)` del archivo publicado (una fila por `LateUpdate` válido); no es una tasa serie. El inicio y fin de grabación están limitados al fotograma en que se puede accionar el grabador.
- **Memoria:** una lectura por segundo durante la carga; compara medianas de las ventanas 0–10 s y 50–60 s, y máximos de ocupación y reserva de Unity. El CSV incluye también el heap gestionado, las colecciones de generación 0 y las lecturas que ofrece `Process` para memoria privada y conjunto residente. En el Player de la línea base `Process` devolvió cero para ambas: se consideran no disponibles y no se usan en el presupuesto. Los contadores tienen alcances distintos y no se suman. No se mide el guardado ni la VRAM, no se fuerza GC y la prueba no permite concluir que exista o no una fuga. El banco tiene coste propio, incluidas las tablas de seguimiento preasignadas antes de calentar.

Este escenario mide el recorrido dentro del Player desde la lectura simulada. No identifica pérdidas en ESP-NOW, USB, driver o firmware, latencia anterior a la lectura, ni tiempo hasta que los píxeles llegan a la pantalla. Los casos de fragmentación y fallo/reapertura se comprueban aparte con el banco de Captura; no se deducen de esta carga nominal.

### Política de intervalo y vigencia de `Conexion` (H-040)

La evidencia de H-039 mostró que el intervalo entre muestras y la vigencia del timestamp del receptor solo se podían observar abriendo el Editor o parcheando una copia. H-040 separa **un único límite**: `PoliticaIntervaloMuestra` recibe el timestamp opcional (`uint?`, ms) y la llegada (`float`, s) por parámetro, devuelve el intervalo y no usa `Time`, `Mathf` ni estado de Unity. `Conexion` conserva el estado por MAC y le pasa `Time.realtimeSinceStartup`. No se extrajeron transporte, decodificador, fusión, mapeo ni estados de montaje.

El banco `run_perfil_ejercicio.ps1` ejecuta dos pruebas sin escena después de importar y antes de sus recorridos. `intervalo-muestra.log` debe contener `[H-040] PASS politica de intervalo sin escena`; cubre la primera muestra, deltas de 16/17 ms, timestamp repetido (4 ms), topes de 3/35 ms, saltos de 150/151 ms, desorden, cruce de `uint` y el respaldo por llegada con ventanas de 1 s. `intervalos-largos.log` debe contener `[H-040] PASS intervalos de sesiones largas`; es el ensayo sintético separado.

El ensayo de sesiones largas recorre 8 h y 24 h a 60 Hz (1.727.999 y 5.183.999 intervalos), además del cruce de `uint`. Con la política histórica de H-040, desde **16.777.217 ms (≈4,66 h)** la conversión del timestamp a `float` no representa un incremento exacto de 1 ms. A 8 h el error absoluto máximo por intervalo era **1,000 ms**; a 24 h, **7,000 ms**, y **2.784.911 de 5.183.999** deltas diferían del entero. En el cruce, 56 de 239 muestras daban delta 0 y una daba delta negativo. H-052 cambia la política de producción; las cifras de H-040 se conservan como línea base.

### Precisión de los timestamps del receptor (H-052)

`PoliticaIntervaloMuestra` calcula el avance en `uint` módulo 2³². Conserva 4 ms para dos muestras con el mismo timestamp y acepta avances de 1 a 150 ms, incluido el cruce del contador (aprox. 49,7 días). Solo después convierte a segundos y aplica los límites de 3 a 35 ms. Un retroceso de hasta 150 ms usa el intervalo nominal sin mover la referencia del sensor; otros saltos usan el nominal y fijan una nueva referencia. Una trama retrasada más de 150 ms también puede provocar ese reanclaje. La trama no trae identificador de reinicio ni secuencia: un reinicio que parezca un avance válido al cruzar el contador o un retroceso breve puede ser indistinguible. El respaldo por tiempo de llegada para tramas legadas se mantiene.

Para comparar el candidato con los presupuestos de H-039, desde la raíz y con el avatar preparado:

```powershell
.\preparar_desarrollo.ps1 -DryRun
.\init.ps1 -RequireUnity
.\tests\run_captura_h039.ps1 -Revision 4b47a31 -IncluirArbolTrabajo
```

El runner documenta en `arbol-trabajo.txt` el diff y los hashes superpuestos. En la corrida de H-040 se superpusieron `Conexion.cs`, `PoliticaIntervaloMuestra.cs`, su `.meta` y un cambio local de espacios en `UniversalRenderPipelineGlobalSettings.asset`; la escena borrador queda excluida y el cambio de render no altera ajustes efectivos. Cada toma conserva `player.log`, `captura.png`, `muestras.csv`, `frames.csv`, `memoria.csv`, `sesion.csv` y `resumen.txt`. Los resultados se contrastan con los presupuestos de [H-039](../progress/impl_H-039.md#presupuestos-de-comparación-para-h-040); la tabla de la corrida está en [el reporte H-040](../progress/impl_H-040.md).

### Distribuible de Windows

Genera el instalador siguiendo la [receta de distribución](distribucion-windows.md). Compara su SHA-256 y ensaya instalación por usuario, actualización y desinstalación en una cuenta de pruebas con datos preexistentes. Comprueba que no se eliminen CSV, gráficas ni ajustes.

Abre el Player y verifica Inicio → Captura → Comparación → Inicio. Selecciona un CSV anterior desde fuera de la instalación, compara una sesión y comprueba reporte, barras y salida PNG en la carpeta de usuario.

Para el banco sintético del Player beta:

1. En una copia aislada (`companyName: MoCapHarness`, `productName: SINCO_H031_<id>`), copia `tests/VerificarPlayerBeta.cs` y `tests/PuertoSerieSimulado.cs` a `Assets/Scripts`.
2. En **Project Settings → Player → Other Settings → Scripting Define Symbols** del target Windows, añade `SINCO_PRUEBA_SERIE` y aplica el cambio solo en esa copia. Cierra el Editor y compila con `-batchmode -quit -projectPath "<copia de ensayo>" -executeMethod MoCapBuildPostProcessor.CompilarDistribucion -sincoPlayer "<salida de ensayo>\SINCO.exe"`. Ese método incorpora también `SINCO_DISTRIBUCION`. `Conexion.cs` no requiere cambios. El Player ordinario queda compilado sin el punto de sustitución.
3. Con el analizador de entrega en `codigos python` junto al ejecutable, arranca con `-sincoPruebaBeta '<ruta absoluta a CSV anterior de press banca>'` y `-logFile` explícito. El código de ensayo registra el simulador antes de cargar Inicio. El recorrido usa el hilo y parser del Player, el grabador y el DTW; busca `[H-031] PASS Player beta` en el log. La validación con sensores y el diálogo nativo se comprueban aparte.

`tests/verificar_instalador.ps1` instala en una ruta de ensayo, verifica el contenido y la entrada de desinstalación por usuario, reinstala (o actualiza desde `-InstaladorAnterior`) y desinstala. `-DatosPrueba` debe apuntar a la carpeta de sesiones sintéticas que conservará. Registra los logs en `-Evidencia`; el script se detiene si ya hay una instalación con el mismo identificador.

## Criterio de done

Una feature solo se marca `done` si:

- `init.ps1` pasa.
- El test específico pasa.
- `progress/impl_<id>.md` y `progress/review_<id>.md` existen.
- Se cumplen los puntos de `CHECKPOINTS.md` aplicables a la entrega.
- No hay archivos temporales ni debug sin contexto.

## Cómo agregar un test

1. Crea `tests/test_<tema>.ps1`.
2. Usa assertions simples con `[OK]`/`[FAIL]` y `exit 1` si falla.
3. Agrégalo a `init.ps1` o a `tests/run_all.ps1`.
4. Documenta el comando en este archivo.
