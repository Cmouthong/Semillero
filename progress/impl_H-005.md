# H-005 — Calibración de montaje persistente por slot

La escena de Captura guarda con **C** las referencias de orientación del sensor y del hueso. Usa la orientación fija para el avatar si el slot, hueso y MAC tienen una referencia válida. La calibración automática mantiene su ruta temporal; una muestra offline, inválida o con cuaternión ya calculado no reemplaza la referencia persistida. El banco físico queda pendiente.

## Archivos y decisiones

- `Tesis Unity/Assets/Scripts/Conexion.cs`: conserva el cuaternión mapeado, la telemetría y los formatos históricos. Para las tramas crudas calcula además una orientación fija independiente de los mapas con el mismo `dt`. La reconexión reinicia ambos filtros y las muestras de la conexión; cerrar el puerto invalida las últimas muestras.
- `Tesis Unity/Assets/Scripts/MadgwickAHRS.cs`: la rama de montaje conserva el yaw **relativo** integrado. Desactiva el recorte alrededor de gravedad, el retorno de azimut al cero, la zona muerta y el aprendizaje de sesgo de Unity en esa rama. Mantiene la corrección por gravedad y usa el sesgo ya corregido en el emisor. La ruta legacy conserva sus filtros de reposo y sesgo.
- `Tesis Unity/Assets/Scripts/ControladorHuesosMoCap.cs`: guarda ambos cuaterniones normalizados en un JSON por `MoCap_MontajeV1_<Slot>_<Hueso>_<MAC>`. Valida y recarga el par al volver a la combinación. No elimina las referencias de otras combinaciones. Aplica el montaje antes de las restricciones anatómicas existentes, de la estabilización opcional de pedaleo y del filtro de visualización.
- `docs/unity-roadmap.md`: procedimiento de arranque, calibración, reinicio y referencia de rumbo.
- `tests/H005CapturaEditor.cs`, `tests/unity_h005.ps1`: banco reproducible con la escena y el avatar reales, inyección de tramas sintéticas y dos procesos batch independientes.

**Marcos.** Madgwick usa Z arriba. El cambio de base polar `(X,Y,Z) → (X,Z,Y)` a Unity invierte la mano, por lo que el vector axial del cuaternión se convierte como `(-qx,-qz,-qy)` y `qw` no cambia. Con el marco horizontal de captura registrado, el offset `inverse(q_sensor_ref) * q_hueso_ref` lleva del hueso al sensor. Se aplica por la derecha sobre `q_sensor_actual`, y después se lleva el resultado al mundo por la rotación del avatar. `inverse(q_sensor_ref) * q_sensor_actual` a solas expresaría el giro en el marco del sensor de referencia, con los ejes girados por el montaje.

## Reproducción

Desde `C:\Semillero`, usando un destino nuevo y corto fuera del repositorio que tenga espacio para los archivos importados:

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.5.8f1\Editor\Unity.exe'
powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1 -RequireUnity -UnityEditorPath $unity
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\unity_h005.ps1 -Directorio C:\Semillero-local\H5-banco -UnityEditorPath $unity
powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1 -RequireUnity -UnityEditorPath $unity
```

El script de prueba copia los archivos actuales del proyecto, el FBX local y el include restaurado de TMP; la copia empieza sin `Library`, `UserSettings` ni builds. Usa empresa y producto de pruebas con nombre único. El primer proceso importa el proyecto, abre `EscenaCapturaMoCap` y guarda por el mismo camino de la tecla C (`pendingCalibrarTPose` en `LateUpdate`). El segundo abre Captura de nuevo, cambia los mapas y verifica que la corrección ya funciona antes de pulsar C. Ambos pasan CSV crudo por `Conexion.ProcessData` y comparan la rotación del hueso Humanoid de Cadera, incluyendo transiciones de vínculo y reconexión. Se ejecuta en modo edición: se llama a la inicialización de recepción sin abrir el puerto y no se ejecuta el `Start` del gestor de COM. Los logs quedan fuera del repositorio.

## Evidencia del banco programático

Unity **6000.5.8f1 (5cb7df797b7d)** compiló e importó la copia corta en `C:\Semillero-local\H5-02\P`. `Guardar.log` y `Recuperar.log` en `C:\Semillero-local\H5-02` registran `[H005] PASS guardar` y `[H005] PASS recuperar`, ambos con código 0 y sin errores de compilación C# ni de shader. Los errores angulares se midieron respecto a la rotación del hueso esperada:

| Montaje de 30°, slot Cadera | Al guardar | Tras reiniciar el proceso de Editor y cambiar los mapas |
|---|---:|---:|
| Neutro T-pose | 0,000° | 0,000° |
| +34° alrededor de X | 0,575° | 0,575° |
| −27° alrededor de Z | 0,520° | 0,520° |
| +22° alrededor de Z tras reiniciar la recepción dentro de Captura | 0,382° | 0,382° |

El banco también confirmó que el automático no guarda ni recoloca un slot persistido, que el cierre y una muestra con más de 1 s de antigüedad impiden reemplazar el registro, y que los cuaterniones antiguos de CSV y JSON conservan el paso legacy. Probó una trama sin gravedad, un cuaternión persistido de norma cero, un cambio de slot/MAC y el regreso al vínculo original. Se conservó el cuaternión expuesto a consumidores legacy al calibrar y se comprobaron magnetómetro y temperatura en `SensoresActivos`. `git diff --check` terminó con 0.

`init.ps1 -RequireUnity` pasó al inicio y al cierre con código 0, las dos suites del arnés y el preflight estático en verde. La política de PowerShell exigió `-ExecutionPolicy Bypass` en el proceso de invocación. El único aviso de entorno fue la ausencia de COM6. Log de cierre: `C:\Semillero-local\H5-02\init-workspace.log`.

## Fronteras de validez y prueba física pendiente

1. Marcar el neutro y dos ejes horizontales en el banco. Montar el sensor con **30° de inclinación** y arrancar con el segmento inmóvil en ese neutro desde el primer paquete válido. Ya con lecturas estables, pulsar **C**.
2. En el slot Cadera girar, por separado, alrededor de los dos ejes (p. ej. +34° X y −27° Z), volver al neutro entre giros y observar el ángulo y el eje del avatar. Reiniciar Captura, arrancar desde el mismo neutro y repetir sin pulsar C.
3. Para un montaje con rumbo inicial desconocido, aportar una referencia horizontal: arrancar cada filtro con su sensor quieto en una plantilla orientada respecto al banco, colocarlo en el montaje sin perder el flujo y reproducir esa inicialización en futuras conexiones. La gravedad sola no distingue rumbos, incluso con la misma T-pose. La orientación puede derivar con el tiempo; el magnetómetro se conserva como telemetría y no se usa para corregir rumbo en H-005.

El banco de Editor usa aceleración y giroscopio sintéticos ideales. Comprueba persistencia y movimiento de Cadera sin restricciones de bisagra; no determina precisión con aceleraciones del cuerpo, deriva real, pérdidas de tramas ni costo de ejecución con seis sensores físicos. No se abrió COM3 desde Unity, no se usó el Editor de trabajo y no se generó un build Windows.

### Runner físico preparado para el sensor #4

Ruta externa vigente: `C:\Semillero-local\H5-fis2`. `H005Fisico.cs` es el verificador de Editor, `Preparar.ps1` crea y compila la copia `P` y `Arrancar.ps1` ejecuta una fase. Usa Unity **6000.5.8f1** y un producto PlayerPrefs único de `MoCapHarness`, separado de Tesis, del banco sintético y de la primera copia física. Al reproducir en otro directorio externo corto, copia estos tres archivos, ejecuta `powershell -NoProfile -ExecutionPolicy Bypass -File <ruta>\Preparar.ps1` una vez y usa esa misma copia para ambas fases.

La carpeta original `C:\Semillero-local\H5-fis` conserva la primera copia, sus logs y ambas capturas del operador. Sus scripts usaban el umbral anterior, así que no debe reutilizarse para repetir el ensayo. No se lanzaron las fases ni se abrió COM3 desde la copia nueva durante este ajuste.

El banco usa `EscenaCapturaMoCap`, comprueba el inventario del sensor **#4 (`CC:50:E3:3B:C4:81`)**, enlaza solo **Cadera/Hips** y verifica el puerto abierto y la orientación obtenida de tramas crudas recientes. Para elegir COM3 sin autodetección, deshabilita `GestorConfiguracionInicial` en la escena de la copia externa; en esa copia se bloquea además el fallback a otros puertos si COM3 falla. La fase Guardar solicita la misma operación pendiente que consume `LateUpdate` al pulsar **C** y conserva el JSON exacto de la referencia. Recuperar cambia los mapas, exige encontrar ese mismo JSON antes de abrir COM3 y verifica que el vínculo **usa el montaje**, sin solicitar C en esa fase.

**Arranque y operación (cuando se coordine la sesión física):**

1. Cierra el Monitor Serie y la app si ocupan COM3. Enciende el receptor y el sensor #4. Deja que el sensor termine el arranque quieto. Fija el sensor al soporte con una inclinación de montaje de 30°, sin giro de rumbo inicial para este ensayo; marca el neutro, los ejes horizontales X/Z y el sentido positivo. Conserva el montaje, orientación y marcas entre las fases.
2. En una terminal PowerShell ejecuta **Guardar**. La terminal queda ocupada hasta que termine el Editor aislado:

   ```powershell
   $root = 'C:\Semillero-local\H5-fis2'
   powershell -NoProfile -ExecutionPolicy Bypass -File "$root\Arrancar.ps1" -Fase Guardar
   $LASTEXITCODE
   ```

3. En otra terminal, usa estas funciones para enviar órdenes y leer el estado (también puedes consultar `Get-Content "$canal\estado.log" -Tail 8`):

   ```powershell
   $root = 'C:\Semillero-local\H5-fis2'
   $canal = Join-Path $root 'Guardar'
   function Enviar-H5([string]$orden) {
       if (Test-Path -LiteralPath "$canal\orden.txt") { throw 'Todavía hay una orden pendiente.' }
       Set-Content -LiteralPath "$canal\orden.tmp" -Value $orden -Encoding Ascii
       Move-Item -LiteralPath "$canal\orden.tmp" -Destination "$canal\orden.txt"
   }
   ```

   Espera `ESPERA_LISTO`. Con el soporte en el neutro marcado y el sensor quieto a 30°, ejecuta `Enviar-H5 LISTO`. **COM3 se abre después de esa orden.** Sigue quieto hasta `LISTO_MEDIR; SIGUIENTE X`. Ambas fases esperan la misma ventana de reposo que usa `C`; el runner no impone otro corte por muestra. En Guardar, si la ventana deja de ser válida entre la solicitud y `LateUpdate`, espera otra y reintenta sin cambiar una referencia existente.

4. Gira el soporte alrededor de **X**, detenlo en la marca y envía `Enviar-H5 X`. Tras `MARCADO X`, vuelve al neutro y envía `Enviar-H5 NEUTRO_X`. Repite por **Z** con `Enviar-H5 Z` y `Enviar-H5 NEUTRO_Z`, esperando `MARCADO` y `SIGUIENTE` antes de cambiar de pose. Anota los sentidos y ángulos de las marcas del soporte. `CAPTURA_COMPLETA Guardar` y el código `0` permiten iniciar Recuperar, una vez que el primer proceso haya salido.
5. En la primera terminal ejecuta `powershell -NoProfile -ExecutionPolicy Bypass -File "$root\Arrancar.ps1" -Fase Recuperar`. En la segunda cambia `$canal = Join-Path $root 'Recuperar'`. Vuelve al mismo neutro antes de `Enviar-H5 LISTO`, espera `PREF_RECUPERADA`, `MONTAJE_ACTIVO_ANTES_DE_C` y `LISTO_MEDIR`, y repite las cuatro marcas. No recalibres entre los dos procesos.

**Lectura y criterios:** cada fase deja `estado.log`, `Editor.log` y `muestras.csv` en su carpeta. `Import-Csv "$canal\muestras.csv" | Where-Object marca -ne flujo` muestra las poses marcadas; el flujo (~10 muestras/s) permite revisar el movimiento entre ellas. El CSV incluye el cuaternión mundial de Cadera, la magnitud del giro en grados respecto al neutro inicial de esa fase, su eje en coordenadas del avatar (X derecha, Z frente), la orientación fija y la telemetría cruda. Cerca del neutro el eje es indeterminado. Busca respuesta en el sentido y eje esperados en cada giro, dos respuestas distinguibles entre X y Z, retorno hacia el neutro al deshacer cada giro y el mismo patrón tras reiniciar. Si aparecen ejes mezclados o no vuelve al neutro, conserva las trazas y revisa montaje, arranque y referencia de rumbo. No se fija una tolerancia de precisión ni se trasladan al banco físico los errores del banco sintético. `PASS.flag` confirma solo que se completó la adquisición y se mantuvo la referencia, no que el movimiento físico haya pasado la revisión.

Para recoger un control con montaje alineado, prepara otra copia/producto y repite las mismas marcas con el sensor alineado al soporte. Registra explícitamente cuál ensayo es alineado y cuál tiene 30°; compara sentido, eje y retorno hacia el neutro. Conserva las medidas sin inferir una precisión que el banco no pueda resolver.

**Detener:** en cualquier momento de una fase, ejecuta `New-Item -ItemType File -Path "$canal\stop.flag" -Force`. El Editor aislado cierra el puerto si estaba abierto y sale con código `2`; un fallo o la espera de 20 min termina con código `1`. Guarda las carpetas de evidencia. Para repetir solo Recuperar, renombra su carpeta anterior después de cerrar el proceso y conserva `Guardar\PASS.flag` junto con el mismo producto de prueba. Para repetir desde Guardar, prepara una copia nueva con otro producto de prueba.

### Respuesta a los hallazgos de código de la revisión

- **Guardado por C:** cada MAC debe aportar una ventana continua de al menos 0,65 s y la muestra más reciente no puede tener más de 150 ms. Las muestras tienen que concordar con la gravedad estimada y mantenerse próximas a 1 g. `C` informa el resultado para cada slot/MAC. Si rechaza uno, conserva su registro y su estado de movimiento; el rechazo de un slot no impide aceptar otro. El umbral de giro de la primera revisión se sustituyó tras el control físico, como se detalla a continuación.
- **R y legacy:** si se conserva la combinación de slot/hueso/MAC en la misma sesión de recepción, `R` mantiene la referencia temporal y las memorias de movimiento, y no rearma la autocalibración. Cambiar la combinación o reconectar invalida la memoria correspondiente y recarga el registro persistido cuando existe.
- **Yaw relativo lento:** en montaje se quitan el aprendizaje de sesgo de Unity, la zona muerta y la congelación visual de reposo. La orientación llega al objetivo anatómico antes de la interpolación de pantalla. El filtro legacy conserva esas operaciones. La gravedad del 6-DoF no distingue un giro vertical lento del sesgo residual: conservar el giro permite también deriva y ruido; no ofrece rumbo absoluto ni precisión física validada.

**Comprobación de la revisión.** `powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\unity_h005.ps1 -Directorio C:\Semillero-local\H5-R02` compiló la copia limpia con Unity 6000.5.8f1 y pasó **Guardar** y **Recuperar** en procesos separados (`Guardar.log` y `Recuperar.log`). La prueba de C rechazó una sola trama, un giro, una aceleración de 1,22 g y una ventana vencida sin modificar la referencia previa; también guardó otro slot quieto mientras conservaba el offline. El caso R reprodujo 30° de giro legacy antes de recargar, conservó la orientación (0,000° de diferencia) y confirmó que no se rearmó la autocalibración. Los giros verticales sintéticos de 0,25, 1 y 12 °/s a sensibilidad 50 pasaron antes y después de reiniciar; los errores de cuaternión del **objetivo previo a Slerp** fueron respectivamente 0,285°, 0,000° y 0,000° (tolerancia de prueba: 0,32°). El modo edición permite observar ese objetivo y no acredita el suavizado en Play Mode. El ensayo repetido de 30° con X/Z pasó con los mismos resultados de la tabla. El banco físico sigue pendiente.

El `init.ps1 -RequireUnity` de inicio y de cierre de la revisión terminó con 0: dos suites y preflight estático en verde, con el aviso habitual de COM6 ausente. Logs: `C:\Semillero-local\H5-fis\init-revision-inicio.log` y `init-revision-cierre.log`. `git diff --check` pasó. En la copia física se verificó que los scripts coinciden con la revisión, salvo el bloqueo del fallback serie documentado.

### Ajuste posterior al control físico alineado

Se conservaron `C:\Semillero-local\H5-fis\Guardar\reposo-diagnostico.csv` y `reposo-reintento.csv` fuera del repositorio. En el diagnóstico alineado, 252 de 481 muestras tenían magnitud de giro ≤0,5 °/s; la racha más larga a ese nivel duró **0,217 s**, insuficiente para los 0,65 s requeridos. El RMS global fue **0,696 °/s**, el pico **2,739 °/s** y la media por eje `(−0,150; −0,032; +0,092) °/s` (magnitud ≈0,179 °/s). En ventanas de 0,65–0,80 s con los tiempos del archivo, 371 de 440 superaron los criterios nuevos de giro antes de aplicar las comprobaciones de aceleración. En esa misma evaluación, al añadir +1 °/s alrededor de la gravedad, la menor magnitud de media vectorial fue **0,838 °/s**.

`Conexion.HayQuietudParaMontaje` comprueba ahora la **media vectorial** (magnitud ≤0,35 °/s) y el **RMS** (≤1,25 °/s) de los últimos 0,65–0,80 s. El primero limita el giro sostenido; el segundo rechaza vaivenes que tienen media cercana a cero. Un pico >3 °/s invalida la ventana. Se mantienen el límite de 150 ms para huecos y antigüedad, la aceleración próxima a 1 g (±8 %), su dirección estable y su concordancia con la gravedad estimada. Este ajuste protege el guardado de **C**; no recorta el yaw lento en el filtro de movimiento. Un giro por debajo del límite de media y un sesgo residual de magnitud similar siguen siendo indistinguibles con 6-DoF.

Como contraste, `reposo-reintento.csv` contiene 601 muestras y un pico de **118,78 °/s**. La evaluación offline con los tiempos capturados, aplicando los cortes de giro y estabilidad de aceleración antes de fusionar, no encontró una ventana elegible hasta **5,39 s**. No se usó el tramo final como ejemplo de reposo confirmado: todavía hubo picos >3 °/s y eso invalida sus ventanas correspondientes.

Comando reproducible para el banco sintético y el replay del CSV, con coma decimal `es-CO`:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\unity_h005.ps1 `
  -Directorio C:\Semillero-local\H5-Q01 `
  -CsvReposo C:\Semillero-local\H5-fis\Guardar\reposo-diagnostico.csv
```

Al repetir, elige un directorio nuevo. El replay reconstruye las tramas crudas en orden y a los intervalos de la captura, con la misma ruta de Captura y la tecla C simulada. Repite con +1 °/s sostenido alrededor de la gravedad y comprueba que no hay ventana admisible ni cambio en la referencia. Sin `-CsvReposo`, el banco sigue probando un patrón de ruido bipolar con sesgo representativo, un giro sostenido de 0,6 °/s y una oscilación con media baja pero RMS alto; también verifica los rechazos previos de muestras viejas, aceleración y movimiento.
