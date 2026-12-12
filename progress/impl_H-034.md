# H-034 — Trabajo de presentación por fotograma en Captura

## Implementación

- `Tesis Unity/Assets/Scripts/VistaCapturaMoCap.cs`: la vista conserva por índice el nombre y la MAC cruda de cada asignación y su MAC normalizada. Compara los valores al mostrar Captura, también en el primer fotograma al volver desde Ejes, y llama a la normalización solo si cambia la MAC cruda. Sigue consultando la vigencia de las lecturas en cada fotograma visible.
- Captura y Preparación comparten los textos y las reglas del puerto y de la señal. Captura conserva el último estado visible para evitar reconstruir ambos textos. El estado incluye si se reciben tramas válidas y el nombre del único segmento que falta en una señal parcial; el tráfico de nodos sin asignar no aumenta el conteo de señal.
- `Tesis Unity/Assets/Scripts/Controlador_paneles.cs`: se reutiliza el estado del vídeo en la actualización regular y se compone el texto del guardado al cambiar el mensaje, la ruta disponible o el estado de finalización de vídeo. El intervalo de comprobación del archivo, las acciones y los cambios de foco se conservan.
- `tests/VerificarVistaCaptura.cs`: el banco marca lecturas como vencidas para pasar de señal completa a parcial y cambiar el único segmento faltante con el mismo `5/6`. Después deja vencer el tráfico sin desconectar el transporte y verifica `COM24 abierto · Esperando tramas válidas`. Al volver de Ejes comprueba una asignación retirada en el fixture y, ya en Captura, su reposición con espacios y minúsculas. El resto del banco cubre los nodos no asignados, reintento, grabación, pérdida de conexión y comparación.

## Método de medición

Medición en una copia aislada del banco Unity 6000.5.8f1, en el Game View efectivo de 640 × 480 con Direct3D 11. Tramas ICM sintéticas pasan por el hilo y el decodificador de producción del COM24 simulado; el simulador ofrece un bloque de cinco nodos cada 30 ms. El perfil de press banca tiene seis segmentos asignados. Se mide la interfaz con `Señal parcial · 5/6`, `COM24 abierto · Recibe tramas` y sin grabación en curso. Se comprueba que ambos rótulos sigan estables durante las muestras.

La marca comienza al entrar en `Controlador_paneles.LateUpdate` y termina al volver de `Vista.MostrarCaptura`; incluye el cálculo que alimenta la vista y sus escrituras en los controles. El tiempo se obtiene con `Stopwatch.GetTimestamp`. Se excluyen el resto del fotograma, el procesamiento de la telemetría y el renderizado. Se descartan 60 fotogramas estables y se registran los 360 siguientes en cada ejecución; las variantes se alternan usando los mismos activos, configuración, transporte y código de medición.

La referencia usa `Controlador_paneles.cs` y `VistaCapturaMoCap.cs` de `e08d8971eda9d950384aa1b5a41a09c7401a9e76`; las demás fuentes del banco son las mismas en ambas variantes, incluidos H-032 y H-033.

Para repetir la medición, usa la ruta `Proyecto MoCap` que anuncia una nueva ejecución del banco; espera a que cierre el Editor. Desde la raíz del repositorio:

```powershell
$medicion = "$env:LOCALAPPDATA\Temp\opencode\H034-medicion"
& "$medicion\Medir.ps1" -Proyecto '<ruta de la copia>\Proyecto MoCap'
& "$medicion\Medir.ps1" -Proyecto '<ruta de la copia>\Proyecto MoCap' -Asignaciones
```

El script cambia solo los dos archivos de interfaz y el fixture de medición en esa copia y guarda un CSV y un log por ejecución. `Reverificar.ps1` restaura los archivos sin instrumentación en esa copia y vuelve a ejecutar el banco.

## Resultados

| Ejecución | Fotogramas | Mediana | p95 |
|---|---:|---:|---:|
| `antes-1` | 360 | 17,7 µs | 27,5 µs |
| `despues-1` | 360 | 8,4 µs | 12,0 µs |
| `antes-2` | 360 | 16,1 µs | 23,3 µs |
| `despues-2` | 360 | 8,4 µs | 13,1 µs |

La mediana del tramo de presentación bajó un 48–53 % en estas dos repeticiones. El resultado corresponde a Captura con señal parcial estable en este Editor; no mide FPS, el coste del fotograma completo ni el guardado de una toma.

En dos ejecuciones separadas (`antes-gc`, `despues-gc`), `ProfilerRecorder` registró el marcador `GC.Alloc` solo en el hilo principal y solo entre las mismas dos marcas. El control con arreglos de 1024 y 2048 bytes produjo un evento por arreglo. Los 360 fotogramas de la referencia registraron **13 asignaciones por fotograma** (4.680 eventos); los 360 con el cambio registraron **0**. El contador de .NET `GC.GetAllocatedBytesForCurrentThread()` había devuelto cero en ambas variantes pese a los eventos detectados por Unity. En este Editor el marcador devuelve tiempo, por lo que el resultado de memoria se expresa en eventos, sin estimar bytes.

## Verificación

```powershell
.\preparar_desarrollo.ps1 -DryRun
.\init.ps1 -RequireUnity
.\tests\run_perfil_ejercicio.ps1 -OmitirMontaje -VerificarOverlayCaptura `
  -PythonPath "$env:LOCALAPPDATA\Temp\opencode\H006-c3e644ed\python"
```

El avatar original estaba preparado y `init.ps1 -RequireUnity` pasó las tres pruebas del arnés y el preflight. El banco aislado importó el proyecto y pasó decodificación H-032, orquestación DTW H-033, perfiles, reinicio y los recorridos H-022/H-023 de Captura a 640 × 480, 1536 × 864 y 3840 × 1080. No se usó hardware ni se codificó vídeo.

Una primera repetición en la misma copia encontró CSV del recorrido anterior: el grabador rechazó correctamente la toma sin señal, pero la aserción del banco también exigía un directorio de grabaciones vacío. Para repetir la verificación, `Reverificar.ps1` archiva las sesiones previas fuera de la copia antes de ejecutar el banco.

La repetición sin instrumentación pasó H-009, H-029, H-032, H-033 y, en los tres tamaños, H-022/H-023 y las dos comprobaciones nuevas H-034 (cambio de faltante y caducidad, y reasignación tras volver de Ejes). `init.ps1 -RequireUnity` volvió a pasar al cierre.

## Evidencia

- `%LOCALAPPDATA%\Temp\opencode\H034-medicion`: instrumentación reproducible, CSV de muestras y logs de las seis ejecuciones.
- `%LOCALAPPDATA%\Temp\opencode\H009-e082c9da`: logs del banco inicial, comprobación sobre las fuentes finales en `final`, capturas de pantalla en `H022-PNG` y grabaciones sintéticas archivadas.

Los procesos del Editor de la copia quedaron cerrados y se retiraron el proyecto y sus cachés temporales.
