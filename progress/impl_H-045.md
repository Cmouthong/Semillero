# H-045 — Variante de ejercicio definida por datos

Base: `c097646`. El ensayo **Descenso con apoyo** agrega al catálogo de una copia aislada únicamente el `PerfilEjercicio` y su referencia sintética, con los metadatos de importación del CSV. No se cambió producción. Los archivos de entrada versionables quedan en [`tests/fixtures/h045/`](../tests/fixtures/h045/), fuera de `Resources`.

## Qué comprueba el banco

- **Inicio y Captura:** el menú descubre la opción por familia y nombre. Preparación usa, en orden, Cadera, Muslo Izquierdo, Pierna Izquierda, Pie Izquierdo, Brazo Derecho y Antebrazo Derecho. El banco coteja huesos, MAC, mapas, encuadre y los cuatro consumidores de la configuración. Guarda una MAC distinta para Cadera desde Preparación y verifica los seis paneles y **Sin carga externa** en Captura.
- **Comparación y Resultados:** al volver a Inicio con el perfil vigente, Comparación precarga `Referencia H045.csv` con procedencia **Demo del perfil** y sin evaluado precargado. El banco introduce un segundo CSV sintético con dos ángulos comunes, dos muestras repetidas y otra duración. El Python de SINCO calcula DTW y publica el resumen, el reporte y los PNG. El criterio exige **100 %**, **2 de 3**, **1.60 s** vs. **2.50 s**, cinco vs. siete muestras y que se destaque **Tobillo Izq** sin mostrar la serie no comparable **Rodilla Der**.
- **Modo manual, navegación y reinicio:** al volver desde Resultados, Inicio conserva la condición con la variante. El modo manual presenta sus trece slots, mantiene su MAC y mapa independientes y abre Comparación sin referencias ni evaluados heredados. Al cambiar de perfil la condición vuelve a sin indicar. Otro proceso de Unity recupera la selección y la MAC de la variante, conserva los ajustes manuales y no recupera la condición de la sesión anterior.

La prueba automatiza controles y transiciones de las escenas reales en el Editor y emplea el analizador fuente, sin parches de prueba de grabación o selector. La Captura aplica la configuración y guarda asignaciones con transporte simulado; no graba una toma. Los dos CSV son sintéticos: el resultado no valida montaje, sensor físico, técnica ni ritmo. Tampoco es una prueba de un ejecutable o del diálogo nativo.

## Reproducción

```powershell
.\preparar_desarrollo.ps1 -DryRun
.\init.ps1 -RequireUnity
.\tests\run_perfil_ejercicio.ps1 -VerificarVariante
```

Si el único módulo ausente es `fastdtw` y su wheel puro está en la caché local, se puede usar sin instalarlo:

```powershell
$wheel = python -m pip cache list fastdtw --format=abspath
.\tests\run_perfil_ejercicio.ps1 -VerificarVariante -PythonPath $wheel
```

Implementación: [`tests/run_perfil_ejercicio.ps1`](../tests/run_perfil_ejercicio.ps1), [`tests/VerificarPerfilEjercicio.cs`](../tests/VerificarPerfilEjercicio.cs) y [`tests/VerificarVarianteH045.cs`](../tests/VerificarVarianteH045.cs). El runner copia el fixture, aísla preferencias y conserva logs y salidas. Los límites se documentaron en [Añadir un perfil](../docs/architecture.md#añadir-un-perfil) y la receta de verificación en [Variante de ejercicio por datos](../docs/verification.md#variante-de-ejercicio-por-datos-h-045).

El contrato admite seis slots existentes con huesos y MAC distintos; el perfil no añade huesos, cardinalidades, vistas de cámara, fórmulas de ángulos ni columnas DTW. Los ángulos de Captura dependen de los segmentos con señal; el analizador usa las series admitidas presentes en ambos CSV. La selección y los ajustes usan el nombre del asset como clave; los ajustes del usuario tienen precedencia sobre los valores iniciales. **Sin carga externa** es un dato de sesión.

## Verificación y evidencia

- `preparar_desarrollo.ps1 -DryRun`: par original del avatar validado. `init.ps1 -RequireUnity`: verificación inicial y final aprobadas, con los tres grupos de `tests/run_all.ps1`. Registro de cierre: `%LOCALAPPDATA%\Temp\opencode\H045-verificacion\preflight-cierre.log`.
- `python -B tests/verificar_analizador.py`: pasaron el cálculo directo y la suite de perfiles, legado, gráficas, contrato JSON y errores. Evidencia: `%LOCALAPPDATA%\Temp\opencode\H045-verificacion\suite.log`; corrida base en `H045-analizador-base\suite.log`.
- El primer ensayo validó Inicio y Captura pero buscó directamente un botón disponible solo en Preparación. Se corrigió el banco para usar **Reiniciar** desde Captura y volver a Inicio desde Preparación. En un segundo ensayo que todavía usaba esa secuencia anterior, Windows demoró la liberación de la copia; se retiró al quedar libre.
- `run_perfil_ejercicio.ps1 -VerificarVariante -PythonPath $wheel`: **PASS**, Unity 6000.5.8f1, Python 3.13.5 y `fastdtw` 0.3.4 desde el wheel de caché. Evidencia final en `%LOCALAPPDATA%\Temp\opencode\H045-00e26cc3`: `importar.log`, `variante.log` (marcadores en líneas 613, 762 y 1128), `variante-reinicio.log` (marcador en línea 557), `resultados.txt`, `Evaluado H045.csv` y los tres PNG de DTW. El informe confirma el 100.00 %, cobertura 2/3, MAE alineado 0.00° en ambas series y **Rodilla Der** sin comparar. Los logs incluyen una excepción no bloqueante de `UnityEditor.Search.SearchDatabase` en la indexación al iniciar el Editor; el banco completó ambas fases.
- Regresión del banco general (`-OmitirMontaje`): pasaron las pruebas sin escena de decodificador, continuidad, intervalos, presentación y orquestación DTW. El primer recorrido general se detuvo antes de abrir Inicio cuando Unity no pudo escribir `Temp/copyassets/Sentadilla.asset.meta` al crear el fixture preexistente (`H009-7aa47a18/perfiles.log`, líneas 310–327). El reintento sin editores concurrentes (`H009-5bfaa361`) superó esa creación y pasó `perfiles` (incluido H-029) y `reinicio`; resumen en `H045-verificacion/regresion-reintento.log`.

## Limpieza

Se retiraron las copias aisladas con sus assets, cachés, datos de prueba y preferencias. No se compiló un Player. `H045-verificacion/limpieza.log` registra las comprobaciones de ausencia de procesos, copia, caché y claves de la variante. `fixture-sha256.txt` y `resultados-sha256.txt` registran las huellas de entradas y salidas. `git diff --check` pasó en el alcance y el diff contra `c097646` de scripts, escenas y perfiles de producción está vacío. Se conservaron los cambios locales de Quality/URP, `BorradorSesion`, el avatar, los datos y el índice.
