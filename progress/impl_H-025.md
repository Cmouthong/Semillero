# H-025 — Ayuda en contexto, calibración visible y descarte de ejes

## Entrega por criterio

| Criterio | Implementación | Evidencia |
|---|---|---|
| Botón y **C** compartidos; resultado visible | `Controlador_paneles.cs` recibe ambas solicitudes y comprueba Captura, foco de edición, grabación, finalización y salida. `ControladorHuesosMoCap.cs` devuelve el resultado por segmento de la misma calibración que usa `CalibrarTPose()`. `VistaCapturaMoCap.cs` muestra el total guardado y los motivos por los que otros segmentos no guardaron; un ajuste legacy temporal se distingue del montaje persistente. | El banco H-005 pasó **Guardar** y **Recuperar** en procesos separados; preservó el cuaternión legado, rechazó muestras/ventanas inválidas y conservó el cálculo previo (error máximo comprobado de 0,560° en los giros de montaje sintético de 30°). |
| **Cancelar** y **Guardar ejes y volver** desde ambos orígenes | `GestorConfiguracionInicial.cs` crea copias de los slots para cada apertura. El mapa global solo edita las copias. Guardar transfiere X/Y/Z a la configuración activa y usa las mismas claves y reinicio de orientación; cerrar descarta las copias, conserva las entradas de puerto y MAC y devuelve el foco a **Ajustar ejes**. | El banco refuerza las pruebas de persistencia manual y por perfil, descarte por teclado, reapertura y conservación del borrador de Preparación. |
| Ayuda en Preparación, Captura y Resultados | Para Preparación, la ayuda queda junto al puerto y las asignaciones. En Captura, el montaje ocupa la franja lateral debajo de las vistas del avatar. `GraficoSimilitudMoCap.cs` explica el porcentaje junto a las barras y mantiene el aviso sintético. Se conservan paleta y fuentes de Estudio de movimiento. | Se agregaron comprobaciones de legibilidad, focos, raycast, encuadre y aviso sintético en `tests/VerificarVistaCaptura.cs` y `tests/VerificarPerfilEjercicio.cs`. |
| Banco aislado y regresiones H-023/H-024 | `tests/run_perfil_ejercicio.ps1` exige el marcador H-025 además de los anteriores. Se actualizaron `docs/app_flow.md`, `docs/verification.md` y la guía de usuario `Tesis Unity/Documentacion/Perfiles de ejercicio.md`. | Véanse las corridas debajo. |

## Comandos y resultados

- `.\init.ps1 -RequireUnity`: pasó preflight y las dos suites PowerShell al inicio y al cierre. El entorno no tiene COM3/COM6, `Tesis.exe` ni `arduino-cli` (advertencias esperadas).
- `.\tests\unity_h005.ps1 -Directorio "$env:LOCALAPPDATA\Temp\opencode\H025-H005-13980"`: código 0, `Guardar.log` y `Recuperar.log`. Se ejecutó el fixture H-005 sin modificarlo y sin `-CsvReposo`.
- `python -B .\tests\verificar_analizador.py`: **PASS** con `PYTHONPATH` apuntando a `H006-c3e644ed\python` y `MPLBACKEND=Agg`. Cubrió ejemplos y perfiles, CSV legacy, error de entrada, JSON y gráficas.
- Banco de perfiles: `.\tests\run_perfil_ejercicio.ps1 -PythonPath "$base\H006-c3e644ed\python" -VerificarOverlayCaptura -VerificarOverlayComparacion`, con `$base = "$env:LOCALAPPDATA\Temp\opencode"` y `PYTHONPATH` inicial apuntando a `H024-tools`. La copia `H009-590b1ccb` importó las fuentes y pasó `perfiles.log:3666` y `reinicio.log:931`, incluida la persistencia por perfil y manual, el bloqueo del botón durante el cierre de vídeo y la navegación a Resultados con la ayuda angular y el aviso sintético.
- `git diff --check` pasó para los archivos de H-025. La comprobación global encontró espacios finales preexistentes en `UniversalRenderPipelineGlobalSettings.asset`.

### Diagnóstico de la tecla C en el banco

En `H009-590b1ccb/captura-h025-r3-640x480.log`, C sí llegó a la ruta común: Cadera guardó primero por botón (línea 1042) y volvió a guardar por C (línea 1114). El fixture inyectaba la trama de giro en el callback de comprobación, seis frames después de encolar la tecla. Moví la inyección al `Dynamic Update` que encola C, antes de `Update` y `LateUpdate` del Player. La prueba sigue exigiendo el motivo de rechazo («Sin reposo estable») y que la referencia guardada sea idéntica. No se modificaron la ventana, el cálculo ni las guardas de producción al retomar la tarea.

### Game View efectivo en escritorio aislado

**Captura: PASS en los tres tamaños.** Reutilicé `H009-590b1ccb` con el fixture corregido. Ejecuté `tests/Invoke-UnityDesktop.ps1` con Unity 6000.5.8f1, `-force-d3d11 -executeMethod VerificarPerfilEjercicio.Ejecutar -mocapPerfilTest -mocapCapturaOverlay <tamaño>`. Los tres recorridos validaron la calibración quieta, el rechazo de C con giro conservando la referencia, la salida sin solicitud pendiente, el descarte y guardado desde Preparación y Captura, la vuelta al foco de origen y el comportamiento al grabar. H-023 conservó las pruebas de enlace y cierre demorado entre escenas. Los PNG nativos de Preparación, Captura, Ejes y los resultados de montaje están en `H009-590b1ccb/H022-PNG/`.

| Tamaño | Evidencia en `H009-590b1ccb` |
|---|---|
| 640 × 480 | `captura-h025-r4-640x480.log`: H-023 en líneas 1500 y 1819; H-022/H-025 en 1858 y 1873. |
| 1536 × 864 | `captura-h025-r4-1536x864.log`: H-023 en líneas 1524 y 1843; H-022/H-025 en 1882 y 1897. |
| 3840 × 1080 | `captura-h025-r4-3840x1080.log`: H-023 en líneas 1467 y 1786; H-022/H-025 en 1825 y 1840. |

**Comparación: PASS en los tres tamaños.** Ejecuté `tests/Invoke-UnityDesktop.ps1` con `-mocapComparacionOverlay <tamaño>` en la copia `H009-007e810a`, con el auxiliar H-024 empaquetado mediante PyInstaller dentro de esa carpeta. Verifiqué que las fuentes del gráfico y del comparador coinciden con el workspace, con la simulación del selector que instala el banco. El recorrido mantuvo el foco durante el análisis, verificó errores por fila y cancelación de procesos, descartó el DTW pendiente al salir y obtuvo un resultado real con el respaldo Python. También comprobó la legibilidad de la ayuda angular y que no se superpone al aviso sintético. El primer intento a 1536 × 864 agotó el tiempo antes de iniciar Play Mode; la repetición en secuencia salió con código 0 y dejó los PNG de espera, cancelación y resultados junto a los logs.

| Tamaño | Evidencia en `H009-007e810a` |
|---|---|
| 640 × 480 | `comparacion-h025-final/comparacion-640x480.log:1195`. |
| 1536 × 864 | `comparacion-h025-final/comparacion-1536x864.log:1131`. |
| 3840 × 1080 | `comparacion-h025-final/comparacion-3840x1080.log:1194`. |

## Límites

Las pruebas sintéticas no acreditan el montaje físico del sensor #4, el acceso al COM real, la codificación de MP4 ni el distribuible de Windows. El preflight es estático; la importación, compilación y Play Mode se verificaron en copias de prueba con sus propias identidades de proyecto y `PlayerPrefs`.
