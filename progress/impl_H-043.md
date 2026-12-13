# H-043 · Resumen de Resultados

Base: `7e14bc8`. Implementación para revisión.

## Cambios

- `ComparadorSesionesMoCap.cs` y `GraficoSimilitudMoCap.cs`: banda fija en Estudio de movimiento. Similitud y cobertura usan la misma escala tipográfica; debajo se leen las dos duraciones, la procedencia y el alcance de la métrica. Las barras y el informe comparten el visor desplazable. El informe conserva los nombres de las series omitidas y las rutas; las barras solo muestran series con resultado.
- `ResultadoComparacion.cs`: lee el porcentaje de `similitud` o de la línea equivalente del informe; obtiene cobertura y duraciones del informe publicado. Cada dato ausente se presenta como no disponible, sin reconstruirlo a partir de las barras. El informe conserva su orden. El cálculo DTW, el programa Python y su contrato de proceso se mantienen.
- El banco de perfiles conserva H-024 y H-042, prueba el resumen con tres tamaños efectivos y permite montar una copia de un auxiliar anterior sin instalarlo. El auxiliar simulado también emite un informe sin campos de resumen en el JSON.

Se usaron las superficies tinta `#101D2B` y pizarra `#203447`, blanco `#F1F6FA`, gris azulado `#A9BAC8`, el coral `#FF8A78` para la procedencia sintética y el cian `#65D8F1` que identifica las series destacadas del perfil. El contraste nominal sobre pizarra es 11,74:1 para cifras y datos, 6,42:1 para etiquetas secundarias y 5,57:1 para el aviso. Barlow Semi Condensed da el mismo peso a las dos cifras; IBM Plex Sans mantiene la lectura de etiquetas, duraciones y procedencia. La banda a dos columnas ocupa un lugar estable en los tres tamaños; ambas cifras se leen antes de bajar al detalle.

## Reproducción

Con Unity 6000.5.8f1, avatar autorizado y los módulos de análisis en `python.exe`, usar un directorio externo como `H043-evidencia` bajo `%LOCALAPPDATA%\Temp\opencode`. FastDTW 0.3.4 se puede obtener con `python -m pip cache list fastdtw --format=abspath` y extraer con `python -m zipfile -e`; el banco también necesita PyInstaller 6.22.3.

```powershell
$ErrorActionPreference = 'Stop'
.\preparar_desarrollo.ps1 -DryRun
.\init.ps1 -RequireUnity
$env:PYTHONPATH = '<directorio de módulos de prueba>'
$env:MPLBACKEND = 'Agg'
python -B tests/verificar_analizador.py
if ($LASTEXITCODE) { throw 'Falló el contrato Python' }
.\tests\run_perfil_ejercicio.ps1 -VerificarOverlayComparacion `
  -PythonPath $env:PYTHONPATH -AuxiliarAnterior '<auxiliar autónomo extraído>'
exit 0
```

### Origen del auxiliar anterior

Se extrajo únicamente `{app}\codigos python\analizador_mocap_dtw.exe` del instalador publicado de [SINCO v0.1.0-beta.2](https://github.com/Cmouthong/Semillero/releases/tag/v0.1.0-beta.2), revisión `9bf17f473acd2c87d5d323c1f39fa2e5cf43ef9a`. Huella del instalador: `4B99C41F0D984297A76ADACBDE8C254E7A30D01C51C6FBFE460D8AD22038999B`; del auxiliar: `FF4F233FE5D0DEC5DBCC007931F5FDE8F13A179FC7F043A71E2C0E6715927F5E`.

`innoextract` 1.9 no reconoció las cabeceras de Inno Setup 6.7.0 (`extraccion.log`). Se utilizó el [ZIP portátil de Innounp 2.71.4](https://github.com/jrathlev/InnoUnpacker-Windows-GUI/releases/tag/ui_2_2_14), con la huella del ZIP cotejada contra la publicación, y `innounp-2.exe -e -b -u -q "-d<temporal>" "<instalador>" "*analizador_mocap_dtw.exe"`. Evidencia en `extraccion-beta2.log`, `instalador-sha256.txt` y `auxiliar-sha256.txt` bajo `H043-evidencia`.

`contrato-python.log` y `contrato-beta2.log` registran la suite `tests/verificar_analizador.py` completa con la fuente y con `--ejecutable <auxiliar-de-beta.2>`, respectivamente: ambas pasaron. `contrato-focal/` registra una ejecución directa adicional del mismo EXE y conserva stdout, la entrada sin tiempo y ambos PNG. Se comprobó el código 0, el valor 100 y que la ruta anunciada en `carpeta_graficos` contenía los dos PNG.

El banco detectó durante el ajuste una intersección de una unidad entre rótulo y cifra. Se separaron los renglones y se comprobaron los límites renderizados de cada glifo, incluido el saliente izquierdo de la A. El fixture empaquetado también necesitó declarar UTF-8 para que el informe legado conservara la tilde en «comparó» (`fixture-utf8.log`); el auxiliar de beta.2 ya emite UTF-8.

## Evidencia de aceptación

Rutas de evidencia relativas a `%LOCALAPPDATA%\Temp\opencode`.

| Criterio | Evidencia |
|---|---|
| Resumen visible y 100 % con 1 de 4 a 640 × 480 | `H009-ed2ae5a6/entrega/comparacion-640x480.log:592,888,1209` registra el Game View efectivo, la disposición y `PASS resumen`. En `resultado-640x480.png` se leen a la vez 100 %, 1 de 4, referencia 2.00 s, evaluada 20.00 s, procedencia de ambos archivos y aviso coral de demostración. |
| Legibilidad y geometría en los dos tamaños amplios | `H009-effc02f0/entrega/comparacion-1536x864.log:592,888,1194` y `comparacion-3840x1080.log:584,880,1186` confirman resolución efectiva, disposición sin cruces y `PASS resumen`. Revisé `resultado-1536x864.png` y `resultado-3840x1080.png`: cifras, etiquetas, tiempos, procedencia y limitación se leen sin desplazar y quedan por encima del visor. `H043-evidencia/dimensiones-png.txt` deja la medida real de las capturas; también se conservaron las del informe desplazado y del informe legado. |
| Informe, PNG y límites de la similitud | En la misma carpeta, `resultado-final-informe-640x480.png` llega a la ruta evaluada y muestra el resumen en la misma posición. `graficos-actuales-640x480/` conserva el PNG consolidado y el individual. Solo Codo Izq tiene barra; el informe nombra Hombro Izq, Hombro Der y Codo Der sin puntuarlos. La limitación fija distingue DTW de ritmo, técnica y seguridad. |
| Auxiliar publicado y formato legado | `comparacion-640x480.log:957` registra `PASS auxiliar anterior`, usando el EXE extraído, con respaldo Python retirado temporalmente. `resultado-auxiliar-anterior-640x480.png` conserva 100 %, 1 de 4 y 2.00 s de referencia; solo la duración evaluada figura como no disponible. `auxiliar-anterior/informe.txt:1–20` y los dos PNG vecinos conservan el detalle. `resultado-legado-640x480.png` muestra 73.25 % publicado en el informe y la barra de Codo Izq; solo cobertura y duraciones figuran como no disponibles. |
| Contrato y regresiones | `H043-evidencia/paridad-fuentes.txt` acredita que el trabajador, el ejecutor y las fuentes Python coinciden con `7e14bc8`. Las suites Python validan fórmula, argumentos, códigos, diagnósticos, JSON y PNG. H-024 y H-042 pasan en los tres tamaños: `comparacion-640x480.log:1183,1196`, `comparacion-1536x864.log:1168,1181` y `comparacion-3840x1080.log:1160,1173`, incluidos cancelación, respaldo Python y procedencia/foco de archivos. |

`H043-evidencia/preflight-final.log` registra las tres suites del arnés y el preflight verde. La importación limpia, la orquestación sin escena, perfiles y reinicio pasaron en `H009-ed2ae5a6/`: `importar.log`, `trabajo-comparacion.log`, `perfiles.log` y `reinicio.log`. La verificación final se completó por tramos, reanudando las fases de `-VerificarOverlayComparacion` en las copias importadas. Hubo dos tiempos agotados en el escritorio aislado de la primera copia; otra repetición completa sufrió un fallo nativo al copiar el asset de prueba (`H009-effc02f0/perfiles.log`, `CachedWriter::Write` → `AssetDatabase.CopyAsset`). Los dos tamaños amplios pasaron al repetir la fase de Comparación en esa segunda copia. Los logs y capturas de aceptación corresponden a los scripts finales, con el único gancho del banco para simular el selector; véase `paridad-fuentes.txt`.

La comprobación corresponde al Editor aislado con CSV sintéticos. La evidencia no incluye una prueba física ni el alcance de accesibilidad general, transición con F11 o escalado de Windows de H-044.

`H043-evidencia/limpieza.log` confirma el cierre de procesos y la retirada de copias de Unity, cachés, binarios, módulos y preferencias aisladas. Se conservaron logs, capturas, CSV sintéticos y PNG fuera de Git.

## Correcciones tras la revisión

- El lector conserva el texto de duración que publica el analizador, incluido `<0.01 s`, y pasa cada campo por separado al resumen. El límite no se convierte en un valor numérico. El dato ausente sigue vacío en el resultado y se presenta como **duración no disponible**.
- La similitud JSON se lee como número de una propiedad del objeto raíz con `JsonReaderWriterFactory` y `XElement`, APIs disponibles en .NET Standard de Unity. Se mantiene la extracción legada de `importancias`, el porcentaje anunciado por el informe cuando falta en JSON y el diagnóstico previo de informes sin similitudes. No se añadió un paquete: `System.Text.Json` no está en las referencias de .NET Standard del Editor y su Newtonsoft interno no figura en el manifiesto del proyecto.
- La regresión sin escena cubre ambos órdenes JSON, cero, dato ausente, tipos no numéricos, clave anidada, fallback legado y duración corta acompañada por otra duración corta, de 2.00 s o ausente. El recorrido de 640 × 480 compara CSV de tres muestras con el analizador real, usando 0.005 s frente a 2.00 s, invirtiendo los archivos y comparando dos duraciones cortas. El recorrido con la beta.2 conserva la comprobación del CSV sin tiempo.

En `H043-revision/`, `preflight-final.log` y `contrato-python.log` registran preflight y contrato Python correctos. `casos-cortos-python.log` acredita cinco combinaciones de duración con el productor sin cambios: en ambos sentidos frente a 2.00 s, en ambos CSV y en ambos sentidos frente a un archivo sin tiempo. Las cinco conservan el 100 % y dos PNG por análisis. `extraccion-beta2.log` registra la reextracción exclusiva del mismo auxiliar publicado y el cotejo de sus dos huellas. `H009-459ddef1/trabajo-comparacion.log:309` registra `PASS lector` en el Editor Unity 6000.5.8f1, sin abrir una escena.

En `H009-459ddef1/revision-final/comparacion-640x480.log:1010,1024,1250,1263,1276` pasan las duraciones cortas, el EXE beta.2 y las regresiones H-024, H-042 y del resumen. `duracion-corta-1-640x480.png`, `duracion-corta-2-640x480.png` y `duracion-corta-3-640x480.png` muestran `<0.01 s` en referencia, en evaluada y en ambas. `resultado-auxiliar-anterior-640x480.png` conserva solo la duración ausente como no disponible; `auxiliar-anterior/` contiene el informe y los dos PNG con el respaldo Python retirado en esa fase. También volvió a pasar la suite completa `--ejecutable` (`H043-revision/contrato-beta2.log`).

En la misma carpeta, `comparacion-1536x864.log:1196` y `comparacion-3840x1080.log:1193` registran el resumen nominal de 100 %, 1 de 4, 2.00 s y 20.00 s, junto a los `PASS` de H-024/H-042. `H043-revision/dimensiones-y-sha256-png.txt` registra las dimensiones efectivas y las huellas de las capturas de los tres tamaños. La importación, los tests sin escena, perfiles y reinicio pasaron en el banco. Se repitió la fase de Comparación sobre esa copia tras ajustar la restauración del foco en el fixture; los tres tamaños dieron código 0. `H043-revision/limpieza.log` acredita que se retiraron la copia, los auxiliares, módulos, cachés y preferencias de prueba.

El registro de hashes vigente es `H043-revision/paridad-fuentes.txt`. Coteja la copia del banco antes de limpiarla, incluido `tests/VerificarVistaComparacion.cs` (`9B7CACB46355A4D05FE0C294613478F1C4A17E7A34C047C55AF4574CEB5F6837`). El registro de la primera entrega queda como histórico. Se cotejó también que las entradas del índice siguen siendo las de la primera versión.
