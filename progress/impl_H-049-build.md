# H-049 — Player instrumentado para el ensayo físico

**Estado:** Player Windows x64 listo para el ensayo. Unity 6000.5.8f1 terminó con `Build Finished, Result: Success` y código `0`. Verifiqué el encabezado PE x64 y el marcador H-049 en `Assembly-CSharp.dll`. No abrí COM5 ni ejecuté el Player.

`.\init.ps1 -RequireUnity` pasó al inicio y al cierre (3 suites base y preflight de Unity). Retiré la copia de las fuentes y su caché tras conservar los diffs y logs. El Player, el auxiliar y el fallback permanecen disponibles.

| Elemento | Ruta |
|---|---|
| Raíz de trabajo | `%LOCALAPPDATA%\Temp\opencode\H049-player` |
| Salida del Player | `%LOCALAPPDATA%\Temp\opencode\H049-player\Player\SINCO.exe` |
| Evidencia fuera de temporales | `C:\MoCap\H049-player` |
| Log de compilación | `C:\MoCap\H049-player\unity-player.log` |
| Huellas del Player y del auxiliar | `C:\MoCap\H049-player\player.sha256`, `C:\MoCap\H049-player\auxiliar.sha256` |
| Diff de la instrumentación y del aislamiento | `C:\MoCap\H049-player\Conexion.diff`, `C:\MoCap\H049-player\Aislamiento.diff` |
| Log del ensayo (ruta por defecto) | `%USERPROFILE%\AppData\LocalLow\MoCapHarness\SINCO_H049\Player.log` |
| Grabaciones | `%USERPROFILE%\AppData\LocalLow\MoCapHarness\SINCO_H049\Registros_MoCap` |
| Preferencias | `HKCU\Software\MoCapHarness\SINCO_H049` |

## Origen y receta

- Commit: `414f75aca0c84a3bea250f9cbb4460df3701a25f`. Extraje solo `Tesis Unity` con `git archive --format=tar 414f75a -- "Tesis Unity"`. La escena local y los ajustes locales de URP y calidad no entraron en la copia. Los dos diffs se verificaron con `git apply --check`.
- Restauré el FBX original validado y su `.meta` sin importar recursos adicionales. SHA-256 del FBX: `23C21D030341AA335B4DFBCAB1FAC9A81AC5F21A513BFB2B49AB97084C4BE4B5`; del `.meta`: `B8C4E7B9E23106D3C9E69B9FA75735D5A2A0ECFA0368EF39CCF65B7FFF562DD7`.
- Una vez extraído el árbol y restaurado el avatar, aplicar los dos diffs en la raíz de la copia, y compilar con la siguiente invocación. No se ejecuta el empaquetador del instalador.

```powershell
$raiz = Join-Path $env:LOCALAPPDATA 'Temp\opencode\H049-player'
$evidencia = 'C:\MoCap\H049-player'
$unity = "$env:ProgramFiles\Unity\Hub\Editor\6000.5.8f1\Editor\Unity.exe"
$argsUnity = "-batchmode -nographics -quit -buildTarget Win64 -projectPath `"$raiz\Tesis Unity`" -logFile `"$evidencia\unity-player.log`" -executeMethod MoCapBuildPostProcessor.CompilarDistribucion -sincoPlayer `"$raiz\Player\SINCO.exe`""
Start-Process -FilePath $unity -ArgumentList $argsUnity -Wait -PassThru
```

## Lectura de la instrumentación

- `[H049 RESUMEN]` informa cada segundo UTC, puerto e hilo. `aceptadasPorMac` acumula por MAC tras decodificación, validación de norma y publicación de la lectura. Para medir una toma, restar dos resúmenes del mismo hilo; tras una reapertura los acumulados empiezan de nuevo. Una MAC cuyo total se mantiene y otras que siguen sumando demuestran pérdida selectiva en el Player.
- `noDecodificadas`, `normaInvalida` y `excepciones` son rechazos posteriores a la cola. `avisos` agrupa las líneas sin llaves que no se decodifican, incluidos mensajes de arranque o texto corrupto sin delimitadores. `vacias` y `largas` se cuentan en el ensamblado de líneas. `colaSaturada`, `colaReinicio` y `colaCierre` cuentan los descartes del Player; al cerrar, el último resumen puede preceder al vaciado que hace el hilo lector.
- `[H049 RECEPTOR]` conserva cada `[STATS]` original con UTC al completar su línea, antes de la cola. Los descartes informados por el receptor son independientes de la cola del Player. Los contadores no estiman bytes perdidos en el driver ni fragmentos sin salto al cierre.
- Configuración prevista del ensayo: `COM5`, **Press banca plano**, Cadera `CC:50:E3:3B:C4:81` (#4), Brazo Izquierdo `5C:CF:7F:12:85:17`, Antebrazo Izquierdo `CC:50:E3:6E:56:C8`. El build lanzado no incluye automatización adicional.

## Auxiliar DTW

El auxiliar autónomo está en `Player\codigos python\analizador_mocap_dtw.exe`, donde el Player lo busca primero. Se empaquetó desde el mismo commit con Python 3.13.5 x64, `scripts/distribucion/requirements-empaquetado.txt`, la rueda `fastdtw==0.3.4` de la caché y `compilar_analizador.py`.

- SHA-256 de `SINCO.exe`: `ed6bda55ad55566d1c4e1af4498a0907fc2a7545a77a1651d08ac01026f402d3`.
- SHA-256 del auxiliar autónomo: `edb0a9e3b3b2111c875b65979f4be141634c112bfea51650b0220a28349189e5`.
- El auxiliar autónomo, invocado directamente, comparó la referencia y la demo sintéticas de Press banca: 76,60 % de similitud y cobertura 4 de 4. Evidencia: `C:\MoCap\H049-player\auxiliar-exe-smoke.log`.
- La suite `tests/verificar_analizador.py --ejecutable` también pasó: perfiles y ejemplos, CSV legado, gráficas, JSON y errores de entrada. Evidencia: `C:\MoCap\H049-player\auxiliar-pruebas.log`.
- El fallback pasó `pip check` y una comparación directa de la referencia y la demo sintéticas de Press banca (76,60 %, cuatro articulaciones). Evidencia: `C:\MoCap\H049-player\auxiliar-fallback-smoke.log`.

El fallback usa `comparar_sesiones.py` y `calcular_dtw.py` en `Player\codigos python`. Para que el Player encuentre el intérprete del fallback, debe iniciarse desde una sesión PowerShell que anteponga el entorno aislado al `PATH` del proceso:

```powershell
$raiz = Join-Path $env:LOCALAPPDATA 'Temp\opencode\H049-player'
$env:PATH = "$raiz\venv\Scripts;$env:PATH"
$env:MPLCONFIGDIR = "$raiz\analizador-tmp\matplotlib"
Start-Process -FilePath "$raiz\Player\SINCO.exe"
```
