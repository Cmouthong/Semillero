# H-031 — Instalador beta de SINCO para Windows x64

## Implementación

- `Tesis Unity/Assets/Editor/MoCapBuildPostProcessor.cs`, `scripts/compilar_beta_windows.ps1` y `scripts/distribucion/`: build de distribución Windows x64 con Mono, escenas del proyecto, versión `0.1.0-beta.1` (Unity `0.1.0`) e Inno Setup por usuario. El script toma la fuente rastreada, restaura el par autorizado en una copia limpia y deja los logs, el inventario SHA-256 de fuentes y el instalador. El FBX solo va integrado en los datos de Unity. El puente MCP de desarrollo se compila inactivo en la beta.
- `GrabadorDatosCSV`, `GrabadorVideoMoCap` y `ComparadorSesionesMoCap`: las sesiones nuevas de la beta van a `Application.persistentDataPath/Registros_MoCap`. El selector conserva rutas externas; el instalador no migra ni elimina datos. En Editor y builds habituales se mantienen las rutas relativas. La beta no genera fotogramas ni MP4; en desarrollo el codificador escribe a un nombre temporal y se publica por movimiento sin reemplazar un MP4 anterior.
- `Tesis Unity/codigos python/`: el auxiliar acepta `SINCO_REGISTROS` para la salida PNG y conserva los argumentos, los valores predeterminados y el JSON del CLI. La carpeta de cada análisis se reserva sin reutilizar nombres concurrentes. La compilación onefile conserva los componentes de Python y omite las copias del UCRT y de los API sets de Windows.
- `docs/distribucion-windows.md`, `docs/architecture.md` y `docs/verification.md` describen el recorrido y las condiciones. Las pruebas específicas están en `tests/VerificarPlayerBeta.cs`, `tests/verificar_instalador.ps1`, `tests/VerificarPerfilEjercicio.cs` y `tests/verificar_analizador.py`.

## Pruebas y evidencia local

Ruta de evidencia: `%LOCALAPPDATA%\Temp\opencode\H031-candidato\`.

- Candidato local: `C:\MoCap\Entregas\SINCO-0.1.0-beta.1\SINCO-0.1.0-beta.1-windows-x64.exe` (101.837.708 bytes, sin firma de código). Tras moverlo fuera de la carpeta temporal se volvió a comprobar su SHA-256: `3253f4a69a6ad64e6b9540b3db9010fb53f243d462a1e8a819447c8eee57271c`. `SHA256SUMS.txt` acompaña al instalador; `entregable/candidato-verificacion.log` queda con los logs.
- Preflight inicial y de cierre: `.\init.ps1 -RequireUnity`, incluida la suite PowerShell. `preflight-cierre.log`. `git diff --check` de los archivos modificados por H-031 pasó.
- Build desde el archivo Git de `799f731` con las fuentes de H-031 y el avatar validado por `preparar_desarrollo.ps1`: `Build Finished, Result: Success` en `entregable/unity-player.log`. Se abrió y construyó desde una copia descartable sin `Library` previa. La receta usa una ruta temporal corta, tras confirmar que una ruta de trabajo profunda impedía importar o guardar recursos de URP en Windows.
- Player de ensayo: Unity 6000.5.8f1, Windows 11 x64, Direct3D 11, escritorio aislado e identidad `MoCapHarness / SINCO_H031_Audit`. Con `PATH` sin el Editor ni Python, se abrió Inicio, se simuló el puerto en el hilo normal, se grabaron dos sensores y un ángulo y se comparó contra un CSV anterior externo, seleccionado por el banco mediante su ruta absoluta. `player-flujo-aprobado.log` verifica reporte, PNG y regreso a Inicio, con `[H-031] PASS`. La copia de ensayo no abrió puertos físicos ni modificó las preferencias de `DefaultCompany / Tesis`.
- Regresión en Editor: `tests/run_perfil_ejercicio.ps1` y repetición en la copia de ensayo con las sesiones previas apartadas. `[H-009] PASS` en `regresion-editor/perfiles-limpio.log` y `regresion-editor/reinicio-limpio.log`; `[H-029] PASS` en la primera fase. El banco verificó también que un MP4 previo y el resultado temporal nuevo sobrevivan una colisión.
- Python: `tests/verificar_analizador.py` pasó sobre la fuente y el ejecutable. Cubre entrada por defecto, rutas absolutas y CSV anteriores, gráficas, errores y dos comparaciones concurrentes en un destino de usuario. `analizador-fuente.log`, `entregable/analizador-exe.log` y `analizador-contenido-entregable.log`. El onefile de entrega no contiene `ucrtbase.dll` ni los API sets de Windows.
- Instalador: compilador oficial Inno Setup 6.7.0, firma Authenticode válida, modo portable `/PORTABLE=1 /CURRENTUSER` (`inno-authenticode.log`, `inno-tool-install.log`). `tests/verificar_instalador.ps1` instaló una versión anterior de ensayo (`0.1.0-beta.0`), actualizó al candidato y lo desinstaló fuera de la ruta normal. Verificó modo de instalación x64 sin elevación, ejecutables x64, avisos, DTW del ejecutable instalado con `PATH` de sistema y persistencia por SHA-256 de dos sesiones CSV y cuatro PNG. `instalador-prueba.log` y `prueba-instalador/`.
- Limpieza: se retiraron la instalación de ensayo, el compilador portable, la versión anterior de ensayo, las copias del proyecto, las cachés y los binarios intermedios creados. Se conservaron los logs, el candidato y `sesiones-player/` fuera del repositorio. `limpieza.log`.

## Ajuste tras la revisión

La receta ahora propaga los errores de `preparar_desarrollo.ps1` con `ErrorActionPreference = Stop`, sin consultar `$LASTEXITCODE` después de esas dos llamadas PowerShell. Para Python toma la primera aplicación resuelta y explica cómo indicar `-PythonPath` si no encuentra ninguna.

La sintaxis pasó en Windows PowerShell 5.1. En una copia descartable, el arranque validó y restauró el avatar original con `$LASTEXITCODE` heredado de `47` y `73`, respectivamente, y llegó al paso anterior a lanzar Unity usando el primer `python.exe` de dos en `PATH`. También se verificaron los errores de Python ausente y FBX incompatible. El ensayo no recompiló el candidato.

## Límites

El ensayo local no acredita Windows limpio, un nodo físico o el diálogo nativo de selección. Se conserva la identidad de preferencias de Unity; la verificación del Player usa una identidad separada. Antes de publicar, comprobar el instalador y la captura física en una cuenta estándar en Windows limpio, decidir firma de código y revisar los derechos del avatar y de los redistribuibles de terceros para la cuenta que publique. No se publicó un release ni se creó un commit.
