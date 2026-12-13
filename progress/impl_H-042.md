# H-042 · Archivos de Comparación

Las filas **Referencia** y **Sesión evaluada** muestran el nombre del CSV en un renglón propio y reservan espacios para procedencia, ubicación, ruta editable, selector y error. Para nombres iguales se muestra el punto donde divergen los directorios. Se conserva la selección con el diálogo cancelado, al cancelar el análisis y al volver de Resultados. El origen cambia solo en la fila elegida o editada. Si se vuelve a escribir el nombre reservado de la referencia del perfil, la fila indica la edición manual y conserva la identificación del CSV embebido.

La escena y sus controles existentes conservan el ancho centrado de Estudio de movimiento. La fila usa una banda entre tinta y pizarra; se mantienen las fuentes instaladas, el cian de los controles y el coral para los avisos. Los errores dejan el foco en el primer campo afectado. Corregir una fila retira solo su aviso.

## Archivos

- `Tesis Unity/Assets/Scripts/ComparadorSesionesMoCap.cs`: presentación, procedencia y foco de la selección.
- `tests/VerificarVistaComparacion.cs`, `tests/VerificarPerfilEjercicio.cs`, `tests/VerificarVistaCaptura.cs` y `tests/run_perfil_ejercicio.ps1`: aserciones de Comparación y traspaso de Captura, y marcadores exigidos por tamaño.
- `docs/app_flow.md` y `docs/verification.md`: comportamiento y reproducción.

## Reproducción

Con el avatar original restaurado y Unity 6000.5.8f1:

```powershell
$ErrorActionPreference = 'Stop'
.\init.ps1 -RequireUnity
.\tests\run_perfil_ejercicio.ps1 -VerificarOverlayComparacion -VerificarOverlayCaptura -PythonPath <directorio-de-modulos>
exit 0
```

El directorio de módulos debe proporcionar FastDTW 0.3.4 y PyInstaller si no están instalados para `python.exe`. El wheel local puede obtenerse con `python -m pip cache list fastdtw --format=abspath` y extraerse con `python -m zipfile -e`. El banco usa el selector simulado únicamente en la copia del Editor.

Para reproducir el selector nativo en esta máquina, ejecutar desde la raíz:

```powershell
& "$env:LOCALAPPDATA\Temp\opencode\H042-native\run-selector.ps1"
```

La carpeta externa conserva `run-selector.ps1` y `VerificarSelectorH042.cs`. El script usa una identidad aislada, compila las tres escenas en un Player Windows x64 temporal y lo arranca en un escritorio separado. La sonda acciona los dos botones de Unity y opera los diálogos de Windows por su clase y título, con mensajes Win32 desde el mismo proceso. El método `OpenFileDialogWin32` se ejecuta sin instrumentación. La sonda compara ruta, nombre, procedencia y foco después de seleccionar y de cancelar.

## Corrección de los hallazgos de revisión

- La ruta visible sustituye cada `\` por `/` antes del procesamiento de TextMesh Pro. La longitud se conserva, por lo que el cursor y la selección usan los mismos índices que la entrada original. Los rótulos también muestran `/`. El banco coteja el texto renderizado para los directorios `u0041` y `U00000041`, la ruta original recibida y la cadena que usa **Copiar**. La prueba consulta la selección de TMP sin modificar el portapapeles de Windows.
- La edición activa es un borrador. Al confirmar, una ruta distinta recibe la procedencia **Ruta escrita**. Al pulsar **Escape**, TMP restaura el texto y se mantienen la procedencia y el aviso de la selección confirmada. Las asignaciones programáticas fuera de edición siguen surtiendo efecto de inmediato. El banco activa el campo precargado desde Captura, envía Escape y luego Enter a Game View y compara las dos transiciones.

### Evidencia de la corrección

- `preparar_desarrollo.ps1 -DryRun` y `init.ps1 -RequireUnity` pasaron; preflight posterior en `%LOCALAPPDATA%\Temp\opencode\H042-init-revision.log`.
- **Player Windows x64:** `[H-042] PASS selector nativo Player x64`. Ambas filas abrieron el diálogo Win32 real, cancelaron con la precarga, eligieron el mismo nombre en `u0041` y `U00000041` y volvieron a cancelar. Se comprobaron el texto renderizado, la ruta original para copiar, la procedencia y el foco. Build, captura, log y SHA-256 en `%LOCALAPPDATA%\Temp\opencode\H042-native\nativo-61de0627`. El hash del comparador del árbol y de la copia de compilación es `84AA03BA42D03AC036B3E5EA6B3AD2844CC975A08651D532B98B10610E6E300B`.
- **Precarga desde Captura:** `[H-042] PASS precarga desde Captura` a 640 × 480, 1536 × 864 y 3840 × 1080. Los logs `captura-*.log` en `%LOCALAPPDATA%\Temp\opencode\H009-74647c13` acreditan la ruta exacta, los bytes publicados y las etiquetas tras la navegación real desde Captura simulada. El recorrido base de perfiles y su reinicio también pasaron.
- **Comparación:** `[H-024] PASS Overlay` y `[H-042] PASS archivos` en los mismos tres tamaños, con `-VerificarOverlayComparacion -VerificarOverlayCaptura`. Los `comparacion-*.log` y `archivos-homonimos-*.png` del mismo directorio corresponden al banco que coteja ambas rutas con el parser renderizado, la cadena original de **Copiar**, la restauración con Escape y la confirmación con Enter.
- Se conservaron logs, capturas y los tres CSV sintéticos con SHA-256 en `H009-74647c13/sesiones/`. Se retiraron copias de Editor y Player, cachés, auxiliares, módulos temporales y preferencias aisladas. El índice de Git quedó intacto.

## Evidencia de la primera entrega

- `preparar_desarrollo.ps1 -DryRun` confirmó el avatar original; `init.ps1 -RequireUnity` pasó los tres grupos de tests y el preflight. Log final: `%LOCALAPPDATA%\Temp\opencode\H042-init-final.log`.
- **Captura, 640 × 480 / 1536 × 864 / 3840 × 1080:** `[H-042] PASS precarga desde Captura` en los tres tamaños efectivos. Al llegar desde la acción de Captura se cotejaron el CSV publicado, sus bytes, ambas entradas y la procedencia visible. Logs `captura-*.log`, capturas `H022-PNG/guardada-*.png` y CSV con SHA-256 en `sesiones/`, bajo `%LOCALAPPDATA%\Temp\opencode\H009-0e45bddc`. Esta ejecución también pasó perfiles, reinicio y orquestación de DTW. La copia del banco usó los ajustes gráficos locales preexistentes (AA 0 y espacios en el asset de URP); la copia del Player usó los ajustes versionados de `HEAD`. Ambas excluyeron `BorradorSesion.unity` y su `.meta`.
- **Comparación, 640 × 480 / 1536 × 864 / 3840 × 1080:** el banco pasó H-024 y H-042 en los tres tamaños efectivos, con FastDTW 0.3.4 y PyInstaller 6.22.3. Se corrigió un recorte inicial del nombre en compacto ajustando el renglón a las métricas de IBM Plex Sans. La última ejecución comprobó también la ruta editable en una línea y las barras invertidas literales. Logs `comparacion-*.log` y capturas `archivos-homonimos-*.png`, `analizando-*.png`, `cancelado-*.png` y `resultado-*.png` en `%LOCALAPPDATA%\Temp\opencode\H009-a8eb0296\rutas-literales`.
- **Player x64:** el selector nativo abrió seis modales reales, tres por botón: canceló con la precarga inicial, eligió dos archivos homónimos con tildes en carpetas distintas y volvió a cancelar. La sonda cotejó ambas rutas, nombre, procedencia y foco. La revisión visual detectó que TextMesh Pro interpretaba `\nativo-…` como salto de línea. Se conservan las barras de `\n` y `\t` como texto y el campo editable se desplaza horizontalmente. La ejecución final verificó después de renderizar que ambos campos quedaban en una línea y emitió `[H-042] PASS selector nativo Player x64`. Evidencia en `%LOCALAPPDATA%\Temp\opencode\H042-native\nativo-54422706`: `player.log`, `player-archivos-nativos.png`, `compilar.log` y la huella SHA-256 del comparador, idéntico al del árbol de trabajo.
- Se cerraron los procesos propios y se retiraron las copias, cachés, binarios de ensayo, módulos temporales y preferencias aisladas. Se conservaron los logs, capturas, CSV sintéticos de Captura y la sonda de reproducción.

El selector nativo mantiene su búfer de 260 caracteres; el caso de visualización de rutas largas corresponde al banco del Editor. No se hizo una prueba física con sensores ni una validación general de accesibilidad o de escalado de Windows.
