# H-064 · Revisión independiente inicial

**Veredicto: rechazado para cierre.** Mantener `in_progress`. Hay defectos en la asociación de métricas con el perfil y el CSV, y falta cotejar el diff final con el banco aislado. La clasificación R2 concuerda con el cambio: persistencia local aditiva y ningún cambio de formato en las grabaciones. Revisión de código y pruebas sin Editor, sin sensores y sin escrituras Git.

## Hallazgos

1. **P2 · Se pueden mostrar repeticiones y ROM calculados con otro perfil.** El recorrido **Comparar esta sesión** conserva el perfil de la captura incluso si el usuario cambia el CSV evaluado. `ComparadorSesionesMoCap.cs:729–740` pasa siempre la definición de repeticiones de `perfilEjercicio` y `:855–856` publica el resultado para cualquier CSV evaluado de la raíz. `HistorialSesiones.cs:75–85` escribe esos valores en la ficha de destino sin cotejar el perfil del análisis con el registrado. Por ejemplo, desde un press se puede seleccionar un CSV local de otro perfil con datos de codo y almacenar, bajo ese otro perfil, ciclos segmentados con la definición del press. También desde **Comparar archivos** se pasa el perfil vacío (`GestorMenuPrincipal.cs:331–335`), y una reevaluación manual válida puede poner en blanco las repeticiones y el ROM ya calculados para la misma toma. La nota «La referencia puede variar» cubre similitud, pero el perfil también determina los ciclos de los que depende ROM ([contrato, H-062/H-063](../docs/contrato-sesion.md)). Conviene resolver la definición de la sesión evaluada o conservar las métricas previas cuando el análisis carezca del contexto compatible. Falta un caso con dos CSV locales de perfiles distintos y una reevaluación manual de una sesión ya analizada.
2. **P2 · Al reemplazar un CSV, la ficha combina el contenido nuevo con el análisis anterior sin avisar.** `HistorialSesiones.cs:134–145,161–187` detecta cambios de tamaño/fecha y actualiza duración y carga, pero conserva perfil, similitud, cobertura y demás métricas. Sonda .NET con CSV sintético: registrar perfil `banca`, marca sin carga, duración `2` y similitud `92`; sobrescribir el mismo archivo con ángulos distintos, sin marca y duración `7`; `Leer` devuelve `banca`, duración `7`, carga sin indicar y similitud `92`, sin aviso. No hace falta exigir una huella nueva: en ese caso ya se detecta el cambio. Se necesita evitar presentar métricas del contenido anterior como actuales y probar ese recorrido. La prueba existente (`tests/VerificarHistorial.cs:86–96`) vuelve a llamar a `Registrar`, lo que crea explícitamente una ficha nueva y no reproduce la sustitución que descubre `Leer`.
3. **P3 · Un CSV legado válido sin reloj queda «ilegible» y pierde la condición disponible.** El [contrato legado](../docs/contrato-sesion.md#requisitos-del-par-para-dtw-y-csv-legados) admite un CSV sin `Tiempo(s)` con duración no disponible. `HistorialSesiones.cs:164–185` exige el reloj antes de procesar la marca de carga. La sonda verificó que `Codo_Izq(deg),SinCargaExterna` seguido de `10,1` y `40,1` da `CSV ilegible`, sin duración y sin la marca presente. La fixture antigua del banco sí tiene reloj; falta un legado válido sin reloj que conserve el resto de datos.
4. **P3 · Comparación puede esperar la reconstrucción del historial en el hilo de Unity.** `ComparadorSesionesMoCap.cs:817–872` invoca `Actualizar` antes de mostrar Resultados. Aunque la lectura de Inicio sea asíncrona, comparte el bloqueo de `HistorialSesiones.cs:91–151`, que puede abarcar el recorrido completo y la serialización del índice; `Actualizar` también lee las fichas y escribe el índice bajo ese bloqueo. Esto permite que un resultado que ya terminó de analizar quede esperando E/S local, también después de volver de Historial si la lectura seguía trabajando. Es un riesgo estático, sin medición de tiempos; probar la transición con un primer recorrido de muchos registros o un directorio lento.

## Evidencia por criterio

| Criterio de `feature_list.json:890–894` | Evidencia y límites |
|---|---|
| Índice versionado, reconstruible y tolerante | `HistorialSesiones.cs` publica la ficha y el índice v1 por separado con temporal y `Move`/`Replace`; selecciona la copia por revisión. La suite pura confirma reconstrucción sin índice, índice y ficha dañados en incidencias separadas, CSV ausente e ilegible, perfil, fecha, carga, duración y métricas. El lector H-063 añade datos al resumen únicamente después de validar todo el bloque y conserva la salida anterior si falla. Quedan los hallazgos 1–3. Las pruebas actuales no simulan publicación parcial con revisiones desiguales en ambas direcciones, fallo de E/S, ni múltiples ciclos con cobertura distinta por clave. |
| Consulta por perfil y evolución local conservando originales | Lectura estática de `GestorMenuPrincipal.cs` y `GestorMenuPrincipal.Historial.cs`: botón de Inicio, filtro independiente, dos fechas ordenadas, paginación, selector de ROM/diferencia bilateral y retorno del foco. No encontré red, nuevas claves de preferencias ni escrituras del historial fuera de sus JSON y temporales en el recorrido normal. Se guardan nombres de CSV e identificadores de perfil, no rutas absolutas ni datos de sensores. La suite pura confirma los bytes de CSV, diagnóstico y PNG y excluye el homónimo de una carpeta externa, fallos y cancelaciones. La exclusión de rutas comprueba la ruta normalizada de forma léxica; no se ha verificado el comportamiento de puntos de reanálisis. Quedan el hallazgo 4 y la comprobación visual y de teclado del diff final. |
| Legado y banco aislado | La prueba pura confirma el legado con reloj, fila única sin duración, ausente e ilegible. `VerificarVistaHistorial.cs` comprueba geometría, foco, páginas, filtro legado y retorno, bytes y preferencias de prueba. `run_perfil_ejercicio.ps1` crea la copia con identidad separada y retira proyecto y preferencias en `finally`. En `H064-e6a3eba8`, `historial-640x480.log:1054` confirma el recorrido completo; `historial-1536x864.log:321` muestra el fallo de `File.Replace` durante la preparación al reabrir. El nuevo banco tras el ajuste está en curso; aún no se acreditan los tres tamaños sobre el diff final ni la regresión de captura simulada. |

## Relectura del ajuste de E/S

- `HistorialSesiones.cs:190–228` abre el JSON con `FileShare.Read | FileShare.Delete`, reintenta dos veces los `IOException` de la publicación si el temporal aún existe y limpia el temporal tras agotar los intentos. `VerificarPerfilEjercicio.cs:76–90` prepara los datos una vez por copia aislada y aborta con error si falla. Cada resolución sigue borrando el índice en `VerificarVistaHistorial.cs:17–18`, así que la reconstrucción se sigue verificando.
- Repetí la suite pura con los cambios y siguió verde. En una sonda Windows/.NET, la ficha pudo reemplazarse mientras seguía abierta por un lector que compartía `Delete`. Con otro lector que no compartía `Delete`, el bloqueo persistente produjo un aviso, conservó la ficha anterior y publicó el índice nuevo sin dejar `.tmp`; después de cerrar ese lector, `Leer` reparó la ficha con la revisión del índice. La sonda acredita contención y recuperación en .NET, no la causa concreta de la contención en Unity. Los reintentos siguen dentro del bloqueo señalado en el hallazgo 4.

## Checkpoints y alcance

- Avatar preparado según `.\preparar_desarrollo.ps1 -DryRun`. `.\init.ps1 -RequireUnity` pasó al iniciar y al cerrar las cinco suites y el preflight estático; solo avisos por hardware y ejecutable histórico.
- `dotnet run --project tests/ContinuidadToma.csproj --artifacts-path <temporal>` pasó H-037, H-043, H-061, H-062, H-063 y H-064. PowerShell analizó `tests/run_perfil_ejercicio.ps1` sin errores. Navegación de wiki y referencias de perfiles pasaron en Python. `tests/verificar_analizador.py` y `tests/verificar_contrato.py` pasaron con `python -B` del entorno aislado `H064-venv-c39d0a49`; el Python global carece de `fastdtw`. Se retiraron los artefactos de las suites y de las sondas independientes.
- Base `a708a31`, sin cambios preparados al revisar. Leí el diff de scripts, pruebas, documentación y los archivos nuevos de H-064. `git diff --check` pasa en dichas rutas. El chequeo global señala espacios finales en `UniversalRenderPipelineGlobalSettings.asset`; esa configuración, `QualitySettings.asset`, `BorradorSesion.unity` y su `.meta`, `.agents/skills/` y `skills-lock.json` estaban en el árbol local fuera de este cambio. Se conservaron.
- Referencia para cotejo final (`git hash-object`, sin escritura): `HistorialSesiones.cs` `611eb75`, `GestorMenuPrincipal.Historial.cs` `69c410d`, `GestorMenuPrincipal.cs` `d0030fa`, `VerificarPerfilEjercicio.cs` `acd4585`, `VerificarHistorial.cs` `3dc066c`, `VerificarVistaHistorial.cs` `6d820c9`.
- Cierre pendiente de correcciones, banco de Historial en las tres resoluciones, regresión de guardado/comparación con el simulador y revisión independiente del diff definitivo. No se evaluó precisión angular ni se cambió el stock de sensores o auxiliares.

## Segunda revisión independiente

**Veredicto de código: rechazado.** Las pruebas reproducen las correcciones de perfil, legado sin reloj y cola. El caso de sustitución limpia pasa, pero queda una variante de corrupción que destruye los datos recuperables de una ficha. **Cierre: pendiente.** Los dos bancos Unity del diff cotejado están a cargo del líder y no se declaran verificados aquí. Los logs anteriores corresponden a otra revisión.

### Hallazgo pendiente

- **P2 · Una sustitución con datos angulares corruptos borra en silencio la ficha anterior.** `HistorialSesiones.cs:153–164` solo conserva la ficha si `LeerCsv` lanza. En `:186–220`, una cabecera conocida y una fila con tantos campos como la cabecera bastan aunque una serie reconocida tenga texto no numérico o esté truncada. Sonda .NET: tras guardar `banca` con `92 %`, sustituir el CSV por `Tiempo(s),Codo_Izq(deg),SinCargaExterna`, seguido de `0,10,1` y `17,roto,1`. `Leer` devuelve duración `17`, perfil vacío, similitud vacía y ningún aviso. El [contrato del analizador](../docs/contrato-sesion.md#requisitos-del-par-para-dtw-y-csv-legados) rechaza esa celda para su única serie; en Historial se publica la ficha vacía también en el respaldo (`:167–173`). La prueba `VerificarHistorial.cs:97–108` cubre una cabecera rota y, por separado, un reemplazo válido, dejando este caso entre ambos. Se necesita conservar la ficha anterior con aviso ante una sustitución corrupta, o retenerla separadamente hasta confirmar el reemplazo, sin exigir reloj ni valores válidos en columnas que el contrato legado permite omitir. Añadir este caso y volver a leer tras perder el índice para comprobar el respaldo.

### Cotejo de las cuatro correcciones

| Hallazgo inicial | Resultado en esta revisión |
|---|---|
| Identidad del perfil | `ComparadorSesionesMoCap.cs:729–743,855–858` captura la procedencia de la definición. `HistorialSesiones.cs:92–106` coteja el identificador antes de aplicar repeticiones y ROM y permite actualizar DTW independientemente. La prueba con dos perfiles y una reevaluación manual conserva los ciclos y ROM previos. |
| Sustitución y resultado obsoleto | `TrabajoComparacion.cs:65–72` toma tamaño y fecha antes del análisis y la cola coteja esos valores. La prueba demuestra que una sustitución válida limpia la ficha anterior y que no acepta el `99 %` encolado para el archivo anterior. El caso de corrupción con cabecera válida queda pendiente arriba. |
| Legado sin reloj | La condición de carga se calcula aunque falte el tiempo. La prueba confirma «Sin carga externa», duración ausente y DTW en un CSV angular legado, sin atribuirle ciclos ajenos. |
| E/S en el hilo de Unity | `HistorialSesiones.cs:67–83` protege solo la admisión y usa `TaskScheduler.Default`. Comparación encola, Historial consulta después de ese trabajo y el guardador de Captura espera desde su tarea. La prueba retiene una operación de E/S, verifica que las publicaciones y consulta no se adelantan, y coteja el resultado al liberar la cola. `ConfigurarEscenaEjercicio.cs:11–18` espera la cola de operaciones admitidas en `Application.quitting`; la prueba pura acredita la tarea pendiente, no el evento de Unity ni el cierre forzado. |

### Evidencia y huellas de la segunda revisión

- `.\preparar_desarrollo.ps1 -DryRun` y `.\init.ps1 -RequireUnity` al inicio y al cierre pasaron; los avisos de hardware y ejecutable histórico no afectan esta revisión. `dotnet run --project tests/ContinuidadToma.csproj --artifacts-path <temporal>` pasó ambos marcadores H-064 y H-037, H-043, H-061, H-062 y H-063. Roslyn compiló el runtime con simulador y el ensamblado de pruebas de Editor con referencias locales del proyecto y C# 9; único aviso previo CS0618 en `VerificarVistaComparacion.cs:592`. Se eliminaron binarios y temporales. `git diff --check` pasó en el alcance de H-064.
- Base `a708a31`, sin cambios preparados. Huellas Git (`git hash-object`, solo lectura) de los archivos de runtime y de los bancos cotejados:

| Ruta | Huella |
|---|---|
| `Tesis Unity/Assets/Scripts/ComparadorSesionesMoCap.cs` | `9417678f3966c2fc588ca50ed6756a899c55e4ea` |
| `Tesis Unity/Assets/Scripts/ConfigurarEscenaEjercicio.cs` | `a306d296de425fc07d97694e132ac65105a3faf9` |
| `Tesis Unity/Assets/Scripts/GestorConfiguracionInicial.cs` | `c6b57c4369341bd5e2c51d77711ad92a54ece7db` |
| `Tesis Unity/Assets/Scripts/GestorMenuPrincipal.cs` | `d0030fa49d7a9e7584543bdb4ab2e969f2dbe0fc` |
| `Tesis Unity/Assets/Scripts/GestorMenuPrincipal.Historial.cs` | `a0fc5c634f351d1938d8baf2005513ea186c58be` |
| `Tesis Unity/Assets/Scripts/GestorMenuPrincipal.Historial.cs.meta` | `ef09d08ae323738bdfe6ff082322a81c9d4704e4` |
| `Tesis Unity/Assets/Scripts/GrabadorDatosCSV.cs` | `e7954261cf39f22448c854c77d5d20865046b138` |
| `Tesis Unity/Assets/Scripts/HistorialSesiones.cs` | `b5a42090514014b458b908b0149a2930ee861cd4` |
| `Tesis Unity/Assets/Scripts/HistorialSesiones.cs.meta` | `1656744658914fdba370df9e6b0595d5c510d37c` |
| `Tesis Unity/Assets/Scripts/MovimientoSesion.cs` | `c20692b4d96f983790134cd1c20e86928ac1f74e` |
| `Tesis Unity/Assets/Scripts/ResultadoComparacion.cs` | `9555557e95004d3c4882a09efdb38610fa5aaf27` |
| `Tesis Unity/Assets/Scripts/TrabajoComparacion.cs` | `6c91f7824c29115a37b21105ef5f0746a1c18066` |
| `tests/ContinuidadToma.csproj` | `806352ef2906130c2f15adbae8f88eabb55eac5f` |
| `tests/VerificarHistorial.cs` | `ea6a3b4ac8a0830de286ea41982b341f4387e9b0` |
| `tests/VerificarLogicaPura.cs` | `369699bf569a3a1a8013fd4a69a2bc2ca3019b82` |
| `tests/VerificarPerfilEjercicio.cs` | `a0c9b4a77d5b44cade2f6043983ad0c1aa9b926e` |
| `tests/VerificarTrabajoComparacion.cs` | `f267fd253b64ed196c0dc61221eea91303991a59` |
| `tests/VerificarVistaHistorial.cs` | `6d820c9e2c4ce9da3bd9364c35c79cf6f5131c61` |
| `tests/run_perfil_ejercicio.ps1` | `91ab9789b963d8c4ea241c6227ac72fd36e5a662` |
| `progress/impl_H-064.md` | `df5fe53e43cf4b64813ab57170e85fb922bd719d` |

Mantener `in_progress`. Cotejar la corrección de corrupción y sus huellas antes de usar los bancos para aprobar el cierre.

## Tercera revisión independiente · Corrupción angular

**Veredicto de código: rechazado.** La corrección conserva la ficha para el caso original y los demás casos incorporados. La misma pérdida sigue siendo reproducible con una cabecera angular duplicada. El cierre sigue pendiente del caso descrito abajo y de la evidencia de Unity sobre las huellas definitivas.

- **P2 · Una columna duplicada oculta que la serie canónica está corrupta.** `HistorialSesiones.cs:191–218` toma cada posición de la cabecera como candidata independiente. Sonda .NET: registrar `banca` con similitud `92 %` y sustituir por `Tiempo(s),Codo_Izq(deg),Codo_Izq(deg)` y dos filas `0,10,20` y `17,roto,40`. Historial conserva la segunda posición como candidata y devuelve duración `17`, perfil y similitud vacíos, sin aviso. En el analizador, `read_csv` renombra la segunda columna a `Codo_Izq(deg).1`; DTW rechaza `roto` en la única serie canónica. H-063 también trata las cabeceras duplicadas como ambiguas. El caso necesita el mismo resultado que el P2 anterior: aviso y ficha previa recuperable tras perder el índice. Una posición duplicada no debe hacer que una cabecera ambigua cuente como serie disponible.
- **P3 · La validación nueva marca como ilegibles números CSV entrecomillados.** `HistorialSesiones.cs:188–215` separa por coma y entrega el campo crudo al parser numérico. Con `Tiempo(s),Codo_Izq(deg)` y `0,"10"` / `17,"40"`, el analizador devuelve DTW `100 %` mientras el nuevo lector descarta la serie por las comillas. Afecta al legado aceptado por el analizador; conviene verificar este control positivo al corregir la lectura.
- **Evidencia reproducida:** `.\preparar_desarrollo.ps1 -DryRun` y `.\init.ps1 -RequireUnity` pasaron, con los avisos de hardware habituales. `dotnet run --project tests/ContinuidadToma.csproj --artifacts-path <temporal>` pasó los tres marcadores H-064 y H-037, H-043, H-061, H-062 y H-063. `tests/VerificarHistorial.cs:101–142` verifica el respaldo byte por byte, incluso tras borrar el índice, para siete casos corruptos, y conserva los controles positivos de telemetría y legado sin reloj. Sondas en temporales, binarios retirados, sin ejecutar Unity. `git diff --check` pasó para las rutas de H-064.

### Huellas del delta

Base `a708a31`, sin cambios preparados. Las demás huellas de runtime y bancos coinciden con la segunda revisión. `git hash-object` (solo lectura):

| Ruta | Huella |
|---|---|
| `Tesis Unity/Assets/Scripts/HistorialSesiones.cs` | `bae27103b278b98eecd7166dfc3f057d76d9860a` |
| `tests/VerificarHistorial.cs` | `cf222b3eef677c88b51fb0ebfabc2ae1fa59fc78` |
| `docs/architecture.md` | `dccfcb3dbf27126eca0acd399acedcc20879a5f7` |
| `docs/verification.md` | `3a88aa735c5da9a34dfae529333cfb1af66f925c` |
| `progress/impl_H-064.md` | `551a2ca480a113c12d2d84ddca35621f1da811f8` |

## Cuarta revisión independiente · Veredicto de código

**Código: aprobado en las huellas de abajo. Cierre: condicionado a Unity.** Quedan resueltos el P2 de cabecera duplicada y el P3 de números entrecomillados. No encontré un defecto bloqueante en el delta revisado. Los bancos que pasaron antes son antecedentes; el cierre requiere los dos recorridos ejecutados sobre esta versión.

- **P2, resuelto:** `HistorialSesiones.cs:187–214` interpreta primero los campos de cabecera y rechaza duplicados de ángulos reconocidos, reloj o carga; para telemetría también rechaza Euler ambiguo. La regresión reproduce `17,roto,40` con la cabecera duplicada y comprueba `CSV ilegible`, el perfil y las métricas recuperados y el respaldo idéntico antes y después de borrar el índice. También prueba el duplicado escrito entre comillas.
- **P3, resuelto:** `HistorialSesiones.cs:252–305` decodifica comillas dobles, comas y saltos de línea en campos citados antes de validar los números. La regresión comprueba los 17 s de `0,"10"` / `17,"40"`, y una fila multilínea con comillas escapadas, BOM y finales CRLF. Los CSV de Captura sin comillas mantienen la ruta directa. Los controles conservan el legado sin reloj, las filas cortas con campos auxiliares omitidos, los ángulos finitos fuera de 0–180° para lectura de Historial/DTW, y la telemetría con reloj y Euler válido. La decisión de Historial para sustituir una ficha no redefine qué par acepta DTW ni los criterios H-062/H-063. No hay cambios en Captura, Comparación, el analizador ni el contrato de sesión respecto de las huellas previas.
- **Evidencia independiente:** `.\preparar_desarrollo.ps1 -DryRun` pasó; `.\init.ps1 -RequireUnity` confirmó al inicio y al cierre las cinco suites base y el preflight estático. `dotnet run --project tests/ContinuidadToma.csproj --artifacts-path <temporal>` pasó los cuatro marcadores H-064 y las regresiones H-037, H-043, H-061, H-062 y H-063. El marcador nuevo fue `[H-064] PASS duplicadas, comillas, multilinea, filas y escala legada`. Artefactos eliminados; `git diff --check` pasó en las rutas de H-064. No se abrió el Editor. No hay cambios preparados.

| Delta respecto de la tercera revisión | Huella Git (`git hash-object`, solo lectura) |
|---|---|
| `Tesis Unity/Assets/Scripts/HistorialSesiones.cs` | `64c348336450ec9fd421ca6a699716b380a83933` |
| `tests/VerificarHistorial.cs` | `00b01292e0529e13adaaa94557393e48488925b0` |
| `docs/architecture.md` | `d59e74c46577073674ba336faf7b9202adbb1f48` |
| `docs/verification.md` | `a2fc1ed6de72b85bd9ca7cc91f15c1311b3ec97d` |
| `progress/impl_H-064.md` | `9c46a32cea2294c37b087367b013e5392c52228b` |

**Condición de cierre:** contrastar con estas huellas la importación y compilación del banco aislado, los tres `PASS Historial` (640×480, 1536×864 y 3840×1080) y `PASS ficha de captura y comparación local` del banco de regresión con simulador y auxiliar. Hasta entonces, mantener `in_progress`.
