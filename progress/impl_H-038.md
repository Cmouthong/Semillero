# H-038 — Señal actual y última toma

**Estado:** `in_progress`, para revisión. Base: `79071b4`, con la referencia visual local de H-036 (`829b1f4`).

## Implementación

- `VistaCapturaMoCap.cs`: Preparación agrupa el diagnóstico de COM y las tramas válidas en **Receptor USB**. **Sensores asignados** cuenta las asignaciones válidas, muestra cuántas faltan y conserva los errores por fila. La misma lectura de cada MAC válida decide su estado, el conteo y la primera fila sin señal. El botón **Ver sensores sin señal** consulta de nuevo al pulsar y usa el foco de la MAC para desplazar la lista, sin activar la edición.
- `FocoCapturaMoCap.cs`: se reutiliza el desplazamiento de `OnSelect` cuando se pide enfocar una fila que ya está seleccionada. Si se recupera espontáneamente la señal con el atajo enfocado, uGUI conserva la selección hasta que la persona navega a otro control.
- `VistaCapturaMoCap.cs`, `Controlador_paneles.cs` y `GrabadorDatosCSV.cs`: se separan **Señal actual** y **Última toma o intento**, con un rótulo de **Estado de la toma** mientras está activa o aún no ha empezado la primera. El mismo booleano de Comparación resuelve visibilidad y jerarquía: **Comparar esta sesión** destaca cuando es posible y **Grabar nueva** queda accesible en la posición de **Grabar**. **Detener** usa coral y el reintento de CSV usa cian. El único cambio en el grabador es nombrar su mensaje inicial para que la vista lo pueda reconocer.
- `tests/VerificarVistaCaptura.cs`, `tests/run_perfil_ejercicio.ps1`, `docs/app_flow.md`, `docs/verification.md` y `feature_list.json`: banco ampliado, documentación de operación y estado del arnés.

## Reproducción

Usar Unity 6000.5.8f1. Desde la raíz, con el avatar original preparado:

```powershell
.\preparar_desarrollo.ps1 -DryRun
.\init.ps1 -RequireUnity
$dependencias = Join-Path $env:LOCALAPPDATA ("Temp\opencode\H038-python-" + [guid]::NewGuid().ToString("N"))
$wheel = @(python -m pip cache list fastdtw --format=abspath)[0]
python -m pip install --no-index --no-deps --target $dependencias $wheel
.\tests\run_perfil_ejercicio.ps1 -VerificarOverlayCaptura -PythonPath $dependencias
```

El banco se lanzó con las fuentes rastreadas de `79071b4`, los cambios de H-038 y el par autorizado del avatar. El montaje y la E/S serie son sintéticos; la codificación de vídeo está simulada. Se usó Python 3.13.5 con FastDTW 0.3.4 instalado desde el wheel en caché, fuera de Git.

`python -B .\tests\verificar_analizador.py` pasó el cálculo directo y la CLI con los datos de perfiles, CSV legados, cobertura, gráficas, JSON y diagnósticos (`analizador.log`). El preflight de entrada y el de cierre pasaron, con las tres suites PowerShell y las advertencias esperadas del inventario.

## Evidencia

Raíz: `%LOCALAPPDATA%\Temp\opencode\H038-4d45c834\`.

El banco completo (`banco-final.log`, `H009-7b893e5d/`) pasó sin `-OmitirMontaje`. `importar.log` registra la importación y compilación del Editor. Pasaron el decodificador H-032, la continuidad H-037, la orquestación DTW H-033, perfiles, reinicio y las comprobaciones H-022/H-023/H-025/H-038 a **640 × 480, 1536 × 864 y 3840 × 1080**. Los tres logs de Captura registran también los casos de H-034 para cambio del segmento faltante, caducidad y reasignación desde Ejes.

| Criterio | Comprobación |
|---|---|
| Receptor y asignaciones | Tráfico válido sin asignar con 0 de 6 en línea; 1, 5 y 6 en línea; duplicados conservados como error de fila. El atajo desplaza hasta la última fila cuando es la primera afectada, incluso si ya tenía foco. Se conservan su texto, el resto del borrador, el orden y el COM. Recuperar señal con el atajo enfocado no cambia la selección. |
| Toma y acción | La recuperación de señal conserva el mensaje del intento fallido y el foco de **Grabar**. Con señal parcial válida se puede grabar, y **Detener** queda en coral; la espera de CSV y vídeo y la disponibilidad real de **Comparar esta sesión** siguen pasando en el banco. Al fallar el guardado se distingue **Reintentar CSV** y sigue disponible **Descartar CSV**. |
| Tramo y entrega | El sexto sensor llega tarde sin ampliar las columnas de la toma. Se inyecta un fallo tras cerrar el temporal: no aparece un CSV parcial ni se ofrece comparar. El reintento guarda el tramo con los mismos bytes del temporal; Comparación recibe exactamente esa ruta y conserva el perfil. El recorrido H-029 también verifica colisiones y retirada/restauración del CSV. |

La revisión compacta comparó los PNG con la base H-036. El selector de puertos conserva espacio para sus dos líneas y la ayuda de señal tiene altura propia antes de la lista. A 640 × 480, **Recibe tramas** se lee junto a **0 de 6 en línea**, y la fila afectada queda completamente visible tras el atajo. La captura deja a la vista la causa de la interrupción y el nombre del CSV, con **Comparar esta sesión** en cian y **Grabar nueva** disponible en tinta. Los controles conservan el avatar en el centro. `paleta-compacta.log` registra muestras de los colores en esos PNG.

La repetición con el fixture final pasó también en los tres tamaños (`H009-59e75cb0/captura-evidencia-*.log`). Comprueba el acceso por flechas desde **Reintentar puerto** hasta el atajo y entre **Grabar nueva** y **Comparar esta sesión**. En `H009-59e75cb0/H022-PNG/parcial-640x480.png` se lee a la vez **Señal parcial · 5/6**, **Falta: Antebrazo Derecho** y el intento previo sin señal. El banco espera a que se capture ese estado antes de inyectar el sexto sensor.

`verificacion-artefactos.log` y `verificacion-overlay-final.log` registran dimensiones de PNG y huellas SHA-256 de los CSV. Los tramos de la repetición tienen 24, 24 y 23 filas respectivamente, todos con 20 columnas. Se conservaron los logs, PNG, gráficos y CSV sintéticos. Los `limpieza.log` de ambos bancos y `limpieza-fuentes.log` registran el retiro de las copias, las cachés y los temporales de Unity y Python, y las preferencias aisladas.

La comprobación de modo de pantalla usa el botón **Pantalla completa (F11)** y su preferencia, como en H-022. El alcance es Unity Editor y el Game View de un escritorio aislado; no se generó un Player ni se usaron puertos físicos o el codificador MP4.
