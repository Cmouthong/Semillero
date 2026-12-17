# H-064 · Historial local y evolución

Implementación R2, sin skills opcionales ni delegación. H-064 era la única `in_progress`. El líder conserva el estado, la documentación de usuario y navegación, Unity y la publicación.

## Entrega y evidencia por criterio

1. **Índice recuperable.** `Tesis Unity/Assets/Scripts/HistorialSesiones.cs` y su `.meta`, `GestorConfiguracionInicial.cs`, `GrabadorDatosCSV.cs`, `ComparadorSesionesMoCap.cs`, `MovimientoSesion.cs` y `ResultadoComparacion.cs`. Cada guardado fija perfil aplicado, nombre, fecha, carga y duración. El último análisis válido de un CSV evaluado en la raíz de registros aporta similitud, cobertura, repeticiones y medias por serie/par con recuento de ciclos. H-063 entrega los números tras validar todo el bloque. Índice y fichas v1 usan temporal y publicación atómica individual (`Move` inicial, `Replace` al actualizar). Las fichas recuperan los datos no deducibles del CSV si se pierde el índice. **Pasaron** las pruebas puras de persistencia, exclusión de rutas externas, cancelaciones y errores, lectura H-063, recuperación y archivos dañados o ausentes.
2. **Consulta y evolución.** `GestorMenuPrincipal.cs`, `GestorMenuPrincipal.Historial.cs` y su `.meta`: botón Historial en la cabecera, lectura en segundo plano, filtro independiente por perfil, selector de ROM o diferencia bilateral, dos sesiones contiguas ordenadas por fecha, paginación y vuelta al botón de Inicio. Sin red ni nuevas preferencias. **Pasó** el cotejo de bytes de CSV, diagnóstico y PNG en .NET. Quedan por ejecutar foco, disposición y navegación en Unity.
3. **Legado y aislamiento.** `tests/ContinuidadToma.csproj`, `VerificarLogicaPura.cs`, `VerificarTrabajoComparacion.cs`, `VerificarHistorial.cs`, `VerificarPerfilEjercicio.cs`, `VerificarVistaHistorial.cs` y `run_perfil_ejercicio.ps1`. **Pasaron** CSV legado sin perfil con duración, toma manual de una fila sin duración, ficha corrupta y reconstrucción sin índice. La vista muestra datos ausentes como raya y señala archivos ausentes o ilegibles. El banco dedicado usa preferencias y registros sintéticos de la copia y comprueba la vuelta a Inicio. El banco general también coteja la ficha de la toma simulada antes y después del análisis y tras comparar un homónimo externo. Arquitectura y reproducción en `docs/architecture.md` y `docs/verification.md`.

## Comprobaciones ejecutadas

- `.\preparar_desarrollo.ps1 -DryRun`: avatar preparado. `.\init.ps1 -RequireUnity` al iniciar y al cerrar: cinco suites y preflight estático correctos; advertencias de hardware y ejecutable histórico.
- SDK .NET 11.0.100, `[H-064] PASS indice, fichas, legado, metricas, aislamiento y recuperacion`, además de H-037, H-043, H-061, H-062 y H-063:

```powershell
$salida = Join-Path "$env:LOCALAPPDATA\Temp\opencode" ("h064-" + [guid]::NewGuid())
try { dotnet run --project tests/ContinuidadToma.csproj --artifacts-path $salida }
finally { if (Test-Path $salida) { Remove-Item -LiteralPath $salida -Recurse -Force } }
```

- Análisis sintáctico de `tests/run_perfil_ejercicio.ps1` con `Management.Automation.Language.Parser` y `git diff --check -- 'Tesis Unity/Assets/Scripts' tests docs/architecture.md docs/verification.md`: correctos.
- Compilación complementaria con `dotnet` y Roslyn `csc.dll`, referencias y símbolos locales de `Assembly-CSharp.rsp`, C# 9, ensamblados separados de runtime con simulador y pruebas de Editor: sin errores, aviso previo CS0618 en `VerificarVistaComparacion.cs:592`. Se corrigió una inicialización de botones detectada en la primera pasada. Binarios y ficheros de respuesta temporales eliminados. No se inició el Editor.

## Pendiente para el líder

Desde la raíz, con sesión interactiva de Windows y el avatar preparado:

```powershell
.\tests\run_perfil_ejercicio.ps1 -VerificarHistorial
```

Exigir `[H-064] PASS Historial` para **640×480, 1536×864 y 3840×1080**. Revisar `importar.log`, `historial-*.log` y `historial-*.png` en la carpeta `H064-…` anunciada. El modo dedicado limpia la copia y sus preferencias en `finally`. Para la regresión de captura y comparación con simulador y Python, `.\tests\run_perfil_ejercicio.ps1 -OmitirMontaje -VerificarOverlayInicio` incluye `[H-064] PASS ficha de captura` en `perfiles.log`; aplicar la limpieza habitual de ese banco general.

**Límites:** la identidad es el nombre relativo, no una huella del contenido. La última comparación puede usar otra referencia. Si faltan índice y ficha solo se reconstruye lo deducible del CSV. La primera lectura de muchos CSV puede tardar. La revisión inicial motivó las correcciones que se describen abajo.

## Verificación del líder

- La suite pura de C# y las suites de wiki, referencias, CSV/DTW y contrato C#–Python pasaron en local. Son pruebas sintéticas.
- El primer banco aislado (`H064-c39d0a49`) falló en la disposición de Historial a 640×480. La prueba ahora distingue una caja fuera de pantalla de dos cajas solapadas y muestra sus coordenadas en caso de error. Se conserva el log del primer intento.
- `H064-e6a3eba8` pasó a 640×480. Al iniciar la siguiente resolución, `File.Replace` falló al volver a generar los mismos datos del banco y el Editor agotó el plazo. El banco ahora prepara sus registros una sola vez y termina con error explícito si la preparación falla. Las lecturas permiten reemplazar el JSON mientras está abierto y se reintenta brevemente una publicación interrumpida por E/S. Las pruebas puras pasaron de nuevo.
- `H064-e5a93e9f` y `H064-1bc8cb66` pasaron las tres resoluciones. La primera copia precede a la corrección de atribución de métricas; la segunda incluye dicha corrección, pero precede a la validación de sustituciones con corrupción angular. Se conservaron logs y capturas; los bancos limpiaron proyecto y preferencias.
- `H009-48783b54` pasó el banco general con `-OmitirMontaje -VerificarOverlayInicio`: guardado y comparación local (`[H-064] PASS ficha de captura y comparación local` en `perfiles.log`), reinicio y teclado de Inicio en los tres tamaños. Python de prueba fue el único `python.exe` en `PATH`. El banco corresponde a la revisión anterior al ajuste del lector para corrupción angular. Se retiraron la copia y las preferencias; se conservaron los logs.

## Correcciones tras la [revisión inicial](review_H-064.md)

1. **Perfil y ciclos.** `ComparadorSesionesMoCap` fija el identificador del asset que aportó la definición al iniciar el análisis. `HistorialSesiones` actualiza DTW y cobertura, pero solo reemplaza repeticiones y medias si el perfil de captura coincide y hay definición. La elección del menú no asigna perfil a un CSV. Prueba: dos perfiles locales, cero ciclos de otro ejercicio y reevaluación manual; se conservan 1 ciclo y ROM de 30° de banca, se actualizan 62 % y después 61 % con cobertura 2/3.
2. **Sustitución.** Cambiar tamaño o fecha de modificación hace que `Leer` valide el CSV antes de reemplazar la ficha. Si falta o es ilegible conserva la última conocida con aviso. Si se lee, reinicia perfil y métricas y obtiene condición y duración del nuevo contenido. La prueba sobrescribe sin `Registrar`, comprueba 7 s sin perfil ni métricas y borra el índice para comprobar la ficha reparada. `TrabajoComparacion` toma tamaño y fecha antes de analizar; la cola descarta el resultado si ya no coinciden. Cambiar solo la fecha también reinicia la ficha; conservar ambos valores puede ocultar una sustitución.
3. **Legado.** Se leen la marca y el reloj por separado. `Codo_Izq(deg),SinCargaExterna` con `10,1` y `40,1` conserva la condición sin duración, aviso ni perfil; al compararlo se guarda DTW sin importar ciclos ajenos.
4. **Orden y cierre.** `HistorialSesiones` encola en `TaskScheduler.Default`; el bloqueo solo ordena la admisión. `GestorMenuPrincipal.Historial` consulta después de las escrituras ya admitidas. `ConfigurarEscenaEjercicio` espera la cola al cierre normal mediante `Application.quitting`, incluso tras cambiar de escena. El guardado de Captura espera en su propia tarea; `VerificarPerfilEjercicio` espera la publicación sin bloquear fotogramas antes de cotejar el JSON. Se mantienen `FileShare.Delete` y los reintentos de publicación. La prueba en `VerificarHistorial.cs` retiene una lectura en un aviso de E/S, encola dos actualizaciones, una tercera sobre otro CSV y una consulta; verifica la espera pendiente del cierre, el orden 70 → 75 % y el descarte del 99 % tras sustituir el otro archivo. No mide latencia de Unity ni cubre un cierre forzado.

**Evidencia de esta revisión:** `.\preparar_desarrollo.ps1 -DryRun` correcto; `.\init.ps1 -RequireUnity` al inicio y cierre, cinco suites y preflight correctos. El comando .NET anterior con artefactos temporales pasó los dos marcadores H-064, incluido `[H-064] PASS perfiles, sustitucion, sin reloj, cola con E/S retenida y cierre`. Compilación Roslyn de ambos ensamblados correcta con el aviso previo CS0618. Artefactos y binarios temporales retirados. `git diff --check` en scripts, pruebas y las dos guías técnicas pasó.

**Pendiente:** el líder ejecuta Unity. Las copias iniciadas antes de estas correcciones no acreditan el diff definitivo. Repetir los dos comandos indicados arriba y solicitar revisión independiente final. No se abrió el Editor en esta revisión.

## Corrección de la segunda revisión · P2 de corrupción angular

- `tests/VerificarHistorial.cs` reprodujo el fallo **antes** del cambio con `0,10,1` y `17,roto,1` bajo cabecera válida. `HistorialSesiones.LeerCsv` ahora exige que al menos una misma serie del catálogo, si se declaran ángulos, sea numérica y finita en todas las muestras. Si ninguna sobrevive, la sustitución se considera ilegible y no reemplaza la ficha. No se exige reloj a un CSV angular ni datos completos en las demás columnas. La telemetría sin ángulos sigue admitida con cabecera de tiempo. Política y controles en `docs/architecture.md` y `docs/verification.md`.
- **Después:** `dotnet run --project tests/ContinuidadToma.csproj --artifacts-path <temporal>` pasó los tres marcadores H-064, incluido `[H-064] PASS corrupcion angular, respaldo sin indice y columnas opcionales`. Se comprobaron aviso, perfil, duración, similitud, repeticiones, ROM y respaldo idéntico en bytes antes y después de perder el índice. Casos: texto, truncamiento, vacío, NaN, desbordamiento, booleano y dos series con huecos alternos. También pasaron una serie completa sin reloj con campos opcionales ausentes y una toma de telemetría. Se retiraron los artefactos temporales.
- `.\preparar_desarrollo.ps1 -DryRun` y `.\init.ps1 -RequireUnity` al iniciar y cerrar: avatar preparado, cinco suites y preflight correctos. Los bancos Unity en curso corresponden a la copia previa del líder. Pendiente el cotejo independiente de esta corrección.

## Tercera revisión · P2 de duplicadas y P3 de comillas

- **Antes:** la nueva regresión de `tests/VerificarHistorial.cs` falló con `Tiempo(s),Codo_Izq(deg),Codo_Izq(deg)` y `17,roto,40`: la segunda posición ocultaba la corrupción. **Después:** `HistorialSesiones.cs` rechaza duplicados de ángulos, tiempo o carga incluso si están entrecomillados. Ante ambigüedad conserva la ficha y muestra aviso; se verificó el respaldo en bytes también después de eliminar el índice.
- No se encontró un lector CSV reutilizable en los scripts de Unity. El lector de filas lógicas admite comillas dobles, escapes, comas y saltos dentro de campos, líneas en blanco y filas cortas compatibles. Se comprobó duración de 17 s para `0,"10"` y `17,"40"`. Se conserva el criterio de una serie angular completa y finita, sin imponer reloj, rango 0–180° ni campos auxiliares. Sin ángulos se exige un reloj válido y una serie Euler completa no ambigua para reconocer telemetría. Un reloj aislado no confirma una sustitución. La política completa y los casos de control están en `docs/architecture.md` y `docs/verification.md`; el contrato del analizador no cambia.
- `dotnet run --project tests/ContinuidadToma.csproj --artifacts-path <temporal>` pasó los cuatro marcadores H-064, incluido `[H-064] PASS duplicadas, comillas, multilinea, filas y escala legada`, y las regresiones H-037/043/061/062/063. Artefactos retirados. `.\preparar_desarrollo.ps1 -DryRun` y `.\init.ps1 -RequireUnity` al inicio y cierre: avatar válido, cinco suites y preflight correctos. Sin Editor ni operaciones Git en esta corrección. Quedan el cotejo independiente y la evidencia final de Unity a cargo del líder.

## Banco final

- `H064-b1415f16` importó y compiló el proyecto aislado con las huellas aprobadas en la cuarta revisión. Pasaron `PASS Historial` a 640×480, 1536×864 y 3840×1080. El banco comprobó el orden por fecha, métricas, sesiones legadas, filtro, navegación, foco al volver y bytes intactos de las fuentes. Se retiraron la copia y sus preferencias; quedaron los logs y las tres capturas.
- `H009-ca131744` pasó el banco general con `-OmitirMontaje` sobre la misma versión. `perfiles.log` registra `[H-064] PASS ficha de captura y comparación local`: se publicó la ficha al guardar, se actualizó al comparar y se conservó al evaluar un CSV externo con el mismo nombre. También pasaron el respaldo Python de DTW, perfiles y reinicio. Se retiraron el proyecto, las preferencias de prueba y el entorno Python temporal; quedaron los logs.
