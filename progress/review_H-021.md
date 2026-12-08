# H-021 — Revisión independiente de Inicio

**Veredicto: `aprobado`. Recomendación: `done`.** La repetición independiente en una copia nueva pasó el banco base y las dos fases Overlay. Quedó comprobada la interacción a las tres resoluciones efectivas; el ajuste cierra el bloqueo de la primera revisión.

## Ajuste final: interacción aislada

- `tests/run_perfil_ejercicio.ps1:86–98` añade `-VerificarOverlayInicio` como opción. Después de los dos procesos batch, lanza un proceso propio fuera de batch por resolución y exige tanto el código de salida 0 como el `PASS Overlay` específico del tamaño. El `-projectPath` siempre apunta a la copia nueva, con nombre de producto y PlayerPrefs propios; `-mocapPerfilTest` omite la apertura del puerto, la grabación de vídeo y el diálogo nativo en esa copia. La comprobación del empaquetado en el banco base llama al postprocesador sobre archivos simulados; no crea un build.
- `tests/Invoke-UnityDesktop.ps1:51–85` crea un escritorio con nombre aleatorio y pasa su nombre en `STARTUPINFO.lpDesktop` a `CreateProcess`. Usa la seguridad heredada, sin pedir `SWITCHDESKTOP`, instalar hooks, heredar handles ni cambiar de escritorio activo. Espera el handle del proceso que abrió y, si vence el plazo, termina ese proceso. Una sonda independiente con el mismo lanzador ejecutó un hijo que leyó el nombre de su propio escritorio y devolvió 0 al verificar el prefijo `MoCapH021-`; otra comprobó que el hilo llamante siguió en `Default` y que `CloseDesktop` tuvo éxito. No se cambió la política de PowerShell ni se elevaron permisos.
- `tests/VerificarPerfilEjercicio.cs:206–256,1272–1282` registra el tamaño fijo en memoria, sin llamar a `SaveToHDD`. En cada paso de Inicio exige `Screen`, `Canvas.pixelRect` y las esquinas en pantalla del tamaño efectivo, con `ScreenSpaceOverlay` y sin cámara asignada. Los raycasts y el foco se verifican en esa escena con `EventSystem.RaycastAll` y `ExecuteEvents`; el color de foco en los PNG y la proyección de anclajes siguen siendo comprobaciones separadas.
- `docs/app_flow.md:12,50` usa **Preparar captura**. Los hashes de `MenuPrincipal.unity` y `GestorMenuPrincipal.cs` coinciden con los de la revisión anterior del mismo candidato.

## Resultados de la repetición independiente

```powershell
.\tests\run_perfil_ejercicio.ps1 -VerificarOverlayInicio -PythonPath "$env:LOCALAPPDATA\Temp\opencode\H006-c3e644ed\python"
```

Copia: `%LOCALAPPDATA%\Temp\opencode\H009-c53aae5e`, con timeout de shell de 1200 s. Importó y compiló en Unity 6000.5.8f1 (`importar.log:9614`). Pasaron `perfiles`, `reinicio`, `Overlay 1536x864` y `Overlay 3840x1080`. `SearchDatabase` volvió a arrojar la excepción de indexación al arrancar y los cuatro recorridos concluyeron.

| Game View efectivo | Lista de perfil (x, y; ancho × alto en px) | Lista de carga | Evidencia |
|---|---|---|---|
| 640 × 480, batch | (60, 17; 520 × 200) | (60, 53; 520 × 100) | `perfiles.log:655,783,847,3631`; `reinicio.log:481,896,908` |
| 1536 × 864, Overlay | (300, 30,60; 936 × 360) | (300, 95,40; 936 × 180) | `overlay-1536x864.log:666,743,899,1129,1176` |
| 3840 × 1080, Overlay | (1335, 38,25; 1170 × 450) | (1335, 119,25; 1170 × 225) | `overlay-3840x1080.log:564,641,795,1023,1070` |

Los resultados coinciden con la evidencia de implementación en `%LOCALAPPDATA%\Temp\opencode\H009-518401b1\overlay-banco-1536x864.log:1115,1163` y `overlay-banco-3840x1080.log:1025,1072`. La restricción de 640 × 480 observada en las sondas batch anteriores sigue siendo propia del batch; no afecta a la nueva ejecución fuera de batch.

## Evidencia por criterio

1. **Ejercicio, familia, variantes, carga y estilo.** El banco excluyó dos assets inválidos (sin CSV y con solo cabecera), descartó la selección inválida guardada y abrió **Configuración manual**, sin control de carga. Comprobó Empuje, Sentadilla, Peso muerto y **Flexión de prueba** sin carga opcional. La última opción larga se mantuvo visible al mover el foco, recibió el primer raycast y actualizó título, familia y selección. El banco comprobó también **Sin carga externa** y la cancelación sin cambio (`tests/VerificarPerfilEjercicio.cs:66–198,348–385`). La validación de slots, MAC y mapas se mantiene en `TryResolverSlots`; los casos inválidos inyectados cubren la referencia.
   - En la primera revisión inspeccioné los PNG originales y las hojas `detalle-*` del informe. El nombre y la opción larga se leen en dos líneas, con barra e indicadores visibles. Se distinguen Barlow Semi Condensed para el encabezado e IBM Plex Sans para controles y lectura. Contraste nominal recalculado: texto/tinta 15,66:1, texto/pizarra 11,74:1, secundario/pizarra 6,42:1, tinta/cian del botón principal 10,26:1 e indicador cian/pizarra 7,69:1. El render D3D11 de la primera copia de revisión (`H009-e1a06c38\render-revision.log:855`) produjo 18 PNG idénticos por SHA-256 a los del informe.
2. **Preparar captura y Comparar archivos.** El botón cian y la acción secundaria aparecen juntos cuando las listas están cerradas. Los callbacks de escena se ejecutaron con `submit`. El banco base verificó la asignación de seis slots, la configuración manual y el CSV con telemetría sintética. **Comparar esta sesión** usó la ruta y el perfil que grabó, aunque se cambiara el perfil global. **Comparar archivos** descartó el enlace anterior sembrado, abrió el evaluado vacío y precargó la referencia global vigente, conforme a `ConfigurarEscenaEjercicio.cs:53–57` y `ComparadorSesionesMoCap.cs:80–108,331–336`. Pasaron el DTW real, el reemplazo de CSV y el aviso al faltar referencia (`perfiles.log:2459,2472,2582`; `reinicio.log:908`). En ambos Overlay, Captura recibió la variante larga y su condición; al volver a Inicio se conservó la selección, y Comparación recibió su referencia y un evaluado vacío. El retorno de archivo del selector Win32 es simulado.
3. **Persistencia, foco y disposición.** Otro proceso recuperó **Press banca plano**, su familia, los ajustes por perfil y el foco inicial. La carga se conserva al volver al mismo perfil durante la sesión, se restablece al cambiar de perfil y no persiste entre procesos. **Salir** detuvo Play Mode. En las tres superficies efectivas, el banco verificó foco inicial, navegación entre controles y dentro de ambas listas, selección, cancelación, retorno de foco, y raycasts en los controles activos y la última opción visible. Las dimensiones y el resultado de los callbacks constan en la tabla. La interacción usa eventos de Unity, sin teclado ni ratón físicos.

## Alcance y cierre

- `GestorMenuPrincipal.cs:13–19,45–47,244–246,263–290` conserva los nombres de escena por defecto y los callbacks; Captura y Comparación serializan esos nombres y no asignan `contenedorSelectorPerfil`, por lo que omiten la inicialización de Inicio. El banco ejercitó el regreso desde ambas escenas.
- `.\init.ps1 -RequireUnity` pasó al inicio y al cierre (código 0, dos suites, preflight y una sola feature `in_progress`). Las ausencias de `Tesis.exe`, Arduino CLI y COM3/COM6 fueron advertencias. `git diff --check` y el análisis sintáctico PowerShell pasaron. Las diferencias locales de H-016, URP/Quality y Borrador quedan fuera del dictamen. No se usaron el Editor del usuario, build, hardware del proyecto ni sensor #4. Véase [evidencia por área](../docs/verification.md#ci-y-evidencia-por-área).
- Tras finalizar el banco comprobé cero procesos activos de la copia nueva y eliminé exclusivamente `H009-c53aae5e\Proyecto MoCap\Library`. La `Library` del workspace siguió presente. Se conservaron los cinco logs principales, siete CSV de registro y el script del banco. Los 18 PNG de la primera revisión siguen en `H009-e1a06c38\render-final\`.
