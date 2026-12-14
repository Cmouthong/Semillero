# H-048 — Candidata para validar instalación y datos de usuario

Se compiló y verificó localmente **SINCO 0.1.0-beta.3** desde `9013f319086444ff3c045d5b6b4329abdd501fc4`. La candidata usa la identidad de producción `DefaultCompany / Tesis` y se destina al ensayo en un Windows limpio con cuenta estándar. Este informe documenta la preparación de los artefactos. La ejecución y la evidencia del entorno limpio corresponden al líder.

## Artefactos de ensayo

| Uso | Ruta |
|---|---|
| Instalador de origen publicado | `C:\MoCap\Entregas\SINCO-0.1.0-beta.2\SINCO-0.1.0-beta.2-windows-x64.exe` |
| Candidata local | `C:\MoCap\Entregas\SINCO-H048-beta-3\SINCO-0.1.0-beta.3-windows-x64.exe` |
| Entradas sintéticas | `C:\MoCap\Entregas\SINCO-H048-fixtures\` |
| Evidencia de preparación | `%LOCALAPPDATA%\Temp\opencode\H048-build\`; logs de la receta en la carpeta de la candidata |

El instalador de origen corresponde al [release oficial de beta.2](https://github.com/Cmouthong/Semillero/releases/tag/v0.1.0-beta.2), revisión `9bf17f473acd2c87d5d323c1f39fa2e5cf43ef9a`. El SHA-256 del archivo local coincide con `SHA256SUMS.txt` y con el `digest` de la API de GitHub: `4b99c41f0d984297a76adacbde8c254e7a30d01c51c6fbfe460d8ad22038999b`. Su `ProductVersion` es `0.1.0-beta.2`, `FileVersion` es `0.1.0.2` y no tiene firma Authenticode.

La candidata pesa **101.851.420 bytes**. SHA-256: `ca910f668b3280ea9442b58c46633b58f1a319dcfd941014c75089723207a1b2`, comprobado contra su `SHA256SUMS.txt`. Los recursos del PE confirman `ProductVersion=0.1.0-beta.3`, `FileVersion=0.1.0.3`, `asInvoker` y `uiAccess=false`; Authenticode devuelve `NotSigned`. Se conservan `candidato-verificacion.log` e `instalador-manifiesto.xml`.

## Reproducción de la compilación

Se usa la [receta oficial](../docs/distribucion-windows.md#compilar) con una copia descartable de la revisión base: `git clone --no-local --no-checkout <repo> <copia>` y `git -C <copia> -c core.autocrlf=false switch --detach 9013f31`. Se restauró el par autorizado con `preparar_desarrollo.ps1 -OrigenAvatar <FBX local>`. `compilar_beta_windows.ps1` toma archivos rastreados del árbol de trabajo; por eso se ejecutó desde el clon limpio, no desde el workspace con Quality y URP modificados. La receta no expone un parámetro de versión: se cambió solo `$revisionBeta = 2` a `$revisionBeta = 3` en el script del clon. La versión interna de Unity sigue siendo `0.1.0`; el número de instalador cambia a `0.1.0-beta.3` / `0.1.0.3`. El cambio temporal está en `version-receta.diff`.

```powershell
.\preparar_desarrollo.ps1 -DryRun
.\init.ps1 -RequireUnity
.\scripts\compilar_beta_windows.ps1 -IsccPath "<Inno portable>\ISCC.exe" `
    -PythonPath "<CPython 3.13.5 x64>\python.exe" `
    -Salida "C:\MoCap\Entregas\SINCO-H048-beta-3"
```

- Unity `6000.5.8f1_5cb7df797b7d` y CPython `3.13.5` x64 (OpenSSL `3.0.16`), con firmas Authenticode válidas de Unity Technologies SF y Python Software Foundation. El entorno virtual de la receta instala desde PyPI con versiones fijadas.
- [Inno Setup 6.7.0](https://github.com/jrsoftware/issrc/releases/tag/is-6_7_0) se preparó solo en modo portable, con `/PORTABLE=1 /CURRENTUSER /VERYSILENT /NORESTART`. El descargable coincide con el SHA-256 publicado `f45c7d68d1e660cf13877ec36738a5179ce72a33414f9959d35e99b68c52a697`; la firma Authenticode del descargable y del `ISCC.exe` es válida, de Pyrsys B.V. `ISCC.exe` informa `0.0.0.0` en el recurso `FileVersion`; la receta comprueba la versión del motor al compilar mediante la constante `Ver` del preprocesador.

## Verificación local

- `fuentes.sha256`: las 261 huellas coinciden con los archivos del clon de `9013f31`, incluidas Quality, URP y las dos entradas de H-046. El inventario excluye `BorradorSesion`. `fuentes-verificadas.log` registra el cotejo y `avatar.sha256` conserva las huellas del par autorizado.
- `unity-player.log`: importación en una copia sin `Library`, compilación Windows x64 y `Build Finished, Result: Success`.
- `analizador-exe.log`: `tests/verificar_analizador.py --ejecutable` pasó sobre el mismo onefile que la receta incorporó al instalador: perfiles, CSV legado, gráficas, JSON y errores de entrada. PyInstaller `6.22.3` registró el aviso `Hidden import "scipy.special._cdflib" not found`, también observado en H-031; la suite pasó.
- `fixture-verificacion.log`, `fixture-legado.log` y `fixture-resultados/Graficos/`: se ejecutó `comparar_sesiones.py` de `9013f31` con ambos CSV de H-048 en un venv temporal con las versiones de la receta. El análisis da **100 %**, **2 de 2**, **2,00 s / 4,00 s**, el aviso de promedio bilateral y tres PNG. Este cotejo de la pareja exacta usa las fuentes; el paso con esa pareja en el Player instalado queda para el entorno limpio.
- `inno.log`: motor **6.7.0**, compilación exitosa e inventario de Unity Windows Mono, el auxiliar autónomo y los avisos. No aparecen CSV, scripts de desarrollo, recursos de avatar sueltos ni el codificador de vídeo.
- `preflight-cierre.log`: `.\init.ps1 -RequireUnity` pasó, con las tres suites del arnés. `avatar-dryrun-cierre.log` y `workspace-preservado.log` acreditan que el avatar, Borrador, Quality, URP, skills y receta del workspace mantienen su SHA-256. En Git se escribió solo este reporte.

## Uso de los datos sintéticos en el Windows limpio

1. Copiar la carpeta de fixtures en una ubicación externa a la instalación con ambos subdirectorios. En **Inicio → Comparar archivos**, usar el selector nativo **Elegir referencia** con `Referencia bilateral\SesionMoCap_H048.csv` y **Elegir sesión evaluada** con `CSV legado\SesionMoCap_H048.csv`. Se puede cancelar y reabrir el diálogo antes de confirmar. Los CSV son homónimos a propósito: conservar evidencia de sus dos rutas. El evaluado omite `SinCargaExterna` y declara `Cadera(deg)`; la referencia usa ambas caderas laterales. Resultado esperado: **100 %**, **2 de 2**, **2,00 s / 4,00 s**, comparación del promedio bilateral una sola vez y tres PNG.
2. En beta.2, crear preferencias representativas desde la UI (p. ej. una MAC local sintética `02:00:00:00:48:01` y configuración manual de ejes). Usar Captura sin hardware para acreditar navegación, aplicar ajustes y volver a Inicio. Copiar la referencia sintética a `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Tesis\Registros_MoCap\SesionMoCap_H048.csv` como grabación preexistente; conservar también las gráficas generadas por beta.2. Con la app cerrada, registrar las preferencias efectivamente guardadas en `HKCU\Software\DefaultCompany\Tesis` y los SHA-256 de ese CSV, los CSV externos y los PNG. Registrar `DisplayVersion` de la entrada de desinstalación en HKCU.
3. Actualizar beta.2 a beta.3 con la misma cuenta; cotejar preferencias y las huellas anteriores antes de abrir el Player otra vez. Recorrer **Inicio → Captura → Inicio → Comparación**, repetir el análisis por selector nativo sin instalar Python y verificar que el nuevo resultado se escribe en `Registros_MoCap\Graficos`. **Probar sin sensores** en beta.3 usa otros dos CSV embebidos: es una comprobación adicional (76,60 %, 4 de 4, 2,00 s y 2,30 s). No sustituye la prueba del CSV legado externo.
4. Desinstalar beta.3. Comprobar la retirada del ejecutable y de su entrada de desinstalación, y la conservación de las preferencias y datos anteriores. Abrir el CSV y los PNG desde la cuenta estándar y volver a cotejar sus huellas. Conservar logs de los tres pasos de Inno, capturas del selector y Resultados, versiones de origen/destino y manifiestos antes/después. Copiar `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Tesis\Player.log` al finalizar cada ejecución, pues Unity reutiliza esa ruta. Si se cambia una preferencia de pantalla para la prueba, comparar por separado las asignaciones, ejes y puerto definidos como testigos.

| CSV | SHA-256 |
|---|---|
| `Referencia bilateral\SesionMoCap_H048.csv` | `51e7b33297204274d7fadc5677915e18908abc9d9a408e212afe2883b66fae77` |
| `CSV legado\SesionMoCap_H048.csv` | `cd9080c4ddcad7ee8c8bf83420c715116a18d255a3b3c90615a822d3bdb78710` |

Los CSV son datos de ensayo escritos a mano; no se originaron en una toma ni incluyen información de usuarios. La visita a Captura sin señal no acredita el enlace físico ni la creación de una toma por la aplicación.

## Alcance y limpieza

La candidata no se publicó, instaló ni ejecutó en el anfitrión. `H048-build/limpieza.log` registra el retiro de las copias de fuentes, `Library`, Player y auxiliar intermedios, entornos temporales y compilador portable.

## Ensayo en Windows limpio

Se instaló **Windows 10 Enterprise LTSC 2021 Evaluation x64, compilación 19044**, en un disco nuevo de una VM QEMU aislada. El SHA-256 de la ISO coincide con el [inventario de Microsoft](https://download.microsoft.com/download/c/1/1/c11d2ca5-967c-45c0-bc7d-2d9ca3f1fe07/Windows10Enterprise22H2HashValues.pdf). La cuenta local **SincoTest** no pertenecía al grupo Administradores. Antes de ejecutar Inno se verificaron la ausencia de preferencias de SINCO y de Python, Unity e ISCC. La VM se mantuvo desconectada durante el ensayo; se habilitó temporalmente la red al final para transferir el ZIP a un receptor del anfitrión en loopback. El equipo anfitrión conservó su configuración y sus datos.

| Paso | Resultado |
|---|---|
| Instalar y abrir beta.2 | Instalación por usuario en `AppData\Local\Programs\SINCO`, con datos separados bajo `LocalLow\DefaultCompany\Tesis`. Inicio y Captura abrieron; se guardaron `COM25`, `02:00:00:00:48:01` para Cadera y los ejes `-x, z, -y` desde la interfaz. Comparación procesó la pareja sintética desde el medio de ensayo y generó tres PNG. Se agregó un CSV sintético al directorio de grabaciones como testigo preexistente. |
| Actualizar a beta.3 y recorrer el Player | La actualización registró `0.1.0-beta.3` en el mismo destino, sin elevar, y conservó byte por byte el inventario de preferencias, una grabación y los tres PNG. En Inicio → Preparación → Captura seguían la MAC y el puerto guardados. De vuelta en Inicio, **Comparar archivos** abrió los dos diálogos nativos. Se canceló la primera selección de referencia y se volvió a abrir. Ambas filas identificaron `SesionMoCap_H048.csv` por su carpeta (`referencia` y `legado`). |
| Analizar el CSV legado | El Player llamó al auxiliar instalado `analizador_mocap_dtw.exe` sin Python de sistema. Resultados mostró **100 % de similitud angular, 2 de 2 series**, con **2,00 s / 4,00 s**; Cadera y Rodilla Izq aparecieron como las dos series. Se añadieron tres PNG en otra carpeta de sesión. **Volver al inicio** cerró el recorrido. |
| Desinstalar beta.3 y comprobar lectura | Se retiraron `SINCO.exe` y su entrada de desinstalación de HKCU. Los inventarios antes y después de desinstalar coinciden: preferencias, un CSV guardado y seis PNG; también coinciden las huellas de ambos CSV externos. Se volvió a leer el CSV guardado y a abrir los seis PNG desde la cuenta estándar. Los cinco valores testigo (puerto, MAC y tres ejes) coinciden también con beta.2. |

La evidencia está en `%LOCALAPPDATA%\Temp\opencode\H048-vm\`: `guest-evidence/resultado.zip` y `guest-evidence/extraido/` contienen `entorno.txt`, `windows.txt`, `grupos.txt`, los tres logs de Inno, los `Player.log`, los cuatro inventarios, las rutas de los procesos auxiliares y los CSV/PNG conservados. `verificacion-host.txt` coteja los inventarios y las huellas. Las capturas `beta3-preparacion.png`, `beta3-captura.png`, `beta3-selector-*-ruta.png`, `beta3-archivos-homonimos.png`, `beta3-resultados-aplicacion.png` y `beta3-desinstalacion-final.png` documentan el recorrido.

**Límites:** la evaluación de Windows mostraba el aviso de licencia expirada; el recorrido terminó con la instalación de evaluación oficial y sin alterar su licencia. Se usó Direct3D 11 por software; los tiempos de inicio y análisis en la VM no representan el rendimiento de un equipo físico. Captura se abrió sin receptor ni sensores y sin grabar una toma real. No se probó Windows 11, no se firmó el instalador y no se publicó un release. `H048-vm/limpieza.log` documenta la retirada de la VM, el medio de instalación, el software temporal, sus procesos y el instalador candidato de ensayo. Se conservaron los logs, el inventario y la huella de la candidata en la carpeta de entrega.
