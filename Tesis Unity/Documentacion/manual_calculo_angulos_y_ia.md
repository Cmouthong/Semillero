# Registro y análisis de sesiones

Referencia técnica de formatos y auxiliares. Para operar SINCO sigue la [guía de usuario](Perfiles%20de%20ejercicio.md); para instalar y verificar Unity, consulta la [guía técnica](../../docs/architecture.md).

## Qué registra Captura

`GrabadorDatosCSV` toma una muestra por fotograma mientras al menos un sensor asignado haya enviado datos en el último segundo. Si no hay señal al iniciar, Captura pide reintentar y no crea una sesión. Si se pierde toda la señal durante la grabación, la sesión termina y conserva las muestras anteriores a la detección de la pérdida, si las hay. Con señal parcial, en cambio, la grabación continúa y puede contener ángulos estimados del avatar. El CSV actual no guarda ningún indicador de señal por fila ni por slot; verifica los paneles de los sensores que necesites antes de grabar.

Al detener, se escribe `Registros_MoCap/SesionMoCap_YYYY-MM-DD_HH-mm-ss-fff.csv`. La carpeta está junto a `Assets` en el Editor y junto al ejecutable en la aplicación de Windows.

- El CSV usa comas como separador y punto decimal. `Tiempo(s)` es el tiempo transcurrido desde el inicio de la grabación, en segundos. El nombre del archivo identifica la sesión, pero no determina si el analizador lo acepta.
- Los encabezados articulares terminan en `(deg)`. El grabador calcula el ángulo entre segmentos del avatar: torso y muslo para `Cadera(deg)` (promedio bilateral); segmentos contiguos de pierna para rodilla y tobillo; torso y brazo para hombro; brazo y antebrazo para codo. Para rodilla y codo, segmentos alineados y con el mismo sentido dan un ángulo cercano a 0°.
- Las columnas `…_EulerX(deg)`, `…_EulerY(deg)` y `…_EulerZ(deg)` contienen la orientación del sensor y no se usan para DTW. Si el sensor no tiene una lectura reciente, se escriben ceros en sus tres columnas. Una lectura válida también puede dar cero, por lo que un cero por sí solo no demuestra que faltó señal. Una articulación del avatar puede depender de huesos que no tengan datos directos, por ejemplo el tobillo cuando solo se monitorea la pierna.
- `SinCargaExterna=1` identifica una sesión marcada en el menú; los archivos sin esa columna también son válidos. El analizador abre CSV por contenido, de cualquier nombre, e incluye las cabeceras antiguas de caderas separadas o con `Cadera(deg)`.

## Qué compara el analizador

FastDTW aproxima el alineamiento Dynamic Time Warping de las secuencias de cada articulación reconocida presente en ambos archivos. Calcula el error angular absoluto medio (MAE) de los pares alineados. El parecido por articulación es `100 × (1 − MAE / tolerancia)`, limitado a 0–100, con `tolerancia = max(5°, 0,30 × (máximo − mínimo de la referencia))`. El resultado global es la media de las articulaciones comparadas. Como la escala depende de la referencia, intercambiar ambos archivos puede cambiar el porcentaje.

Usa cabeceras exactas: `Cadera(deg)` o `Cadera_Izq(deg)` y `Cadera_Der(deg)`, y `Rodilla`, `Tobillo`, `Hombro` o `Codo` con sufijo `_Izq(deg)` o `_Der(deg)`. Se exige al menos una fila y una articulación en común. Los valores de las columnas comparadas (o usadas para derivarlas) deben ser numéricos y finitos. Una sola muestra es válida para el cálculo, pero no describe un movimiento. Si ambos CSV tienen las dos caderas, se comparan por separado. Si uno tiene solo `Cadera(deg)` y el otro permite obtener un promedio, se compara una sola vez por promedio; no se pueden inferir asimetrías a partir de ese resultado. Si ambos comparten solo una cadera lateral y no se puede comparar el promedio, se compara ese lado.

`Tiempo(s)` sirve de eje en los PNG cuando ambos archivos lo incluyen; de lo contrario, se grafica por número de muestra. FastDTW toma las series en orden de fila: no compara ritmos ni sincroniza sensores mediante `Tiempo(s)`. Los PNG muestran las curvas de entrada, no los pares deformados por DTW. La aplicación muestra el reporte y las barras; el analizador escribe un PNG por articulación y uno consolidado bajo `Registros_MoCap/Graficos/Sesion_<fecha>_<n>/`. El porcentaje depende de la referencia, la señal, el montaje y las articulaciones comunes; no cuantifica calidad técnica validada, fuerza, carga ni potencia. `SinCargaExterna` no interviene en el cálculo.

## Preparar el analizador

Unity prefiere `codigos python/analizador_mocap_dtw.exe` si existe. En su ausencia, ejecuta `comparar_sesiones.py` con `python.exe`. Para usar el script, instala las dependencias en el intérprete que deba usar Unity:

```powershell
Get-Command python.exe
python -m pip install numpy pandas scipy matplotlib fastdtw
python -c "import numpy, pandas, scipy, matplotlib, fastdtw"
```

Si usas un entorno virtual, haz accesible su `python.exe` mediante el `PATH` que hereda Unity al arrancar, o genera el auxiliar autónomo. La instalación de `fastdtw` puede necesitar compilación si `pip` no encuentra un wheel compatible. Si falla, comprueba el error de compatibilidad o compilación para ese Python; también puedes usar un auxiliar generado a partir de estas fuentes en otro equipo Windows. Si tienes un `.exe` local que falla, actualízalo o retíralo de `codigos python/` para usar el script: la preferencia del ejecutable no es un reintento automático con Python cuando el `.exe` falla.

## Probar el analizador sin sensores

La [demostración en Unity](Perfiles%20de%20ejercicio.md#demostración-sin-sensores) usa un CSV incluido. Para generar dos señales sintéticas distintas desde la consola, abre PowerShell en una **copia de trabajo** y, desde la raíz del repositorio, ejecuta:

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

Se genera `codigos python/analizador_mocap_dtw.exe` desde las fuentes locales. El postprocesador de Windows copia este auxiliar si lo encuentra y también el respaldo Python. El anterior `comparar_sesiones.exe` queda fuera del flujo. La receta prepara el auxiliar; la validación del distribuible completo de Windows sigue en pausa.

## Preparar el codificador de vídeo

Al detener la captura, `GrabadorVideoMoCap` toma los JPEG temporales y pide a `codigos python/compilar_video.exe` que genere `Videos/MoCap_Video_<id-de-sesión>.mp4`. Si falta el ejecutable, intenta lanzar `codigos python/compilar_video.py` con Python. Para esa ruta, instala `opencv-python` en el intérprete que lance Unity (`python`, `py` o `python3`). OpenCV utiliza `VideoWriter` con el códec `mp4v`; el grabador no invoca un `ffmpeg.exe` externo. En Windows, el paquete de OpenCV aporta la DLL de su backend FFmpeg.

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
