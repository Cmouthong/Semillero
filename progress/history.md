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

## 2026-12-04 — Reanudación de H-007

- Se retomó H-007 como única feature activa. La siguiente tarea es comprobar en Unity que el sensor #4, montado en la cadera, mueve el segmento correcto del avatar. Se inició `init.ps1 -RequireUnity`.
- `init.ps1 -RequireUnity` y las dos suites pasaron. Windows no detectó COM3 ni COM6 durante el arranque; la prueba de cadera quedó pendiente de que el receptor aparezca como COM3 y el #4 esté encendido.
- Con el receptor conectado, Unity recibió el #4 (`CC:50:E3:3B:C4:81`) por COM3 y verificó que el hueso `Hips` giró 5,1°. Quedó validado el movimiento individual de los seis segmentos. H-007 sigue abierta por la comprobación pendiente de descartes por tamaño.

## 2026-12-04 — Diagnóstico de descartes del receptor

- Se continuó H-007 con la instrumentación de descartes por tamaño. `init.ps1` y las dos suites pasaron al iniciar.
- Tras reconectar el receptor y encender los seis sensores, se recibieron entre 735 y 747 tramas por sensor en 12 s a 1.000.000 baudios. Los seis reportaron `perdidos=0` en el firmware anterior.
- La captura de control de 32 s con el firmware anterior recibió 1.956–2.053 tramas por nodo. Los cuatro reportes por nodo mostraron `perdidos=0`; no hubo avisos de cola llena. La comprobación de descartes por tamaño queda para la versión instrumentada.
- Se instrumentaron los descartes por tamaño y por cola llena, con reportes explícitos aunque estén en cero. Arduino CLI compiló para el ESP32 DevKit V1 con core 3.3.12; el informe de implementación quedó en `progress/impl_H-007.md`. La carga al receptor y la prueba de seis nodos siguen pendientes.
- La compilación de confirmación generó los binarios del receptor (67 % de flash y 14 % de RAM). No se cargó el firmware a COM3.
- Arduino CLI cargó y verificó el firmware por COM3. En una captura de 32 s con las seis MAC, tres informes completos indicaron cero descartes por tamaño y por cola llena. Los 5–8 saltos de secuencia incluidos en el primer informe de cada nodo permanecieron sin cambios en los siguientes.
- La revisión independiente aprobó los tres criterios de H-007; `init.ps1 -RequireUnity` y las dos suites pasaron. H-007 se cerró como `done`. H-008 queda pendiente para una nueva sesión y el build de Windows sigue en pausa.

## 2026-12-04 — Inicio de H-008

- `init.ps1` y las dos suites pasaron. Se abrió H-008 como única feature activa y comenzó la actualización del README y los dos manuales.
- Se actualizaron el README y ambos manuales con el protocolo vigente: tramas CSV a 1.000.000 baudios por USB y paquetes binarios ESP-NOW de 22 bytes. Se identificaron las figuras históricas y se sincronizaron `AGENTS.md` y `docs/architecture.md`.
- Word abrió ambos manuales y la verificación estructural confirmó que se conservaron sus tablas, secciones e imágenes. `init.ps1` y las dos suites pasaron tras los cambios. Evidencia: `progress/impl_H-008.md`.
- Se inició la revisión independiente. Además del contenido técnico, se está verificando si el índice guardado del manual de sistema coincide con la nueva paginación (37 páginas, antes 38). H-008 continúa `in_progress`.
- La primera revisión confirmó los criterios de contenido, pero no aprobó el cierre: encontró 15 de 21 entradas incorrectas en el índice de contenido del sistema, 1 de 2 en su índice de figuras y 18 de 36 en el de contenido del usuario. Se devolvió H-008 a corrección dentro de la misma sesión. Evidencia: `progress/review_H-008.md`.
- Se encargó al implementador corregir los tres índices y la errata junto a la figura 3 del manual de sistema, y reabrir ambos documentos en Word para comprobar los destinos. Se confirmó la corrección de `AGENTS.md` sobre el remoto `origin`; la verificación de los índices sigue pendiente.
- Se corrigieron 34 números de página y la errata «diseño conceptual». El implementador reabrió ambos archivos en Word y verificó 61 números de página y 8 vínculos sin desajustes; `init.ps1` y las dos suites pasaron. Se solicitó la segunda revisión independiente.
- La segunda revisión confirmó los tres criterios de aceptación y verificó de forma independiente los 61 números de página y 8 vínculos de ambos manuales en Word. `init.ps1` y las dos suites pasaron. Se cerró la sesión y H-008 quedó `done`. Evidencia: `progress/review_H-008.md`.

## 2026-12-04 — Desbloqueo de H-005 y H-006

- Se inició la validación del proyecto Unity desde una copia limpia, sin generar un ejecutable de Windows. `init.ps1 -RequireUnity` y las dos suites pasaron; todavía falta la verificación en el Editor.
- Unity importó 58 paquetes, compiló el código y abrió las tres escenas habilitadas sin scripts ni prefabs faltantes. Se verificó el avatar humanoide. La prueba identificó un include de TextMesh Pro y su `.meta` ausentes en el proyecto; se recuperaron del paquete oficial en la copia de validación. El siguiente paso es incorporarlos en la fuente y repetir la importación. Evidencia: `progress/preflight_H-005.md`.
- Se incorporaron `TMPro_Mobile.cginc` y su `.meta` al proyecto y se repitió la prueba en una copia limpia con el FBX y su `.meta` externos. Unity 6000.5.8f1 importó, compiló y abrió las tres escenas sin scripts ni prefabs faltantes; `init.ps1 -RequireUnity` y las dos suites pasaron. Se desbloqueó y abrió H-005. H-006 ahora depende solo de su cierre.
- Se implementó la calibración persistente en Captura. El banco de Unity, con tramas sintéticas y dos procesos independientes, verificó el montaje de 30°, dos ejes de movimiento y la recuperación tras reiniciar, con error máximo de 0,575°. `init.ps1 -RequireUnity` y las dos suites pasaron. Se solicitó revisión independiente; el banco físico sigue pendiente. Evidencia: `progress/impl_H-005.md`.
- Se inició la preparación del banco físico aislado para el sensor #4. La prueba tendrá una fase para guardar la calibración y otra para comprobar su recuperación tras reiniciar Unity, con las preferencias del usuario separadas.
- La primera revisión independiente reprodujo la persistencia tras reiniciar, pero no aprobó el cierre. Falta el banco físico y hay tres hallazgos de código: guardado durante movimiento, atenuación de giros verticales lentos y pérdida del neutro temporal al recargar un vínculo sin cambios. Evidencia: `progress/review_H-005.md`.
- El implementador corrigió los tres hallazgos y reprodujo Guardar y Recuperar en dos procesos de Unity. Se compiló, sin abrir COM3, el banco físico aislado del #4 en `C:\Semillero-local\H5-fis`. Se solicitó una nueva revisión de código y queda pendiente ejecutar el ensayo físico.
- La segunda revisión aprobó las tres correcciones de código y reprodujo el banco sintético en dos procesos. Comprobó la preparación del verificador físico sin abrir COM3. H-005 no se cierra hasta medir el comportamiento del #4 con el montaje a 30° y verificar el neutro tras reiniciar.
- Con el #4 alineado se abrió COM3 para el control físico. La adquisición se detuvo antes de calibrar porque el umbral individual de 0,5°/s no admitió el ruido del giroscopio: 252 de 481 tramas lo cumplieron en 8 s, con aceleración de 1,009–1,027 g. Se guardó `reposo-diagnostico.csv` en `C:\Semillero-local\H5-fis\Guardar` para reproducir el caso.
- Se repitió la lectura directa del #4 por COM3: 601 tramas en 10 s, con movimiento al comienzo y una ventana continua máxima de solo 0,015 s por debajo del límite anterior. No se guardó calibración. La segunda captura queda en `C:\Semillero-local\H5-fis\Guardar\reposo-reintento.csv`.
- Un nuevo reintento por COM3 recibió 721 tramas en 12 s. El máximo de reposo continuo con la regla anterior fue de 0,016 s, frente a los 0,65 s exigidos. Se conservó `reposo-20261204-124855.csv`; no se inició el guardado en Unity.
- La detección de reposo por ventana pasó Guardar, Recuperar y la reproducción del CSV real: 368 ventanas elegibles con la muestra original y ninguna al añadir un giro sostenido de 1°/s. Evidencia: `C:\Semillero-local\H5-Q01`.
- El primer control físico con la nueva regla se interrumpió al desaparecer COM3. En el reintento se completaron Guardar y Recuperar con el montaje alineado. El segundo proceso recuperó la referencia exacta sin **C**, pero el neutro mundial de `Hips` cambió 18,92°. Evidencia: `C:\Semillero-local\H5-fis2`.
- En una captura aparte, el cambio de montaje seguido de **C** dejó el neutro del avatar dentro de 0,17°. La orientación del sensor cambió 136,52° y la dirección de la gravedad 99,15°. El aviso `PASS montaje` no verificaba cercanía a 30°; el ensayo físico a 30° sigue pendiente. Evidencia: `C:\Semillero-local\H5-fis2\Montaje`.
- Se archivó esa captura en `C:\Semillero-local\H5-fis2\Montaje-previo-*` y se inició una nueva fase `Montaje`. Unity guardó la referencia alineada por COM3 y espera el remontaje con una guía de 30°.
- El segundo remontaje conservó el neutro del avatar dentro de 0,69° tras recalibrar. El cambio de gravedad fue de 44,14° y el cambio de orientación estimada de 45,39°. Queda pendiente ajustar y comprobar la inclinación de 30° antes de los giros y el reinicio. Evidencia: `C:\Semillero-local\H5-fis2\Montaje\muestras.csv`.
- Tras el siguiente ajuste, la lectura directa por COM3 dio 56,05° respecto a la referencia alineada en 181 tramas del tramo final. No se recalibró. Evidencia: `C:\Semillero-local\H5-fis2\Montaje\inclinacion-20261204-140155.csv`.
- Se preparó el checkpoint para trasladar la sesión a otro equipo. H-005 queda abierta por la prueba física a 30° y la comparación del neutro tras el reinicio; H-006 sigue bloqueada y el build de Windows sigue en pausa. Instrucciones: `docs/traslado-unity.md`.

## 2026-12-05 — H-005 aplazada; inicio de H-006

- El usuario indicó que el sensor #4 no está disponible y que la calibración física se retomará solo cuando él lo indique. H-005 queda bloqueada por esa verificación, que no impide avanzar con el selector de ejercicio H-006. Pasaron el preflight estático de Unity y las dos suites del arnés.
- Se cerró H-006 tras la revisión independiente y `init.ps1 -RequireUnity` en verde. En Play Mode, Captura aplicó los seis slots y recuperó la última selección, las MAC y los mapas editados; Comparación usó la referencia CSV del perfil. El botón de ejes guarda para el modo activo y vuelve a Captura. Evidencia: `progress/review_H-006.md`. La prueba física del #4 sigue aplazada.

## 2026-12-05 - Catalogo de entrenamiento y retiro del pedaleo (H-009)

- El usuario pidió orientar la aplicación al entrenamiento con pesas y a variantes de calistenia, y retirar el pedaleo heredado de otra base de código. Se abrió H-009 y se verificó el entorno con init.ps1 -RequireUnity.
- Implementación: catálogo de banca plana, banca inclinada y press de hombros de pie en Empuje, sentadilla y peso muerto. La composición entrega el perfil a Captura y Comparación sin condicionar por nombre. Sin carga externa es una condición de sesión. Se retiraron el calculador de bicicleta, los controles de pedaleo, las métricas no angulares del analizador y sus ejemplos.
- La primera revisión rechazó dos hallazgos: el analizador había dejado de aceptar grabaciones válidas de una muestra y el catálogo admitía referencias con solo cabecera. Se corrigieron y se añadieron pruebas de regresión.
- La revisión final aprobó H-009. Pasaron el banco de Unity en copia limpia, la suite del analizador con fuente y auxiliar recompilado y init.ps1 -RequireUnity. Sin hardware, sin build distribuible. Evidencia: progress/review_H-009.md.
- Los manuales DOCX se conservaron sin cambios porque no hay Word ni LibreOffice para verificar paginación e índices. La prueba física del #4 sigue aplazada.

## 2026-12-06 — Cierre de H-012

- Se priorizó la revisión de captura sin telemetría. La revisión independiente aprobó H-012: Unity rechazó el inicio con una MAC sin asignar, grabó con una lectura reciente y guardó las seis muestras válidas al simular la pérdida total. El preflight pasó. Evidencia: `progress/review_H-012.md`.
- H-010 y H-011 ya tienen implementación y pruebas; falta su revisión independiente. H-005 sigue aplazada y el distribuible de Windows permanece en pausa.

## 2026-12-06 — Revisión de H-010

- La revisión independiente reprodujo el 100 % del caso de cadera en ambos órdenes, confirmó el soporte bilateral y legado y verificó la visualización en Unity. H-010 quedó bloqueada porque el promedio derivado convierte valores booleanos `True`/`False` en ángulos. Evidencia: `progress/review_H-010.md`.

## 2026-12-06 — Cierre de H-010

- El analizador conserva los valores angulares como texto hasta validarlos, también cuando pandas lee un CSV largo por bloques. La revisión final confirmó que los datos inválidos no emiten puntajes, que el promedio válido cuenta una vez y que los archivos anteriores compatibles siguen funcionando. Pasaron el preflight, la suite fuente y las pruebas focalizadas del auxiliar. Evidencia: `progress/review_H-010.md`.

## 2026-12-06 — Cierre de H-011

- La revisión independiente confirmó que únicamente cambiaron los dos codos de la referencia sintética de banca plana. Unity recuperó el perfil tras reiniciar, precargó y analizó el CSV corregido. Pasaron el preflight y las suites del analizador y de Unity. Las grabaciones compatibles conservaron sus ángulos. Evidencia: `progress/review_H-011.md`.

## 2026-12-06 — Cierre de H-013

- Se documentó el flujo de MoCap y se enlazó Captura con Comparación mediante **Comparar esta sesión**. La revisión independiente verificó la transferencia del CSV exacto y de su perfil, la selección manual desde Inicio, el bloqueo durante el cierre de vídeo y el foco por teclado. Pasaron el preflight, el banco de Unity y la suite del analizador. Los casos de disposición 32:9 y de deselección explícita de un archivo se registraron como mejoras posteriores. Evidencia: `progress/review_H-013.md`.

## 2026-12-06 — Cierre de H-014

- Se corrigieron el solapamiento a 32:9 en Captura, la alineación de las etiquetas de ejes y la deselección de ambos CSV. La revisión independiente repitió el banco, el preflight y la suite del analizador. El solapamiento previo de los selectores en la escena de Comparación a 32:9 queda registrado por separado. Evidencia: `progress/review_H-014.md`.

## 2026-12-06 — Cierre de H-015

- Se adaptaron dos prácticas de Tailr: CI en Windows que ejecuta el preflight base y revisión con evidencia por criterio y por área. `init.ps1` exige criterios de aceptación no vacíos. La revisión reprodujo el comando de CI en una copia aislada, confirmó el rechazo de criterios inválidos y comprobó que los fallos de la suite llegan al código de salida. Falta la primera ejecución en GitHub Actions tras publicar el workflow. Evidencia: `progress/review_H-015.md`.

## 2026-12-06 — Cierre de H-016

- Comparación adoptó la identidad **Estudio de movimiento**, con dos filas de archivos y resultados de similitud angular por articulación. La revisión comprobó geometría y render en tres resoluciones, interacción a 640 × 480, precarga desde Captura, selección manual y DTW real. Se limpiaron dos claves duplicadas y se verificó el foco en Unity aislado tras el ajuste. Pasaron el preflight, el banco de Unity y la suite del analizador. Evidencia: `progress/review_H-016.md` y `progress/impl_H-016.md`.

## 2026-12-07 — Cierre de H-021

- Inicio adoptó la identidad **Estudio de movimiento**. El ejercicio y la familia encabezan la vista; **Preparar captura** es la acción principal y **Comparar archivos** conserva la entrada manual. La revisión independiente reprodujo el banco con persistencia tras reiniciar, foco, listas y navegación a 640 × 480, 1536 × 864 y 3840 × 1080 efectivos. Se retiraron las cachés de las copias de prueba y se conservaron las evidencias. H-022 queda pendiente. Evidencia: `progress/review_H-021.md`.

## 2026-12-07 — Cierre de H-022

- Preparación y Captura adoptaron **Estudio de movimiento**: configuración ordenada, avatar despejado, señal y guardado visibles, y acceso al CSV recién guardado desde **Comparar esta sesión**. La revisión independiente repitió el recorrido con telemetría sintética en tres resoluciones efectivas. Los atajos **1–4** funcionaron con **Grabar** enfocado y no interfirieron con la navegación, el puerto, las MAC ni los ejes. Pasaron el preflight y el banco; se retiraron las cachés de prueba conservando los logs, las capturas y los CSV. Evidencia: `progress/review_H-022.md`.

## 2026-12-07 — Cierre de H-017

- `Tesis Unity/Documentacion` quedó con las dos guías vigentes y se archivaron once notas en `references/unity-legacy`. Se conservaron los cinco auxiliares de `codigos python` tras comprobar sus consumidores y se documentó la preparación del codificador de vídeo. La revisión independiente reprodujo el preflight, el banco de Unity y las pruebas de DTW y vídeo con datos sintéticos, tanto desde fuente como con auxiliares empaquetados. Evidencia: `progress/review_H-017.md`.

## 2026-12-07 — Marca SINCO y bloqueo de H-020

- Inicio ya muestra **SINCO / Estudio de movimiento**. La revisión independiente verificó la marca, la persistencia y el recorrido de captura y comparación en una copia aislada; la identidad de almacenamiento no cambió. El renombre de GitHub requiere permiso de administración. El de la carpeta local devolvió `WinError 32` con Unity cerrado y la sesión de trabajo fuera de la carpeta; la ruta y `origin` siguen intactos. Evidencia: `progress/review_H-020.md`.

## 2026-12-08 — Cierre de H-018

- Se consolidaron la guía de usuario, la guía técnica y la referencia CSV/DTW; el índice de manuales distingue el material histórico de las fuentes actuales. Pasaron la importación y el recorrido sin sensores en Unity aislado, la suite DTW desde fuente y el preflight. La revisión comprobó comandos y enlaces. El contrato CSV aclara que las filas no guardan el estado de la señal por sensor. Evidencia: `progress/impl_H-018.md` y `progress/review_H-018.md`.

## 2026-12-08 — Cierre de H-023

- SINCO conserva el COM elegido, permite reintentar y distingue un puerto abierto que espera tramas válidas de la señal parcial o completa. Preparación marca segmentos sin señal y MAC duplicadas. La revisión independiente reprodujo el cierre demorado entre escenas, el rechazo de tramas inválidas y la entrega del CSV guardado a Comparación. Pasaron las tres resoluciones, el montaje sintético y la suite DTW. La recuperación con el receptor físico queda por verificar. Evidencia: `progress/review_H-023.md`.

## 2026-12-08 — Cierre de H-024

- Comparación mantiene la interfaz activa mientras ejecuta el análisis, identifica los archivos que requieren corrección y conserva ambas selecciones tras cancelar o fallar. El banco de Unity en tres resoluciones comprobó el cierre del auxiliar y su trabajador, el reintento con DTW real y el descarte de un resultado que había terminado justo antes de volver a Inicio. Pasaron el preflight y la revisión independiente. Evidencia: `progress/review_H-024.md`.

## 2026-12-09 — Cierre de H-025

- Captura ofrece **Calibrar montaje (C)** con ayuda y resultado visible. Ajustar ejes permite descartar el borrador completo y devolver el foco a su origen sin modificar los mapas activos ni las preferencias. Preparación explica cómo identificar el puerto y los sensores; Resultados explica el parecido angular. Pasaron el preflight, el montaje sintético y el banco a tres resoluciones, incluidas las regresiones H-023 y H-024. Evidencia: `progress/review_H-025.md`.

## 2026-12-09 — Cierre de H-019

- El README de SINCO documenta el arranque desde una copia limpia, la demo sin sensores y el recorrido con hardware. Se verificaron los comandos y 25 enlaces relativos; la comparación del ejemplo de banca consigo mismo dio 100 % y el banco de Unity pasó en una copia aislada. Evidencia: `progress/review_H-019.md`.

## 2026-12-10 — Cierre de H-005 con alcance ajustado

- Se retiró a petición del usuario el ensayo instrumentado de montaje a 30° y medición del neutro. El montaje del #4 en una persona guardó su referencia de Cadera; el usuario confirmó visualmente la respuesta a las inclinaciones y el retorno al neutro tras reiniciar sin recalibrar. Los criterios de persistencia e independencia de mapas tienen evidencia sintética; las mediciones físicas incompletas se conservan como evidencia histórica. El ajuste de lectura usado en COM5 solo se probó en una copia aislada. Evidencia: `progress/current.md` y `progress/review_H-005.md`.

## 2026-12-10 — Lectura serie en Windows (H-026)

- Se incorporó al código de SINCO la lectura acotada de bytes ASCII que resolvió el fallo del CP210x. El banco de Captura pasó en tres resoluciones. En otra copia de Unity, el sensor #4 transmitió por COM5, se guardó un CSV con 119 muestras y se recuperó la señal tras reabrir el puerto. Evidencia: `progress/impl_H-026.md` y `progress/review_H-026.md`.

## 2026-12-10 — Calidad de captura (H-027)

- Cada toma fija los sensores con señal reciente y solo exporta ángulos respaldados por sus segmentos. Una pérdida de señal u orientación, o una pausa de muestreo, deja el tramo anterior con un diagnóstico visible. Las tomas de solo telemetría conservan su CSV sin ofrecer Comparar. Pasaron perfiles, reinicio, Captura a tres resoluciones y la regresión DTW con archivos legados. La pérdida parcial y la pausa se ensayaron con telemetría simulada. Evidencia: `progress/impl_H-027.md` y `progress/review_H-027.md`.

## 2026-12-10 — Interpretación de la similitud angular (H-028)

- Resultados y el PNG consolidado informan cobertura y duración junto al porcentaje DTW. El reporte identifica series ausentes y distingue el promedio de cadera de las series por lado. El banco de Unity comprobó un 100 % angular con 1 de 4 series y duraciones de 2 y 20 s; pasó en tres resoluciones. Se conservan la fórmula y el contrato JSON. Evidencia: `progress/impl_H-028.md` y `progress/review_H-028.md`.

## 2026-12-11 — Guardado y rendimiento de la captura CSV (H-029)

- La captura conserva las muestras en bloques numéricos y el guardado escribe y publica el CSV completo en segundo plano. Unity verificó un fallo de escritura, el reintento con los mismos datos, la detección de un CSV retirado y restaurado, y el traspaso a Comparación. El banco de escritorio de Captura pasó a tres resoluciones. Evidencia: `progress/impl_H-029.md` y `progress/review_H-029.md`.

## 2026-12-11 — Preparar un clon para desarrollo (H-030)

- El inventario documenta los recursos externos y `preparar_desarrollo.ps1` restaura el avatar original y su `.meta` desde una copia autorizada. Un clon importó el avatar y abrió las tres escenas en Unity; se retiraron las copias temporales. Evidencia: `progress/impl_H-030.md` y `progress/review_H-030.md`.

## 2026-12-11 — Candidato de instalación para Windows x64 (H-031)

- En `799f731` se corrigió la resolución de `tar.exe` del arnés y [CI pasó](https://github.com/Cmouthong/Semillero/actions/runs/48849506142). El candidato local 0.1.0-beta.1 incluye el Player y DTW autónomo; el banco comprobó instalación por usuario, actualización y conservación de datos al desinstalar. El Player de ensayo recorrió captura simulada y comparación. El instalador y su checksum quedaron fuera del repositorio, en `C:\MoCap\Entregas\SINCO-0.1.0-beta.1`. Evidencia: `progress/impl_H-031.md` y `progress/review_H-031.md`.
- Se publicó [v0.1.0-beta.1](https://github.com/Cmouthong/Semillero/releases/tag/v0.1.0-beta.1) como versión preliminar, con el instalador y su checksum. Se verificó el SHA-256 que devuelve GitHub. El tag apunta a `2b7cae2`, con [CI aprobado](https://github.com/Cmouthong/Semillero/actions/runs/48860935133).

## Licencia MIT y versión preliminar 0.1.0-beta.2

- El código y la documentación propios de SINCO se publicaron bajo MIT. [v0.1.0-beta.2](https://github.com/Cmouthong/Semillero/releases/tag/v0.1.0-beta.2) instala una copia del texto MIT; se verificaron el analizador, la actualización desde beta.1, la desinstalación y la conservación por huella de dos CSV y cuatro PNG. El SHA-256 remoto coincide con `SHA256SUMS.txt`. El tag apunta a `9bf17f4`, con [CI aprobado](https://github.com/Cmouthong/Semillero/actions/runs/48862953577).

## 2026-12-12 — Decodificación de telemetría y banco serie (H-032)

- El banco sustituye la enumeración, apertura, lectura y cierre del puerto a través de un punto de prueba explícito. `Conexion.cs` conserva el hilo, la reconstrucción de tramas y la fusión; el parser independiente conserva los formatos JSON y CSV. Pasaron las pruebas sin escena, perfiles, reinicio y Captura simulada a tres resoluciones. Se eliminaron las copias temporales de Unity. Evidencia: `progress/impl_H-032.md` y `progress/review_H-032.md`.

## 2026-12-12 — Ejecución DTW fuera de la vista (H-033)

- Comparación presenta un resultado estructurado de un trabajador que puede ejecutarse sin escena. Se verificaron el respaldo Python, cancelación y limpieza, errores de archivo y el traspaso desde Captura. La referencia embebida queda dentro de su temporal. Pasaron .NET, el banco de Unity a tres resoluciones y la suite Python. Evidencia: `progress/impl_H-033.md` y `progress/review_H-033.md`.

## 2026-12-12 — Trabajo por fotograma en Captura (H-034)

- Captura conserva la normalización de las MAC y reutiliza los textos de señal, puerto y guardado mientras su estado no cambie. En dos rondas con telemetría simulada, la mediana del tramo de presentación bajó de 16,1–17,7 a 8,4 µs por fotograma. Pasó el banco de Captura en tres resoluciones. Evidencia: `progress/impl_H-034.md` y `progress/review_H-034.md`.

## 2026-12-12 — Cálculo DTW independiente en Python (H-035)

- `calcular_dtw.py` recibe los datos de ambas sesiones y devuelve la similitud, el MAE, la cobertura y los datos para el informe, sin leer archivos ni cargar Matplotlib. La CLI conserva los mensajes, JSON y PNG. Pasaron la suite de fuente y el auxiliar autónomo; el callback de desarrollo Win64 copió los dos scripts y se comprobó el respaldo desde esa salida. Evidencia: `progress/impl_H-035.md` y `progress/review_H-035.md`.

## 2026-12-12 — Línea base de calidad y usabilidad (H-036)

- La referencia de ambos planes es `829b1f4`. Pasaron las pruebas directas y el banco de Unity: captura nominal, corte por pérdida, reintento byte a byte y comparación de 100 % con cobertura de 1 de 4. Se registraron 21 capturas y el foco en tres tamaños. Se corrigió la copia de módulos Python en la prueba sin escena y se retiraron los temporales. Evidencia: `progress/impl_H-036.md` y `progress/review_H-036.md`.

## 2026-12-12 — Continuidad y corte de la toma (H-037)

- `ContinuidadToma` decide si se continúa o se recorta la toma con los relojes y lecturas que le entrega el grabador. Pasaron las pruebas sin escena del límite de 250 ms y las pérdidas de señal y orientación, y el banco de Captura en tres tamaños conservó las columnas, el tramo válido, el reintento y el traspaso exacto a Comparación. Evidencia: `progress/impl_H-037.md` y `progress/review_H-037.md`.

## 2026-12-12 — Señal actual y última toma (H-038)

- Preparación separa el receptor de los sensores y enfoca la primera asignación sin señal sin modificar el borrador. Captura separa la señal actual del estado de la toma y destaca la acción correspondiente. Pasó el banco en tres tamaños con 0, 1, 5 y 6 sensores, recuperación, reintento y traspaso exacto a Comparación. Evidencia: `progress/impl_H-038.md` y `progress/review_H-038.md`.

## 2026-12-13 — Línea base de Captura con seis nodos simulados (H-039)

- Dos Players de ensayo guardaron tomas de 60 s y aceptaron 21.600 tramas cada uno tras el drenaje, sin descartes de cola ni rechazos. La latencia p95 de lectura a pose fue 15,77 y 16,15 ms; el p95 de fotograma fue 16,75 y 16,78 ms. Se documentaron memoria, sobrescrituras antes de pose y presupuestos para H-040. Evidencia: `progress/impl_H-039.md` y `progress/review_H-039.md`.

## 2026-12-13 — Frontera de intervalo y vigencia (H-040)

- `PoliticaIntervaloMuestra` concentra la regla de timestamp y llegada sin dependencias de Unity; `Conexion` conserva el estado por MAC. La equivalencia con la regla anterior no mostró diferencias en 200.000 eventos, las cinco pruebas de puerto y tres tamaños siguieron verdes, y dos tomas con la carga de H-039 cumplieron los presupuestos. El ensayo de sesiones largas caracterizó la pérdida de precisión del timestamp desde unas 4,66 h y el escalón del cruce de `uint`, sin cambiar el protocolo. Evidencia: `progress/impl_H-040.md` y `progress/review_H-040.md`.
## 2026-12-13 — Tarjetas de sensores y detalle (H-041)

- Captura antepone nombre y estado de cada segmento. Detalles del sensor muestra MAC, cuaterniones y temperatura, se abre con Enter y devuelve el foco a la tarjeta al cerrarse. Pasaron el montaje, el foco, la continuidad y el traspaso del CSV a Comparación en tres tamaños con telemetría simulada. Evidencia: `progress/impl_H-041.md` y `progress/review_H-041.md`.

## 2026-12-13 — Nombre y procedencia de los CSV (H-042)

- Comparación separa el nombre y la ubicación de cada CSV, muestra su procedencia y conserva el valor original al copiar. Escape recupera la ruta y su procedencia. Pasaron la edición, los avisos por fila, el foco y la precarga exacta desde Captura en tres tamaños. Se verificaron selección y cancelación con ambos diálogos nativos en Player Windows x64. Evidencia: `progress/impl_H-042.md` y `progress/review_H-042.md`.

## 2026-12-13 — Resumen fijo de Resultados (H-043)

- Resultados muestra similitud angular, cobertura, ambas duraciones y procedencia sin desplazar. A 640 × 480 se verificaron 100 % con 1 de 4 series y las duraciones inferiores a 0,01 s. El informe conserva las series omitidas y los PNG siguen disponibles. Pasaron los tres tamaños y el auxiliar publicado en beta.2 sin cambios al contrato DTW. Evidencia: `progress/impl_H-043.md` y `progress/review_H-043.md`.

## 2026-12-13 — Disposición compacta, teclado y contraste (H-044)

- Modo de pantalla queda fuera del informe desplazable. Inicio, Preparación, Captura y Comparación pasaron el banco de disposición, foco y contraste en tres tamaños. El detalle devuelve el foco a su tarjeta. El Player Windows x64 pasó F11 y ambos selectores nativos al 125 % de escalado efectivo. Evidencia: `progress/impl_H-044.md` y `progress/review_H-044.md`.

## 2026-12-14 — Variante de ejercicio por datos (H-045)

- **Descenso con apoyo** apareció en Inicio, aplicó sus seis slots en Captura y precargó su CSV sintético en Comparación. Resultados mostró 100 % de similitud angular con 2 de 3 series. Pasaron la navegación, la configuración manual y la persistencia de asignaciones; **Sin carga externa** siguió siendo una condición de sesión. El perfil quedó fuera del catálogo y sus fixtures se conservan únicamente para pruebas. Evidencia: `progress/impl_H-045.md` y `progress/review_H-045.md`.

## 2026-12-14 — Demostración sin sensores desde Inicio (H-046)

- **Probar sin sensores** abre dos CSV sintéticos de banca incluidos en el Player Windows x64 e identifica ambos como demostración. Resultados mostró 76,60 % con 4 de 4 series. **Comparar archivos** vuelve a usar la selección vigente; el perfil, las preferencias y los CSV existentes se conservaron. Pasaron Inicio y teclado en tres tamaños y el banco general en copia nueva. La revisión reprodujo en la base el falso positivo de Captura cuando el banco se ejecuta con registros previos. Evidencia: `progress/impl_H-046.md` y `progress/review_H-046.md`.

## 2026-12-14 — Instalación y datos en Windows limpio (H-048)

- En una VM Windows 10 LTSC x64 con cuenta estándar, beta.2 se actualizó a la candidata beta.3 sin elevación. El Player abrió Inicio, Captura y Comparación, seleccionó los CSV homónimos con ambos diálogos nativos y analizó el CSV legado sin Python: 100 % en 2 de 2 series. Al desinstalar se conservaron los ajustes testigo y siguieron legibles el CSV y los seis PNG. La candidata no se publicó. Evidencia: `progress/impl_H-048.md` y `progress/review_H-048.md`.

## 2026-12-14 — Captura física y pérdida selectiva (H-049)

- En el Player Windows x64 aislado, tres nodos físicos en COM5 completaron una toma nominal de 59,972 s en configuración manual. Apagar Cadera mantuvo la señal de los otros dos y guardó 19,435 s con el motivo y las 12 columnas originales. Cadera volvió sin reintentar el puerto; el CSV exacto pasó a Comparación y produjo 89,48 % de similitud angular en 2 de 2 series. Se guardó otra toma con los tres nodos. Evidencia: `progress/impl_H-049.md`, `progress/impl_H-049-build.md` y `progress/review_H-049.md`.

## 2026-12-14 — Protocolo de precisión angular (H-050)

- Quedó definido el banco de codo izquierdo con encoder de referencia, sincronización por fila, tres montajes y criterios de error, repetibilidad, deriva y cobertura. La revisión aprobó la validación de extremos por ciclo y el acta firmada antes de medir. No se ejecutó el ensayo físico. Protocolo: `docs/protocolo-precision-angular.md`; revisión: `progress/review_H-050.md`.

## 2026-12-14 — Captura parcial con un perfil (H-051)

- **Continuar con N de M** mantiene el perfil y permite grabar con los sensores disponibles. Preparación distingue slots sin asignar de errores de MAC. El banco simulado verificó 0, 1, 3 y 6 nodos en tres tamaños, además del montaje. Con tres nodos, la toma de banca conservó su referencia y el CSV exacto llegó a Comparación con cobertura de 2 de 4. Evidencia: `progress/impl_H-051.md` y `progress/review_H-051.md`.

## 2026-12-15 — Precisión de los timestamps del receptor (H-052)

- SINCO resta los timestamps `uint` en milisegundos antes de convertir el intervalo a segundos. Pasaron 8 y 24 horas sintéticas, el cruce del contador, desorden, reinicio evidente, tramas legadas y el banco de Captura en tres tamaños. No hubo cambios de firmware, protocolo ni CSV. Evidencia: `progress/impl_H-052.md` y `progress/review_H-052.md`.

## 2026-12-15 — Diagnóstico por toma (H-053)

- Al guardar un CSV, SINCO publica un diagnóstico JSON con la ventana observada, el puerto, las tramas aceptadas por sensor, los descartes y el motivo. Pasaron corte selectivo, reintento, colisiones y el traspaso exacto a Comparación, incluido un fallo de publicación del JSON. El Player aceptó 21.600 tramas por toma sin descartes ni rechazos; la evidencia registra el exceso puntual de reemplazos antes de pose en un segmento. Evidencia: `progress/impl_H-053.md` y `progress/review_H-053.md`.

## 2026-12-16 - Consolidación del arnés (H-054)

- Las entradas y los roles remiten al [ciclo único](../docs/harness.md#ciclo-de-una-feature). Se separaron las notas históricas del banco y los criterios actuales por dispositivo. El clon sin skills locales pasó las tres suites del arnés y la revisión comprobó 145 referencias internas. [Implementación](impl_H-054.md) · [Revisión aprobada](review_H-054.md).

## 2026-12-16 - Selección de skills por tarea, rol y riesgo (H-055)

- El líder registra el riesgo y las ayudas antes de delegar. La [política](../docs/agents/skill-routing.md) incluye alternativas manuales y criterios para elevar el nivel. Se recorrieron casos R0–R4 y colisiones de nombres en un clon sin skills locales. [Implementación](impl_H-055.md) · [Revisión aprobada](review_H-055.md).

## 2026-12-16 - Catálogo reproducible de skills (H-056)

- En un clon de `5f77169` con la entrega superpuesta, `powershell -NoProfile -File scripts/skills.ps1 -Modo Preparar` desde cero, `Verificar` y repetir `Preparar` sin `-Raiz` comprobaron 313 archivos por ejecución. En OpenCode v2.4.5, `GET /api/skill` con `location[directory]` del clon registró 111 ID `sinco-*`; los 111 campos `path` coincidieron con el inventario, incluidas las cuatro variantes de `tdd` y `teach`. No se ejecutaron las instrucciones. [Guía](../docs/agents/skills.md) · [Implementación](impl_H-056.md) · [Revisión aprobada](review_H-056.md).

## 2026-12-16 - Especificaciones y GitHub Flow (H-057)

- [Contribuir](../CONTRIBUTING.md) enlaza las plantillas de incidencias y PR. El [arnés](../docs/harness.md) distingue cierre local, integración y CI. Se comprobaron las rutas directa, funcional y externa, la respuesta ante CI fallida y 121 referencias locales en un clon aislado. [Implementación](impl_H-057.md) · [Revisión aprobada](review_H-057.md).

## 2026-12-16 - Controles automáticos de calidad (H-058)

- El arnés rechaza IDs inválidos y bloqueos sin causa. La CI añade referencias de ejercicios y continuidad C# sin Editor. En copias aisladas se detectaron un CSV ausente, una columna incorrecta y una regresión en el límite de 250 ms. Pasaron cinco suites y el preflight estático de Unity. [Implementación](impl_H-058.md) · [Revisión aprobada](review_H-058.md).

## 2026-12-16 - Primera retrospectiva H-054–H-058 (H-059)

- Sin acción anterior. Los [informes del tramo](../docs/wiki/lecciones-del-arnes.md) muestran comprobaciones de enlaces repetidas. Se incorporó `python -B tests/verificar_wiki.py` a CI para comprobar rutas, anclas e índice. [Implementación](impl_H-059.md) · [Revisión aprobada](review_H-059.md).
- En el próximo corte (5–10 entregas o antes por incidente o release), el líder contrastará los informes de cambios de la wiki con la CI: ¿bastó el comando común sin rehacer scripts de navegación? Si no hubo cambios, el efecto queda sin medir. La pertinencia de las fuentes sigue requiriendo lectura.

## 2026-12-16 - Evaluación arquitectónica y prioridades deportivas (H-060)

- Revisión `a21712d` leída sin ejecutar Unity, hardware ni usuarios. La deuda principal es el coste de cambiar: contrato de sesión/análisis duplicado entre C# y Python, lógica C# pura sin compilar ni probar en CI, y UI híbrida escena+código con monolitos. Se priorizaron H-061 (habilitador de contrato y pruebas puras), H-062 (primera funcionalidad deportiva: repeticiones, fases y tempo), H-063 (ROM y simetría), H-067 (UI/preferencias), H-064 (historial), H-066 (informe) y H-065 (objetivos por perfil, condicionado a H-047/H-050). [Evaluación](../docs/evaluacion-arquitectura.md) · [Síntesis](../docs/wiki/salud-arquitectonica.md) · [Implementación](impl_H-060.md) · [Revisión aprobada](review_H-060.md).

## 2026-12-16 - Contrato de sesión y lógica pura C# (H-061)

- Se fijó el [contrato v1](../docs/contrato-sesion.md) y se amplió la CI sin Editor para probar cabeceras, plan angular, perfiles, continuidad y compatibilidad del escritor C# con el lector Python. El banco aislado de Unity comprobó perfiles, reinicio, guardado y diagnóstico sobre el candidato corregido. [Implementación y evidencia](impl_H-061.md) · [Revisión aprobada](review_H-061.md).
- La primera revisión distinguió entre un CSV válido de Captura y un par comparable. Probar dos tomas distintas y una toma de solo telemetría detecta incompatibilidades que pasan al comparar cada CSV consigo mismo. La revisión también conservó la salida parcial de perfiles inválidos y evitó trabajo adicional por fotograma en Preparación.

## 2026-12-16 - Repeticiones, fases y tempo (H-062)

- Los cinco perfiles de fuerza declaran su serie principal y sus fases. Resultados muestra los ciclos completos y sus tiempos cuando hay cobertura. El respaldo Python y el auxiliar nuevo producen las métricas; el anterior conserva la comparación DTW y muestra que no hay métricas. [Implementación y banco aislado](impl_H-062.md) · [Revisión aprobada](review_H-062.md).
- Probar el mismo CSV desbordado en ambos lectores detectó que DTW y el segmentador podían interpretar columnas distintas. La regresión compara la salida base y exige cobertura insuficiente sin conteo. El banco necesitó un `PATH` de ensayo con un solo `python.exe` para empaquetar su fixture.

## 2026-12-16 - Rango de movimiento y diferencia bilateral (H-063)

- Cada repetición completa de H-062 publica el mínimo, el máximo y la amplitud de la serie principal y de sus pares bilaterales, además de la diferencia media por muestra cuando ambos lados tienen señal. Los límites inclusivos, el DTW y el tempo no cambian; una serie ausente o inválida se informa con su cobertura y sin inventar valores. [Implementación y banco aislado](impl_H-063.md) · [Revisión aprobada](review_H-063.md).
- La revisión exigió tres rondas sobre el lector de Resultados: rechazar JSON mal formado, descartar recuentos y rangos imposibles para el ciclo y bloquear miembros ajenos al esquema. La cota bilateral usa los extremos observados divididos por las filas para no aceptar una diferencia nula con rangos distintos.

## 2026-12-16 - Historial local y evolución por perfil (H-064)

- Inicio permite contrastar similitud, repeticiones y rango de movimiento por fecha y perfil. Las fichas recuperan el índice; los CSV legados y los archivos ausentes o ilegibles conservan los datos disponibles. En Unity aislado pasaron los tres tamaños y el guardado y análisis de una captura simulada sin modificar los originales al consultar. [Implementación y bancos finales](impl_H-064.md#banco-final) · [Revisión independiente](review_H-064.md#cuarta-revisión-independiente--veredicto-de-código).

## 2026-12-16 - Retrospectiva H-060–H-064

- El comando común de H-059 bastó para los cambios de navegación de [H-061](impl_H-061.md) y H-064, sin rehacer scripts de enlaces. Se mantiene la comprobación de la wiki en CI.
- Las revisiones de [H-063](review_H-063.md) y [H-064](review_H-064.md) necesitaron varias rondas para separar entradas legadas válidas de entradas dañadas. En el próximo cambio de lector, el líder incluirá en el encargo un caso legado realista y su variante dañada que conserve la cabecera. En el siguiente corte comprobará en los informes si ambos casos se ejecutaron antes de la primera revisión.

## 2026-12-17 - Guía angular configurable en Captura (H-065)

- La superposición muestra los objetivos de la fase elegida manualmente y distingue lectura completa, parcial y sin señal. El Inspector valida los intervalos. Sin objetivos se conserva la vista anterior. El banco sintético pasó en tres resoluciones y conservó el esquema CSV. [Implementación y evidencia](impl_H-065.md) · [Revisión aprobada](review_H-065.md).
- Probar un intervalo estrecho con sus dos extremos en el tamaño mínimo detecta pérdidas de precisión que una prueba de formato por separado puede pasar por alto. La guía no evalúa la técnica ni la seguridad; los ensayos de H-047 y H-050 siguen pendientes.

## 2026-12-17 - Informe de sesión exportable (H-066)

- Resultados exporta un HTML autocontenido con métricas, procedencia y límites. Python y el auxiliar autónomo produjeron el mismo informe para la sesión sintética. En un CSV legado sin tiempo se conservó el DTW y se explicó qué datos faltaban. Un fallo de escritura permitió reintentar sin alterar Resultados ni los originales. [Bancos y exportación impresa](impl_H-066.md#banco-final-del-líder) · [Revisión independiente](review_H-066.md).
- El primer banco detectó un GUID inválido en el `.meta` que las pruebas puras no leen. La importación de la copia aislada confirmó la corrección antes de probar la interfaz.

## 2026-12-17 - Composición de UI y preferencias (H-067)

- El compositor comparte estilos y controles; cada disposición estable tiene un propietario en la escena o en código. Las preferencias conservan claves, valores por defecto e identidad de Unity. Pasaron la recuperación de preferencias legadas y el reinicio aislado, Historial y guía angular, y el banco final de Inicio, Captura, Comparación y Resultados en tres resoluciones. [Implementación y bancos](impl_H-067.md) · [Revisión independiente](review_H-067.md).
- El primer banco general no detectó estados de color duplicados en Comparación ni márgenes cambiados en el visor de Captura. La revisión de escenas encontró ambos; una prueba estática rechaza ahora esas regresiones.

## 2026-12-18 - Plan de calibración funcional (H-068)

- El [plan CAFA](../docs/plan-calibracion-funcional.md) y las tareas H-069 a H-076 separan el banco sintético, la comprobación con objetos cotidianos y el piloto de un brazo. El gesto que estima el rumbo se contrasta con otra trayectoria para detectar errores repetibles. [Informe documental](impl_H-068.md).
- La mesa, la pared y el cuaderno permiten comparar sentido y plano. La precisión angular requiere la referencia independiente de H-050. Quedan pendientes la implementación y las pruebas físicas.
- [Revisión aprobada](review_H-068.md) tras sustituir el cuarto de vuelta guiado por giros libres de ida y vuelta. H-068 cerrada localmente; siguiente tarea: H-069.

## 2026-12-18 - Banco sintético de rumbo (H-069)

- En 32 combinaciones de ambos brazos, montaje y raíz, una misma elevación sube con rumbo alineado, mezcla ejes a 45°, cruza de eje a 90° y baja a 180°. H-005 pasa al guardar y recuperar. [Resultados y evidencia](impl_H-069.md) · [Revisión aprobada](review_H-069.md).
- Separar la expectativa ideal de la firma estática permite reutilizar la trayectoria para verificar la corrección en H-071 sin confundir el `PASS` de caracterización con un movimiento corregido.

## 2026-12-18 - Estimador de rumbo (H-071)

- Tres bajadas dirigidas y la vertical de reposo permiten estimar una alineación por sesión. El banco de Unity verificó gestos reservados, rotaciones compuestas y rechazos, con H-069 y H-005 en verde. [Informe](impl_H-071.md) · [Revisión aprobada](review_H-071.md).
- Un gesto mal etiquetado puede producir un ajuste coherente. H-072 debe verificar un gesto reservado antes de activarlo en Captura.

## 2026-12-20 - Ejes físicos del nodo #2 (H-070)

- Dos rondas de seis caras y tres giros distinguieron los tres canales y confirmaron sus signos con el nodo #2 y el receptor en COM5. El orden real de cada fase se cotejó con la gravedad de las mesetas; los tramos recortados se excluyeron. [Informe](impl_H-070.md) · [Revisión aprobada](review_H-070.md).

## 2026-12-21 - Prioridad de pruebas con montaje estándar

- El equipo suspendió el [piloto H-072](../docs/plan-calibracion-funcional.md#piloto-y-decisión) y acordó priorizar la colocación repetible y el inicio con los brazos relajados. El [plan H-077 a H-082](../docs/plan-captura-simple.md) separa la recuperación de la compilación, el primer brazo, la continuidad de la toma, la extensión corporal y la prueba autónoma.

## 2026-12-21 - Base local de Captura recuperada (H-077)

- El grabador restaurado coincide con `origin/main`. Se conservó el borrador de H-080 y pasaron la compilación, la toma simulada, la relectura y la revisión independiente. Un preflight verde no detectó la firma incompatible. Para cambios de Unity, compilar en copia aislada antes de dar por buena la edición. [Informe](impl_H-077.md) · [Revisión](review_H-077.md).

## 2026-12-21 - Montaje fijo en Captura (H-078)

- Cierre tras prueba real con el nodo 2 y aprobación independiente. El CSV de regresión cruza 180° con un mapa repetido y verifica que se mantenga la misma base durante toda la secuencia. Primera grabación de movimiento y postura relajada pendientes en H-079. [Informe](impl_H-078.md) · [Revisión](review_H-078.md).

## 2026-12-23 - Primera toma del brazo derecho desde reposo (H-079)

- El nodo 2 en COM3 centró el avatar de pie con los brazos relajados y grabó la elevación lateral, la frontal y el giro axial. Se recuperaron 3.079 filas en 53,5 s. El operador confirmó el sentido de los giros pequeños en una segunda toma. El antebrazo siguió al brazo sin sensor propio. Pasaron rendimiento (+0,098 % de p95), H-005 y revisión independiente.
- El reposo en mesa no reprodujo los rechazos con el nodo puesto. Registrar la ventana exacta que recibe **Centrar postura** permitió ajustar el detector de Captura y conservar la política estricta del montaje persistente. [Informe](impl_H-079.md) · [Revisión](review_H-079.md).

## 2026-12-31 - Continuidad de Captura ante pérdidas de señal (H-080)

- Se guardaron y reabrieron tomas físicas de 1, 3 y 6 módulos. En la de seis, 33.783 tramas originales y cuatro ángulos quedaron en una sola sesión pese a 45,876 s de pérdida parcial y 33,933 s de pérdida total. Resultados abrió la toma de tres; DTW excluyó los huecos. Pasaron reintento, auxiliar autónomo y rendimiento (+0,024 % de p95 nominal). [Informe](impl_H-080.md) · [Revisión aprobada](review_H-080.md).
- El banco separó tres estados que una sola cola podía confundir: entrega en el lector, disponibilidad de pose y avance de Unity. La saturación comprobada con el lector activo evita volver a atribuir al módulo un hueco de pose.

## 2026-12-31 - Retrospectiva H-065–H-080

- Se mantiene la acción anterior: [H-080](review_H-080.md) cotejó un CSV legado, uno nuevo válido y variantes dañadas con la misma cabecera. La coexistencia con el ejecutable anterior necesitó una prueba adicional en el punto de entrada de Comparación.
- Al cambiar adquisición o disponibilidad de datos, el líder incluirá desde el encargo una prueba con cola saturada y un caso de fallo del consumidor de la versión anterior. En el próximo corte se comprobará que la primera revisión cite ambos casos cuando apliquen, usando como referencia los hallazgos y las correcciones de H-080.
