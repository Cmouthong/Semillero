# H-036 — Línea base de calidad y usabilidad

**Estado:** `in_progress`, para revisión. La referencia de ambos planes es el commit de fuentes **`829b1f40df3bb6f946845e9481ac916ff17f137f`**, publicado en `main` con [CI verde](https://github.com/Cmouthong/Semillero/actions/runs/49026298280). Incluye el decodificador y simulador de H-032, el trabajo DTW de H-033, la actualización de estados de H-034 y el cálculo Python separado de H-035. El instalador público [SINCO 0.1.0-beta.2](https://github.com/Cmouthong/Semillero/releases/tag/v0.1.0-beta.2) corresponde al tag `v0.1.0-beta.2` (`9bf17f473acd2c87d5d323c1f39fa2e5cf43ef9a`).

## 1. Revisión, dependencias y aislamiento

- Windows 11 x64 (10.0.26300), PowerShell 5.1 y Unity **6000.5.8f1**. Los paquetes Unity son los del manifiesto y su lock en el commit (URP 17.5.0, Input System 1.20.0, uGUI 2.5.0). Las vistas gráficas se recorren en Game View con D3D11, en un escritorio Windows inactivo separado.
- Python 3.13.5: NumPy 2.2.2, pandas 2.3.0, SciPy 1.16.2 y Matplotlib 3.10.0 del intérprete local; fastdtw 0.3.4 del wheel en caché, instalado en un directorio temporal. PyInstaller 6.22.3 en un árbol temporal de herramientas. `entorno.log` identifica las versiones.
- `git archive` exporta la revisión exacta. A la exportación se incorpora el FBX original autorizado y su `.meta`, ya válidos en el proyecto de trabajo; `preparar_desarrollo.ps1 -DryRun` comprueba el par. `fuentes-verificadas.log` acredita los 250 blobs de entrada a Unity y que los únicos archivos adicionales son el FBX y su `.meta`; `fuentes-hash.log` registra el par y los dos assets de render. Los ajustes locales de render, `BorradorSesion` y las skills quedan fuera de la exportación.
- El banco importa una copia adicional con una identidad `MoCapHarnessH009_*` para sus PlayerPrefs y sus propios CSV. Sus ganchos aíslan la E/S serie, la publicación del CSV, el selector nativo y la codificación de vídeo. La instrumentación adicional de H-036 se aplica exclusivamente a los fixtures exportados para conservar los estados, PNG, rutas, foco y CSV; los archivos productivos del repositorio se mantienen intactos.

## 2. Repetición y alcance

La evidencia y los guiones están fuera de Git, en `%LOCALAPPDATA%\Temp\opencode\H036-evidencia\`. Desde la raíz del repositorio, con el par original ya preparado:

```powershell
.\preparar_desarrollo.ps1 -DryRun
.\init.ps1 -RequireUnity
$evidencia = "$env:LOCALAPPDATA\Temp\opencode\H036-evidencia"
& "$evidencia\repetir.ps1" -Repositorio (Get-Location).Path `
    -PyInstallerPath "$env:LOCALAPPDATA\Temp\opencode\H024-tools"
```

Si no está disponible ese árbol de herramientas, omitir `-PyInstallerPath` instala PyInstaller 6.22.3 en la carpeta temporal de la ejecución. `repetir.ps1` prepara los módulos temporales y ejecuta, desde la exportación, `python -B tests/verificar_analizador.py` con `MPLBACKEND=Agg`. Luego `instrumentar.py` completa los fixtures y se ejecuta el banco:

```powershell
.\tests\run_perfil_ejercicio.ps1 -OmitirMontaje -VerificarOverlayCaptura -VerificarOverlayComparacion
```

El primer intento (`ejecucion-3bc406ee/H009-c573c382/trabajo-comparacion.log`) encontró una regresión del banco: el fixture de H-033 copiaba solo `comparar_sesiones.py`, que desde H-035 importa `calcular_dtw.py`. Con el módulo copiado, el respaldo llegó a ejecutar el análisis; después el fixture encontró una violación de compartición al abrir con exclusividad el CSV marcador recién creado (`trabajo-comparacion-bloqueo-inicial.log`). La corrección en `tests/VerificarTrabajoComparacion.cs` copia ambos módulos y crea y escribe el marcador bajo el mismo bloqueo exclusivo. Conserva las aserciones de rechazo con y sin bloqueo y de contenido intacto. Es el único cambio de código del repositorio; no pertenece a la revisión base ni cambia las fuentes de producto. `reanudar.ps1` permitió repetir el banco sobre la segunda copia ya importada; la suite directa pasó en ambos intentos.

| Nivel | Prueba y evidencia |
|---|---|
| Directa, Python | `directa.log`: pasan el cálculo sin Matplotlib (MAE, DTW, cobertura, tiempos y entradas intactas) y la suite de CLI (perfiles, CSV legado, gráficas, JSON y errores). El ejemplo con diferencia conocida de la suite comprueba 83,33 %, 2 de 3 series y 2 s frente a 10 s. |
| Editor, sin escena | `telemetria.log` y `trabajo-comparacion.log`: decodificación y orquestación DTW en sus propias entradas, antes de los recorridos de escena. |
| Editor, escenas | Importación/compilación y recorridos con telemetría sintética. La prueba de pérdida selectiva manipula el reloj de la última lectura; la desconexión total usa el transporte simulado con el hilo y el decodificador de producción. El auxiliar onefile lento verifica el ciclo de procesos y la cancelación; la comparación conocida usa el DTW real mediante el respaldo Python. |
| Player y hardware | Esta revisión no genera ni ejecuta un Player. Siguen sin verificar el instalador, el selector Win32 real, el escalado de Windows en Player, la codificación MP4, los puertos, los nodos y el montaje físico. Las capturas no constituyen una prueba con usuarios ni una medición de precisión angular. |

| Recorrido | Entrada, resultado y artefactos |
|---|---|
| Captura nominal | Modo manual, Cadera y Muslo Izquierdo con señal sintética; iniciar y detener desde la acción de grabación. El banco comprueba `Cadera_Izq(deg)` y que Comparación recibe la ruta exacta, sin heredar una referencia de perfil. `perfiles.log` y `H036-CSV/captura-nominal.csv` (6 filas de datos, 8 columnas). |
| Pérdida de señal | Pérdida selectiva con una brecha de 251 ms y otro segmento activo: `H036-CSV/corte-segmento.csv` (6 filas, 9 columnas) conserva solo el tramo hasta el corte, las columnas fijadas al iniciar y pose con Euler no nulo. En los overlays, se corta la entrada del puerto tras una toma parcial; `H022-PNG/tramo-*.csv` conserva el tramo y excluye el sensor tardío. Comparación recibe esa ruta. |
| Reintento de guardado | El fixture falla después de cerrar el temporal y antes de publicar; no aparece un CSV parcial. El reintento conserva los bytes, evita colisiones de CSV y MP4 y recupera la acción Comparar. `perfiles.log` (`[H-029]`), `H036-CSV/reintento-antes.csv` y `H036-CSV/reintento-publicado.csv` (SHA-256 `27ab414059ca5bffdaf6e0b53444fdf135a1f0c6feaf3796d8901a87e5953515` en ambos). |
| Comparación conocida | Press banca plano sintético: la evaluada conserva solo `Codo_Izq(deg)` y multiplica por diez los tiempos. Se preservan ambas entradas (`referencia-conocida.csv` y `evaluada-conocida.csv`), `reporte-*.txt`, PNG y logs de la prueba. Resultado esperado: 100,00 % de similitud angular, cobertura de 1 de 4, referencia de 2 s y evaluada de 20 s. |

## 3. Capturas y orden de foco

Los patrones de esta tabla se repiten a **640 × 480, 1536 × 864 y 3840 × 1080**. `foco.txt` reúne los controles iniciales y los desplazamientos efectivos del `EventSystem` por flecha en cada estado y tamaño; el fixture devuelve el foco al origen antes del PNG. Los nombres internos `Guardar datos`, `BotonReiniciar` e `InputField Base` corresponden a **Grabar/Detener**, **Reiniciar** y el campo **Referencia**. El registro es de navegación de Unity con flechas; Tab y Mayús+Tab en Player no se probaron.

| Estado | PNG por tamaño | Foco de entrada y ejemplos de desplazamiento |
|---|---|---|
| Preparación | `H022-PNG/preparacion-*.png` | Campo COM: → Reintentar puerto, ← Puertos detectados, ↓ primera MAC. |
| Fallo inicial sin señal | `H022-PNG/intento-sin-senal-*.png` | Grabar: ↑ Reintentar puerto, ↓ Reiniciar. |
| Señal parcial | `H022-PNG/parcial-*.png` | Grabar: ↑ Reintentar puerto; se conserva el foco al recuperar señal. |
| Recuperación de la toma | `H022-PNG/recuperada-*.png` | Detener ocupa el mismo control; ↑ barra vertical de sensores. Reintentar puerto y los ajustes quedan inactivos durante la toma. |
| Tramo guardado | `H022-PNG/guardada-*.png` | Comparar esta sesión recibe foco: ↑ Grabar, ↓ Reiniciar. |
| Ruta larga | `ruta-larga-*.png` | Referencia: ↓ campo de sesión evaluada, o → Elegir referencia → (↓) Elegir sesión evaluada → (←) campo evaluado. |
| Resultado 1 de 4 | `resultado-*.png` | Cambiar archivos recibe foco: ↑ Volver al inicio, → barra del reporte. |

En Captura a 640 × 480, la señal parcial dice **5/6** y nombra el **Antebrazo Derecho** mientras sigue visible el aviso del intento anterior sin señal. Al volver a grabar aparece **Detener** y «Grabando · 5 sensores / 3 ángulos». Al caer el puerto, **Grabar** y **Comparar esta sesión** quedan ambos resaltados en el mismo panel. En Comparación, la ruta de 241 caracteres se conserva completa en el campo, pero a 640 × 480 la selección solo muestra el comienzo y no el nombre del CSV dentro de ese campo. En Resultados, el 100 % se presenta en la barra; cobertura y duraciones están en el reporte desplazable. El control flotante F11 se superpone a la zona inferior del reporte compacto.

Las capturas iniciales (`primeros-fotogramas/`) se conservaron junto a sus logs. En ellas se detectó que `CaptureScreenshot` capturaba al final del fotograma, después de avanzar la telemetría del fixture. Se separaron las transiciones con `Siguiente` y se volvió a capturar el reporte al inicio del desplazamiento. Estos cambios de evidencia viven en `instrumentar.py` fuera de Git; no alteran la toma, los mensajes ni la navegación de producto.

## Verificación final

- La ejecución de referencia está en `ejecucion-5541b10a/H009-137fa9e9/`; el primer intento se conserva en `ejecucion-3bc406ee/H009-c573c382/`. El banco reanudado registra `PASS` en perfiles, reinicio, H-032, H-033, H-022/H-023 y H-024; `banco-fotogramas.log` registra de nuevo los overlays verdes en los tres tamaños. `python -B "$evidencia\verificar.py" <directorio H009>` comprueba las dimensiones e integridad de los 21 PNG, asocia el foco de cada estado, contrasta las duraciones y las series de los CSV y verifica el guardado byte por byte. `verificacion-artefactos.log` registra ese resultado. Las tres capturas de Resultados muestran 100 %, 1 de 4 y 2 s frente a 20 s.
- Tras copiar `tests/VerificarTrabajoComparacion.cs` del repositorio a la copia ya importada, `fixture-repositorio-hash.log` registró el mismo SHA-256 en ambos archivos (`7f6c3b1ffda6cc4435274724489d11623b9ca4fafe07da8e613a416267855034`). `trabajo-comparacion.log` registra `[H-033] PASS orquestacion DTW sin escena` con ese archivo, sin instrumentación H-036 en esa prueba.
- `preparar_desarrollo.ps1 -DryRun` y `init.ps1 -RequireUnity` verdes al entrar y al cerrar: tres suites PowerShell, preflight Unity y solo H-036 en `in_progress` al cierre. Las advertencias de Arduino, ejecutable histórico y puertos son de inventario. Véanse `avatar-cierre.log` y `preflight-cierre.log`.
- Se conservaron ambos intentos con `conservar.ps1`, verificando los IDs `c573c382` y `137fa9e9`. Sus `limpieza.log` documentan el retiro de las copias, cachés, binarios y PlayerPrefs de prueba. Quedan los guiones, logs, PNG, reportes y CSV sintéticos fuera de Git. `git diff --check` pasó para el cambio del fixture y el estado de H-036.
