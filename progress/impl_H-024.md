# H-024 — Comparación operativa durante el análisis

## Diseño y cambios

- `Tesis Unity/Assets/Scenes/EscenaComparacion.unity` y `Tesis Unity/Assets/Scripts/ComparadorSesionesMoCap.cs`: la vista mantiene las filas a la izquierda, sus selectores y la procedencia. La acción cambia en su sitio a **Cancelar análisis**; el texto a su derecha informa **Analizando las sesiones…** o **Cancelando análisis…**. Se conserva Estudio de movimiento: Barlow Semi Condensed para títulos, IBM Plex Sans para controles, azul tinta y pizarra de base, blanco frío y gris azulado para texto, cian para foco y coral para los avisos. El reporte permanece separado debajo; no se añadió un indicador decorativo ni un porcentaje de avance.
- La vista captura los dos CSV y los datos del perfil antes de lanzar una tarea. La tarea valida el acceso a las rutas, prepara la copia temporal de la referencia cuando corresponde y maneja el auxiliar. La UI consume un resultado publicado y lo descarta si se canceló o cambió la selección. El turno se mantiene reservado hasta drenar y cerrar incluso al abandonar la escena.
- En Windows, `CreateProcessW` asigna al auxiliar un Job Object privado mediante `PROC_THREAD_ATTRIBUTE_JOB_LIST` desde su creación. Los lectores de stdout y stderr se ejecutan en paralelo fuera del hilo de Unity. El job incluye al padre y al worker de PyInstaller onefile; se espera a que no queden procesos activos y se drenan los pipes. `KILL_ON_JOB_CLOSE` también protege ante cierre del host. No se buscan ni terminan procesos por nombre. Cada ejecución usa un directorio temporal privado para su referencia y la extracción de onefile.
- `tests/VerificarVistaComparacion.cs`, `tests/analizador_h024_lento.py`, `tests/VerificarPerfilEjercicio.cs` y `tests/run_perfil_ejercicio.ps1`: banco aislado, auxiliar onefile temporal y adaptación de las esperas de los casos existentes a la ejecución asíncrona. `docs/app_flow.md`, `docs/verification.md` y `Tesis Unity/Documentacion/Perfiles de ejercicio.md`: flujo, reproducción y operación.

## Criterios

1. **Respuesta y espera — PASS en los tres tamaños.** El auxiliar de prueba escribe 256 KiB en cada pipe y dormiría 45 segundos. El banco confirmó que se alcanzó el marcador posterior a las dos escrituras mientras Unity avanzaba fotogramas, mostró estado sin porcentaje, alcanzó Cancelar con puntero y teclado, y recorrió el foco entre **Cancelar análisis** y **Volver al inicio**. La segunda solicitud de inicio durante esa espera no agregó una ejecución.
2. **Cancelar y salir — PASS en los tres tamaños.** El banco canceló desde el botón, cambió la selección durante otro intento y salió a Inicio durante un tercero. En los nueve casos, retuvo handles de los dos PID del onefile, comprobó su cierre y verificó que desapareciera el directorio de extracción. Por ejemplo, a 640 × 480 el par padre/worker fue `20212/22704` al cancelar, `20384/24300` al cambiar y `23276/22048` al salir (`Comparacion-entrega-640x480.log`). La salida obsoleta emitida antes de dormir no sustituyó la vista. Cancelar conservó ambos CSV y su procedencia y devolvió el foco a **Iniciar comparación**.
3. **Recuperación — PASS en los tres tamaños.** Se identificaron simultáneamente una referencia bloqueada y un evaluado ausente. Se observó el código 23 del onefile de prueba, un fallo de arranque de un exe inválido y la recuperación mediante Python. Python rechazó un CSV sin muestras; al reintentar con las selecciones correctas dio un parecido del 100 %, cuatro barras de hombros/codos, PNG y reporte con la referencia sintética y el CSV evaluado exacto. `[COMPARADOR]` conservó los detalles técnicos en los logs.
4. **Banco aislado — PASS.** El Editor 6000.5.8f1 midió `Screen`, el `pixelRect` del Canvas y las esquinas del Canvas a 640 × 480, 1536 × 864 y 3840 × 1080. Las tres corridas verificaron los controles, su disposición y su foco. Se revisaron las capturas de espera en los tres tamaños y se ajustaron los tonos de los controles deshabilitados al azul tinta de la paleta.

## Comandos y evidencia

```powershell
.\init.ps1 -RequireUnity
$env:PYTHONPATH = "$env:LOCALAPPDATA\Temp\opencode\H006-c3e644ed\python"
python .\tests\verificar_analizador.py
python -m pip install --target "$env:LOCALAPPDATA\Temp\opencode\H024-tools" pyinstaller
$env:PYTHONPATH = "$env:LOCALAPPDATA\Temp\opencode\H024-tools"
.\tests\run_perfil_ejercicio.ps1 -VerificarOverlayComparacion -VerificarOverlayCaptura `
  -PythonPath "$env:LOCALAPPDATA\Temp\opencode\H006-c3e644ed\python"
```

- Preflight inicial y de cierre verdes (Unity y los 2 tests de `run_all.ps1`; advertencias de hardware esperadas en este equipo). Log de cierre: `%LOCALAPPDATA%\Temp\opencode\H009-93d788a7\preflight-cierre-H024.log`. El directorio de módulos indicado estaba disponible; `verificar_analizador.py` pasó con perfiles, CSV legado, gráficas, JSON y errores de entrada. PyInstaller instalado en el directorio temporal: 6.22.3.
- Evidencia H-024 en `%LOCALAPPDATA%\Temp\opencode\H009-93d788a7\`: `Comparacion-entrega-640x480.log`, `Comparacion-entrega-1536x864.log`, `Comparacion-entrega-3840x1080.log` y `analizando-*.png`, `cancelado-*.png`, `resultado-*.png`. La inspección visual incluye la superposición de pantalla completa propia del Game View del Editor. Las corridas finales reutilizaron la copia aislada importada por el banco, con las fuentes de entrega y el auxiliar en `auxiliar\analizador_mocap_dtw.exe`. Se invocó `tests/Invoke-UnityDesktop.ps1` con `-executeMethod VerificarPerfilEjercicio.Ejecutar -mocapPerfilTest -mocapComparacionOverlay <tamaño>` y se apartó `Temp` entre ejecuciones. El runner hace lo mismo para evitar que un diálogo de recuperación del Editor quede abierto en el escritorio inactivo.
- Verificación posterior: 0 procesos del auxiliar de esa copia y 0 subdirectorios en su caché de análisis. Los PNG `analizando-*.png` tienen las tres dimensiones esperadas.
- Regresiones: `[H-023] PASS Connection` y `[H-022] PASS Overlay` en los tres `Captura-entrega-*.log` de la misma carpeta, con `-mocapCapturaOverlay <tamaño>`. Las dos fases de perfiles pasaron en `%LOCALAPPDATA%\Temp\opencode\H009-956145c1\` (`perfiles-entrega.log` y `reinicio-entrega.log`), incluido el flujo de demostración H-018, los marcadores H-013/H-014/H-016, el caso de empaquetado simulado y las rutas sustitutas con el mismo nombre.
- La última prueba combinada desde una carpeta vacía se detuvo durante la resolución de paquetes (`H009-e2e8f602\importar.log`, `operation cancelled`). Las comprobaciones con tamaños efectivos se completaron mediante el escritorio aislado en la copia ya importada.

## Límites

- El picker se prueba mediante el resultado inyectado a los callbacks reales en la copia aislada. No se validó el diálogo de un Player Windows. El analizador lento es un onefile de prueba; el éxito real usa el respaldo Python del repositorio y los CSV sintéticos.
- Cancelar impide publicar resultados en Unity. Si el analizador había empezado a escribir PNG en `Registros_MoCap/Graficos`, esos archivos pueden quedar parciales; conservar el contrato de salida evita borrar archivos de sesiones desde Unity. Un cierre forzado del host termina el job por el kernel, pero no garantiza borrar del disco su extracción temporal.
- La espera de EOF queda sin plazo: si otro lanzamiento concurrente del host heredara un extremo escritor durante la breve ventana de creación del auxiliar, el drenaje esperaría a que ese escritor cierre. Tampoco se interrumpe un `File.Open` ya iniciado en una ruta de red que no responde. En ambos casos el hilo de Unity sigue operativo, pero el turno permanece reservado. No se reprodujeron esas condiciones en el banco.

## Corrección de la salida solicitada en revisión

**Volver al inicio** en Comparación marca sincrónicamente la salida y cancela el trabajo antes de delegar en `GestorMenuPrincipal.IrAlMenuPrincipal`, la misma ruta que ya usaba la escena. Si `Update` alcanza a recoger una tarea completada en ese intervalo, libera su referencia sin publicar nada ni cambiar el foco. `OnDisable` sigue cancelando si la escena se descarga por otra vía. El gestor compartido y los botones de las otras escenas mantienen sus enlaces.

El banco inicia un segundo DTW real y comprueba que ya devolvió un resultado válido sin haberlo consumido. Activa el botón con `Submit` y llama a `Update` en ese mismo frame, con el comparador aún activo. Exige que sigan visibles las filas, no aparezcan barras ni reporte y el foco permanezca en **Volver al inicio**. Verifica la llegada a Inicio y después reabre Comparación para repetir la salida con el onefile todavía vivo.

Evidencia de la corrección: `%LOCALAPPDATA%\Temp\opencode\H009-93d788a7\H024-salida-a6409cee\`. Se reutilizó la copia aislada y el onefile anteriores. Se relanzó `tests/Invoke-UnityDesktop.ps1` con el Editor 6000.5.8f1 y `-force-d3d11 -executeMethod VerificarPerfilEjercicio.Ejecutar -mocapPerfilTest -mocapComparacionOverlay <tamaño>`, con `MPLBACKEND=Agg` y `PYTHONPATH` de H-006. El control `salida-control-antes.log` aplicó solo la nueva prueba sobre el código anterior: falló deliberadamente con «Volver al inicio permitió publicar el resultado o cambiar el foco antes de descargar la escena». Las regresiones de Captura, perfiles y compatibilidad se respaldan con la evidencia previa de este informe.

| Game View efectivo | Log final | Submit y Update en el mismo frame |
|---|---|---|
| 640 × 480 | `salida-final-640x480.log` | PASS, frame 648 |
| 1536 × 864 | `salida-final-1536x864.log` | PASS, frame 625 |
| 3840 × 1080 | `salida-final-3840x1080.log` | PASS, frame 643 |

Los tres logs confirman la llegada a Inicio después del descarte y el cierre de padre y worker al repetir la salida con el auxiliar vivo. Al terminar se comprobaron 0 procesos del auxiliar de esa copia y 0 directorios de análisis en su caché. `.\init.ps1 -RequireUnity` pasó al iniciar y cerrar esta corrección (`preflight-cierre.log`), y `git diff --check` acotado pasó.
