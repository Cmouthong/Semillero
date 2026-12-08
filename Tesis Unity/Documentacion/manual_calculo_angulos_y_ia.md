# Registro y análisis de sesiones

## Qué registra Captura

`GrabadorDatosCSV` toma una muestra por fotograma mientras al menos un sensor asignado haya enviado datos en el último segundo. Si no hay señal al iniciar, Captura pide reintentar y no crea una sesión. Si se pierde toda la señal durante la grabación, la sesión termina y conserva las muestras anteriores a la detección de la pérdida, si las hay. Una grabación con señal parcial puede contener ángulos estimados del avatar; verifica los paneles de los sensores que necesites antes de grabar.

Al detener, se escribe `Registros_MoCap/SesionMoCap_YYYY-MM-DD_HH-mm-ss-fff.csv`. La carpeta está junto a `Assets` en el Editor y junto al ejecutable en la aplicación de Windows. El cambio se aplica a las nuevas grabaciones; un CSV anterior sin indicador de señal no permite distinguir una pose quieta de la falta de telemetría.

- `Tiempo(s)` es el tiempo transcurrido desde el inicio de la grabación.
- Los encabezados articulares terminan en `(deg)`. El grabador calcula el ángulo entre segmentos del avatar: torso y muslo para `Cadera(deg)` (promedio bilateral); segmentos contiguos de pierna para rodilla y tobillo; torso y brazo para hombro; brazo y antebrazo para codo. Para rodilla y codo, segmentos alineados y con el mismo sentido dan un ángulo cercano a 0°.
- Las columnas `…_EulerX(deg)`, `…_EulerY(deg)` y `…_EulerZ(deg)` contienen la orientación del sensor; no se usan para DTW. Una articulación del avatar puede depender de huesos que no tengan datos directos, por ejemplo el tobillo cuando solo se monitorea la pierna.
- `SinCargaExterna=1` identifica una sesión marcada en el menú; los archivos sin esa columna también son válidos. El analizador abre CSV por contenido, de cualquier nombre, e incluye las cabeceras antiguas de caderas separadas o con `Cadera(deg)`.

## Qué compara el analizador

Dynamic Time Warping (DTW) alinea las secuencias de ángulos de cada articulación presente en ambos archivos. El analizador calcula el error angular absoluto medio sobre los pares alineados. El parecido se expresa entre 0 y 100 tomando como escala el 30 % del rango angular de la referencia, con un mínimo de 5°. El valor global promedia las articulaciones comparadas. Una sola muestra finita es una comparación válida; se rechazan los CSV sin muestras o con valores no numéricos. Si ambos CSV tienen las dos caderas, se comparan por separado. Si uno solo tiene `Cadera(deg)`, se compara una sola vez con el promedio del otro CSV (calculado a partir de sus dos lados si hace falta). El promedio no permite inferir asimetrías.

La aplicación muestra el reporte y las barras de similitud, y el analizador escribe gráficas individuales y una consolidada bajo `Registros_MoCap/Graficos/`. El porcentaje depende de la referencia y del montaje. No cuantifica calidad técnica validada, fuerza, carga ni potencia.

## Probar en Windows sin sensores

Desde `Tesis Unity`, en un entorno Python con las dependencias instaladas:

```powershell
python -m pip install numpy pandas scipy matplotlib fastdtw
python '.\codigos python\generar_datos_prueba.py'
python '.\codigos python\comparar_sesiones.py'
```

Con Python y esas dependencias accesibles desde `PATH`, inicia el Editor, elige **Configuración manual**, abre **Comparar datos** y pulsa **Iniciar** para usar los dos archivos sintéticos predeterminados. También puedes seleccionar otros CSV con los botones de archivo o pasar sus rutas como dos argumentos al analizador.

## Preparar el auxiliar autónomo

En Windows ejecuta:

```powershell
python -m pip install pyinstaller
python '.\codigos python\compilar_analizador.py'
```

Se genera `codigos python/analizador_mocap_dtw.exe` desde las fuentes locales. Unity usa ese auxiliar si está presente y, en su ausencia, ejecuta `comparar_sesiones.py` con `python.exe`. El postprocesador copia los auxiliares aprobados desde el proyecto a una entrega de Windows; usa una carpeta de salida limpia para evitar arrastrar grabaciones o resultados locales. El anterior `comparar_sesiones.exe` queda fuera del flujo.

## Preparar el codificador de vídeo

Al detener la captura, `GrabadorVideoMoCap` toma los JPEG temporales y pide a `codigos python/compilar_video.exe` que genere `Videos/MoCap_Video_<id-de-sesión>.mp4`. Si falta el ejecutable, intenta lanzar `codigos python/compilar_video.py` con Python. Para esa ruta, instala `opencv-python` en el intérprete que lance Unity (`python`, `py` o `python3`). OpenCV utiliza `VideoWriter` con el códec `mp4v`; el grabador no invoca un `ffmpeg.exe` externo. En Windows, el paquete de OpenCV aporta la DLL de su backend FFmpeg.

Para preparar el ejecutable, usa el mismo intérprete para instalar OpenCV y PyInstaller. Desde `Tesis Unity`:

```powershell
Set-Location '.\codigos python'
python -m pip install opencv-python pyinstaller
python -m PyInstaller --distpath .\dist --workpath .\dist\build .\compilar_video.spec
Copy-Item '.\dist\compilar_video.exe' '.\compilar_video.exe'
```

El `.spec` empaqueta `compilar_video.py`; Unity busca el resultado junto al script, fuera de `dist`. El postprocesador copia el ejecutable cuando está presente y el script de respaldo.

Las notas de versiones y flujos anteriores están en el [archivo histórico de Unity](../../references/unity-legacy/).
