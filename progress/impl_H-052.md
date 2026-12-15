# H-052 — Precisión de los intervalos del receptor

`PoliticaIntervaloMuestra` guarda el último timestamp aceptado como `uint` por sensor. Resta en milisegundos, módulo 2³² mediante `unchecked`; solo convierte a segundos los avances de 1 a 150 ms, incluido el cruce de `uint`. Se conservan los límites de 3 y 35 ms.

| Caso | Intervalo | Referencia del sensor |
|---|---|---|
| Primera muestra con timestamp | Nominal | Se inicializa |
| Mismo tick exacto | 4 ms | Se conserva |
| Avance modular de 1 a 150 ms | Delta, acotado a 3–35 ms | Avanza |
| Retroceso modular de 1 a 150 ms | Nominal | Se conserva |
| Otro salto (p. ej., hueco largo o reinicio evidente) | Nominal | Se reancla al tick recibido |

Se mantuvo la ventana simétrica propuesta de 150 ms. Reanclar también ante un retroceso breve haría que la siguiente trama válida contara de nuevo parte del tiempo, incluido el caso de una trama tardía del lado anterior al cruce. Esperar confirmación de varios paquetes ante saltos grandes retrasaría la recuperación de un reinicio o un hueco. Usar el intervalo de llegada mezclaría el tiempo del receptor con la espera en la cola serial. La trama ASCII no contiene indicador de reinicio ni secuencia: un reinicio compatible con un avance modular válido o con un retroceso breve es ambiguo. Una trama atrasada más de 150 ms también puede provocar un reanclaje. La política solo calcula `dt`; una trama en desorden se sigue procesando con el nominal.

`Conexion` sigue manteniendo un `EstadoIntervaloMuestra` por MAC y el estimador de llegada legado conserva su estado independiente, su ventana de 1 s y sus límites de 2–100 ms. El cambio de producción se limita a `Tesis Unity/Assets/Scripts/PoliticaIntervaloMuestra.cs`.

## Pruebas

- `tests/VerificarPoliticaIntervaloMuestra.cs`: 16/17 ms, mismo tick y deltas límite de 1, 2, 35, 149, 150 y 151 ms (también 34/36 ms) en bases de 500 ms, 8 h, 24 h y cerca de `uint.MaxValue`; continuidad tras cruce, retroceso antes y después del cruce, límites inversos de 1/150/151 ms, hueco de 60 s, reinicio, llegada sin timestamp e independencia entre dos sensores y entre ambos relojes.
- `tests/VerificarIntervalosSesionesLargas.cs`: comprueba cada uno de los **1.727.999** intervalos de 8 h, **5.183.999** de 24 h y **239** alrededor del cruce contra el patrón fuente exacto de 16/17 ms. Etiqueta aparte el ejemplo histórico de la resta de `float` a 2²⁴ ms. Se conservan los dos marcadores `[H-040] PASS` que busca el banco.
- Prueba focal sin Unity: `dotnet run --project <proyecto-temporal>\H052.csproj --configuration Release`, con los tres archivos de arriba, `UnityEngine.Debug.Log` redirigido a consola y aritmética entera *checked* por defecto. Pasaron los dos verificadores, incluido el cruce. Evidencia: `%LOCALAPPDATA%\Temp\opencode\H052-focal-d42f8467\focal.log`.
- Como control, el mismo verificador focal con la política anterior de `feea41d9` falló en el delta de 17 ms alrededor de 8 h: devolvía 16 ms (`regresion-base.log`).
- Una matriz focal adicional comprobó **195.132** valores de intervalo y referencia con desplazamientos de −151 a +151 ms en cuatro regiones del contador, incluidos cruces en ambas direcciones (`matriz-modular.log`).
- `preparar_desarrollo.ps1 -DryRun` validó el avatar original. `powershell.exe -NoProfile -File .\init.ps1 -RequireUnity` terminó con código 0 al iniciar y al cerrar; pasaron las tres suites PowerShell. El `preflight.log` final quedó junto a `focal.log`; se retiraron el compilado y los temporales de la prueba focal.

## Banco de Unity

`powershell.exe -NoProfile -File .\tests\run_perfil_ejercicio.ps1 -VerificarOverlayCaptura -PythonPath <rueda-fastdtw-en-caché>`, con montaje habilitado, Unity 6000.5.8f1 y transporte simulado. La entrada del banco fue una exportación de `feea41d9` con el avatar autorizado y solo los tres archivos de H-052 superpuestos; los ajustes de render, escenas y preferencias locales no se usaron. FastDTW 0.3.4 se cargó desde su rueda local.

- `importar.log`: importación y compilación de la copia limpia con salida 0. `telemetria.log` y `continuidad-toma.log`: marcadores `[H-032] PASS` y `[H-037] PASS`, respectivamente.
- `intervalo-muestra.log` e `intervalos-largos.log`: ambos verificadores también pasaron en Unity. Pasaron las fases de perfiles y reinicio, y los verificadores de presentación de sensores, orquestación DTW y lectura del resultado.
- Captura pasó en **640 × 480**, **1536 × 864** y **3840 × 1080**, con conexión simulada, montaje, tres comprobaciones de teclado por tamaño, grabación CSV y traspaso a Comparación (ruta, bytes y procedencia). El caso de perfil parcial verificó 0/1/3/6 nodos y cobertura de 2 de 4 series en DTW.
- Los SHA-256 de los tres archivos coinciden con los probados (`%LOCALAPPDATA%\Temp\opencode\H052-banco-b2220e09\revision.txt`); `git diff --check` pasó para los tres.
- El runner terminó con código **0**. `banco.log` y `marcadores.log`, junto a `revision.txt`, conservan la salida y el cotejo de los marcadores. En `%LOCALAPPDATA%\Temp\opencode\H009-3c0416d5` quedaron los logs originales, las capturas `H022-PNG/` y los CSV e informes `H051/`. Se cerraron los procesos de ensayo y se retiraron la copia con `Library`, la exportación, el software temporal y las preferencias aisladas.
