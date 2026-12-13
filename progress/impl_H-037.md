# H-037 — Continuidad y corte de la toma

**Estado:** `in_progress`, para revisión. Base: `829b1f40df3bb6f946845e9481ac916ff17f137f` con el arreglo local del banco de H-036 en `tests/VerificarTrabajoComparacion.cs`.

## Implementación

- `Tesis Unity/Assets/Scripts/ContinuidadToma.cs` y su `.meta`: política invocable sin escena. Recibe el reloj real `double`, los instantes `float` de las lecturas aceptada y actual, la vigencia y el estado de orientación. Devuelve si continúa, el motivo exacto y el punto de corte, e indica al grabador qué lecturas debe avanzar. Usa un acumulador por valor; no crea listas, delegados ni cadenas en la revisión normal.
- `Tesis Unity/Assets/Scripts/GrabadorDatosCSV.cs` conserva `TryLeerSensor` como origen de vigencia (`Time.time`, edad `< 0.25f`). Mantiene la prioridad de la pausa (`>= 0.25` en reloj real), que no consulta lecturas actuales. La brecha es `>= 0.25f`, incluso si la lectura actual está vigente. Ante fallos simultáneos se cuentan todos y se informa el más antiguo, con desempate por orden de la toma. Una brecha tiene prioridad sobre la pérdida de orientación del mismo sensor.
- Se conserva el orden después de la pose, la comprobación al detener, la salida anticipada cuando ya existe motivo y el recorte único e inclusivo (`instante <= corte`). Las lecturas válidas siguen avanzando aunque otro sensor falle en esa revisión.
- `tests/VerificarContinuidadToma.cs` y `tests/run_perfil_ejercicio.ps1`: prueba focal con `-executeMethod VerificarContinuidadToma.Ejecutar`; el banco la invoca antes de los recorridos. Se actualizan `docs/architecture.md`, `docs/verification.md` y el estado H-037 de `feature_list.json`.

## Reproducción

Desde la raíz, con el avatar original preparado y Unity 6000.5.8f1:

```powershell
.\preparar_desarrollo.ps1 -DryRun
.\init.ps1 -RequireUnity
$dependenciasTemporales = Join-Path $env:LOCALAPPDATA ("Temp\opencode\H037-python-" + [guid]::NewGuid().ToString("N"))
$wheel = @(python -m pip cache list fastdtw --format=abspath)[0]
python -m pip install --no-index --no-deps --target $dependenciasTemporales $wheel
$env:PYTHONPATH = (@($dependenciasTemporales, $env:PYTHONPATH) | Where-Object { $_ }) -join ';'
.\tests\run_perfil_ejercicio.ps1 -VerificarOverlayCaptura
```

Se usó una exportación de Git con los archivos de H-037, el par original del avatar y el fixture local de H-036. Los cambios locales de render, `BorradorSesion` y las skills quedaron fuera de esa exportación. El banco usa una segunda copia con PlayerPrefs independientes; la E/S serie es sintética y la codificación de vídeo se simula. El wheel temporal fue `fastdtw` 0.3.4 con Python 3.13.5. No se necesitó PyInstaller para estos recorridos.

## Evidencia

Directorio: `%LOCALAPPDATA%\Temp\opencode\H037-b5878734\`. La prueba adicional `python -B .\tests\verificar_analizador.py` pasó el cálculo directo y la CLI con CSV de perfiles y legados, gráficas, JSON y diagnósticos (`analizador.log`).

| Comprobación | Resultado y evidencia en `H009-53431042/` |
|---|---|
| Política sin escena | `continuidad-toma.log` (`[H-037] PASS`). Verifica el número representable inmediatamente anterior a 250 ms y el límite exacto para ambos relojes; corte y motivo para pausa, brecha (con y sin orientación), pérdida selectiva, pérdida simultánea con sensor más antiguo y empate. |
| Prefijo válido | `perfiles.log` (`[H-009] PASS`): la brecha de 251 ms del Brazo Izquierdo corta aun con una lectura reciente. Las filas posteriores a la última lectura aceptada se excluyen y se conservan las nueve columnas fijadas, el Euler no nulo y la condición sin carga. |
| Orientación y prioridad de pausa | `perfiles.log`: con montaje sintético aplicado, el tramo termina con `Sin orientación: Brazo Izquierdo` aunque siga llegando señal. Con tráfico continuo y una pausa de 320 ms se guarda con `Pausa en la captura`. Se ejecutó sin `-OmitirMontaje`. |
| Sensor tardío y CSV exacto | `captura-640x480.log`, `captura-1536x864.log`, `captura-3840x1080.log`: `[H-022]`, `[H-023]` y `[H-025] PASS` en los tres tamaños. El sexto nodo tardío no añade columnas; la desconexión del puerto simulado conserva el tramo de los cinco sensores (`Falta: Cadera y 4 más`) y Comparación recibe la ruta exacta con el perfil correspondiente. |
| Reintento y publicación | `perfiles.log` (`[H-029] PASS`): el fallo se inyecta después de cerrar el temporal. Se verifica que no quede un parcial ni aparezca Comparar antes de guardar; el reintento publica los mismos bytes con sufijo `_2`, preserva el CSV y el MP4 preexistentes y entrega la sesión a Comparación. |
| Regresiones del banco | `importar.log` acredita la importación; pasan `telemetria.log` (H-032), `trabajo-comparacion.log` (H-033 con el fixture corregido de H-036) y `reinicio.log` (persistencia del perfil). |

`avatar-cierre.log` y `preflight-cierre.log` registran la validación del avatar y `init.ps1 -RequireUnity` del cierre del arnés, con las tres suites PowerShell verdes y las advertencias de inventario esperadas. `git diff --check` pasa para los cambios de H-037; la verificación global detecta espacios finales preexistentes en `UniversalRenderPipelineGlobalSettings.asset`.

Se conservaron logs, `H022-PNG/`, `Graficos/` y `CSV-del-proyecto/` bajo `H009-53431042/`. `verificacion-artefactos.log` registra las dimensiones de los PNG comprobados, y el ancho, número de filas y SHA-256 de los CSV publicados. El tramo de corte selectivo tiene 6 filas y 9 columnas; los tres tramos de desconexión tienen 24, 24 y 23 filas, cada uno con 20 columnas. `limpieza.log` y `limpieza-fuentes.log` acreditan el retiro de las copias, cachés, temporales de Python y preferencias del banco.

El alcance cubre Unity Editor con telemetría sintética. No se generó un Player ni se probó hardware o codificación MP4.
