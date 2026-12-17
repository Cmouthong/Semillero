# Registro y análisis de sesiones

Referencia técnica de formatos y auxiliares. El formato del CSV, el diagnóstico y la salida JSON del analizador están versionados en el [contrato de sesión y análisis](../../docs/contrato-sesion.md). Para operar SINCO sigue la [guía de usuario](Perfiles%20de%20ejercicio.md); para instalar y verificar Unity, consulta la [guía técnica](../../docs/architecture.md).

## Qué registra Captura

`GrabadorDatosCSV` fija al inicio los sensores asignados con una lectura de menos de 250 ms. Si no hay ninguno, Captura pide reintentar y no crea un CSV. Toma una muestra por fotograma después de actualizar la pose del avatar. Si un sensor incluido queda sin tramas durante 250 ms, deja de entregar una orientación que el avatar pueda aplicar al hueso, o se cierra el puerto, la toma termina y descarta las filas posteriores a la última muestra válida del segmento que determina el corte. Una trama recibida en el primer fotograma tras la brecha no reanuda la toma. Si el propio Editor pasa 250 ms sin registrar la pose, se guarda el tramo con el aviso **Pausa en la captura**, incluso si el receptor sigue transmitiendo. Los sensores que lleguen tarde no cambian las columnas. El umbral de grabación es más estricto que el indicador general **En línea**, que usa un segundo.

Al detener, se escribe `Registros_MoCap/SesionMoCap_YYYY-MM-DD_HH-mm-ss-fff.csv`. La carpeta está junto a `Assets` en el Editor y junto al ejecutable en la aplicación de Windows.

- El CSV usa comas como separador y punto decimal. `Tiempo(s)` es el tiempo transcurrido desde el inicio de la grabación, en segundos. El nombre del archivo identifica la sesión, pero no determina si el analizador lo acepta.
- Los encabezados articulares terminan en `(deg)`. Se requieren cadera y muslo para la cadera, muslo y pierna para la rodilla, pierna y pie para el tobillo, cadera y brazo para el hombro (cuya referencia es el torso bajo), y brazo y antebrazo para el codo. La cadera se guarda como `Cadera(deg)` si ambos muslos tienen señal; si solo uno la tiene, se guarda `Cadera_Izq(deg)` o `Cadera_Der(deg)`. Para rodilla y codo, segmentos alineados y con el mismo sentido dan un ángulo cercano a 0°. Son ángulos del avatar.
- Las columnas `…_EulerX(deg)`, `…_EulerY(deg)` y `…_EulerZ(deg)` contienen la orientación de los sensores incluidos y no se usan para DTW. Los CSV nuevos no rellenan rotaciones faltantes con cero. En archivos anteriores un cero puede representar una medida o un dato de relleno; el analizador conserva la compatibilidad con esos archivos. Si la nueva toma solo tiene telemetría, Captura muestra la ruta del CSV y no ofrece el acceso directo a Comparación.
- `SinCargaExterna=1` identifica una sesión marcada en el menú; los archivos sin esa columna también son válidos. El analizador abre CSV por contenido, de cualquier nombre, e incluye las cabeceras antiguas de caderas separadas o con `Cadera(deg)`.

## Qué compara el analizador

FastDTW aproxima el alineamiento Dynamic Time Warping de las secuencias de cada articulación reconocida presente en ambos archivos. Calcula el error angular absoluto medio (MAE) de los pares alineados. El parecido por articulación es `100 × (1 − MAE / tolerancia)`, limitado a 0–100, con `tolerancia = max(5°, 0,30 × (máximo − mínimo de la referencia))`. El resultado global es la media de las articulaciones comparadas. Como la escala depende de la referencia, intercambiar ambos archivos puede cambiar el porcentaje.

Usa cabeceras exactas: `Cadera(deg)` o `Cadera_Izq(deg)` y `Cadera_Der(deg)`, y `Rodilla`, `Tobillo`, `Hombro` o `Codo` con sufijo `_Izq(deg)` o `_Der(deg)`. Se exige al menos una fila y una articulación en común. Los valores de las columnas comparadas (o usadas para derivarlas) deben ser numéricos y finitos. Una sola muestra es válida para el cálculo, pero no describe un movimiento. Si ambos CSV tienen las dos caderas, se comparan por separado. Si uno tiene solo `Cadera(deg)` y el otro permite obtener un promedio, se compara una sola vez por promedio; no se pueden inferir asimetrías a partir de ese resultado. Si ambos comparten solo una cadera lateral y no se puede comparar el promedio, se compara ese lado.

La **cobertura de la referencia** se expresa como series comparadas sobre series angulares reconocidas en la referencia. El reporte enumera las series de referencia que quedaron fuera. Si ambos lados de la cadera se reducen a un promedio bilateral para comparar, el promedio cuenta como una sola serie en ambos números. Si la referencia trae el promedio y un único lado, cuenta cada uno por separado.

La **duración registrada** de cada CSV es la diferencia entre su último y primer `Tiempo(s)` si tiene un tiempo numérico y finito por fila, nunca retrocede y abarca un intervalo positivo. Si falta el tiempo, es inválido o solo hay una muestra, la duración aparece como **no disponible**. Los PNG usan segundos cuando ambos CSV tienen tiempos utilizables; si cualquiera falla esa comprobación, ambos se grafican por número de muestra. FastDTW toma las series en orden de fila: no compara ritmos ni sincroniza sensores mediante `Tiempo(s)`.

Los PNG muestran las curvas de entrada, no los pares deformados por DTW. La aplicación muestra el reporte y las barras; el analizador escribe un PNG por articulación y uno consolidado con porcentaje, cobertura y duraciones bajo `Registros_MoCap/Graficos/Sesion_<fecha>_<n>/`. El porcentaje depende de la referencia, la señal, el montaje y las series comunes; no cuantifica calidad técnica validada, fuerza, carga ni potencia. `SinCargaExterna` no interviene en el cálculo.

`calcular_dtw.py` compara dos `DataFrame` y devuelve las similitudes, el MAE, la cobertura y las series con sus tiempos utilizables. `comparar_sesiones.py` lee los CSV, imprime el informe y genera los PNG.

La sección **Repeticiones y tempo** del informe de Resultados usa solo el CSV evaluado y la serie angular que declara el perfil activo. Muestra ciclos completos, parciales de borde descartados y duraciones de ida, pausa detectada y vuelta. Con cobertura insuficiente explica el motivo en lugar de mostrar un conteo. Un auxiliar anterior puede mostrar similitud y gráficas sin estas métricas. Consulta la [definición por perfil y sus límites](../../docs/contrato-sesion.md#repeticiones-y-tempo-extensión-h-062).

En **Rango de movimiento y diferencia bilateral**, cada repetición completa muestra el mínimo, el máximo y la amplitud en grados para las series del CSV evaluado con todas sus muestras válidas. La diferencia bilateral es el promedio de la separación angular absoluta entre izquierda y derecha en las mismas filas. La sección indica la cobertura por serie y por par. El promedio publicado de cadera puede tener su propio rango, pero no representa ningún lado. Estas medidas describen los ángulos del avatar y no evalúan técnica ni seguridad. Consulta el [cálculo y la compatibilidad](../../docs/contrato-sesion.md#rango-de-movimiento-y-diferencia-bilateral-extensión-h-063).

## Preparar el analizador

Unity prefiere `codigos python/analizador_mocap_dtw.exe` si existe. En su ausencia, ejecuta `comparar_sesiones.py` con `python.exe`. Si trasladas el respaldo Python manualmente, conserva `calcular_dtw.py` y `analizar_repeticiones.py` al lado del script. Instala las dependencias en el intérprete que deba usar Unity:

```powershell
Get-Command python.exe
python -m pip install numpy pandas scipy matplotlib fastdtw
python -c "import numpy, pandas, scipy, matplotlib, fastdtw"
```

Si usas un entorno virtual, haz accesible su `python.exe` mediante el `PATH` que hereda Unity al arrancar, o genera el auxiliar autónomo. La instalación de `fastdtw` puede necesitar compilación si `pip` no encuentra un wheel compatible. Si falla, comprueba el error de compatibilidad o compilación para ese Python; también puedes usar un auxiliar generado a partir de estas fuentes en otro equipo Windows. Si tienes un `.exe` local que falla, actualízalo o retíralo de `codigos python/` para usar el script: la preferencia del ejecutable no es un reintento automático con Python cuando el `.exe` falla.

## Probar el analizador sin sensores

La [demostración en Unity](Perfiles%20de%20ejercicio.md#demostración-sin-sensores) abre dos CSV incluidos de press banca plano. Para generar otros ejemplos y compararlos desde la consola, abre PowerShell en una **copia de trabajo** y, desde la raíz del repositorio, ejecuta:

```powershell
Set-Location '.\Tesis Unity'
python '.\codigos python\generar_datos_prueba.py'
python '.\codigos python\comparar_sesiones.py'
```

El generador crea los dos `Ejemplo_sintetico_*.csv` en `Registros_MoCap/` y se niega a sobrescribirlos. El analizador sin argumentos usa esos nombres y genera las gráficas junto a ellos. Para usar otros archivos, pasa sus rutas (preferiblemente absolutas), primero la referencia y luego la sesión evaluada. El generador acepta `--salida` para otra carpeta; eso no cambia el destino de gráficas, que el analizador resuelve desde la ubicación del script o del ejecutable. La [suite DTW](../../docs/verification.md#unity) repite esto en una carpeta temporal.

## Preparar el auxiliar autónomo

Con los requisitos del analizador instalados, desde la raíz del repositorio, en una copia de trabajo Windows:

```powershell
Set-Location '.\Tesis Unity'
python -m pip install pyinstaller
python '.\codigos python\compilar_analizador.py'
```

Se genera `codigos python/analizador_mocap_dtw.exe` desde las fuentes locales, incluidos los módulos de DTW y repeticiones importados por el script. Si ya tienes un auxiliar anterior, recompílalo para disponer de las métricas nuevas, o retíralo de esa carpeta para usar el script actualizado. El postprocesador de Windows copia el auxiliar si lo encuentra y también el respaldo Python. El anterior `comparar_sesiones.exe` queda fuera del flujo. La receta prepara el auxiliar; la validación del distribuible completo de Windows sigue en pausa.

## Preparar el codificador de vídeo

Al detener la captura, el grabador conserva los JPEG temporales mientras se guarda el CSV. Una vez publicado el CSV, `GrabadorVideoMoCap` pide a `codigos python/compilar_video.exe` que genere `Videos/MoCap_Video_<id-de-sesión>.mp4` con el mismo ID, incluido el sufijo si hubo una colisión de nombre. Si se descarta el CSV, el vídeo recibe un ID independiente. Si falta el ejecutable, el grabador intenta lanzar `codigos python/compilar_video.py` con Python. Para esa ruta, instala `opencv-python` en el intérprete que lance Unity (`python`, `py` o `python3`). OpenCV utiliza `VideoWriter` con el códec `mp4v`; el grabador no invoca un `ffmpeg.exe` externo. En Windows, el paquete de OpenCV aporta la DLL de su backend FFmpeg.

Si no aparece el MP4, revisa `[VIDEO ENCODER]` en el log. Si quedan archivos `frame_*.jpg`, copia su carpeta antes de reintentar: el codificador elimina los JPEG que procesa. Desde `Tesis Unity`, pasa la carpeta de la copia como primer argumento y un archivo de salida como segundo, por ejemplo:

```powershell
python '.\codigos python\compilar_video.py' '.\CopiaDeFotogramas' '.\Videos\Recuperado.mp4'
```

Abre el MP4 resultante para comprobar que se puede reproducir. El CSV guardado es independiente del vídeo.

Para preparar el ejecutable, usa el mismo intérprete para instalar OpenCV y PyInstaller. Desde la raíz del repositorio, en una copia de trabajo Windows:

```powershell
Set-Location '.\Tesis Unity\codigos python'
python -m pip install opencv-python pyinstaller
python -m PyInstaller --distpath .\dist --workpath .\dist\build .\compilar_video.spec
Copy-Item '.\dist\compilar_video.exe' '.\compilar_video.exe'
```

El `.spec` empaqueta `compilar_video.py`; Unity busca el resultado junto al script, fuera de `dist`. El postprocesador copia el ejecutable cuando está presente y el script de respaldo.

Las notas de versiones y flujos anteriores están en el [archivo histórico de Unity](../../references/unity-legacy/).
