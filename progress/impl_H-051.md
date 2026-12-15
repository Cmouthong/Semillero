# H-051 — Captura parcial dentro de un perfil

## Implementación

- **Preparación** conserva las seis filas de Press banca plano. Un campo vacío se muestra como **Sin asignar**; una MAC inválida, un número desconocido o una duplicada todavía bloquean el guardado y enfocan la fila. Al haber señal parcial, la acción principal indica **Continuar con N de 6**. La lista y su acción de foco permiten localizar los segmentos pendientes.
- El texto previo a la grabación indica si con la señal observada solo se puede guardar telemetría o cuántos ángulos serían posibles. Usa las mismas reglas de columnas que el grabador. El grabador sigue determinando la señal y la orientación válidas al iniciar la toma.
- Sin señal se puede entrar a Captura para diagnosticar o reintentar; el grabador impide iniciar la toma. Se reutiliza el guardado normal de asignaciones, mapas y condición de carga, y **Comparar esta sesión** usa el perfil y el CSV de la toma.

## Archivos

- `Tesis Unity/Assets/Scripts/GestorConfiguracionInicial.cs`, `FilaConfiguracionSensor.cs`, `VistaCapturaMoCap.cs` y `GrabadorDatosCSV.cs`.
- `tests/VerificarVistaCaptura.cs` y `tests/run_perfil_ejercicio.ps1`: casos de 0/1/3/6 nodos mediante el transporte simulado. El caso de tres usa #4 Cadera, #2 Brazo Izquierdo y #5 Antebrazo Izquierdo, con un slot vacío y otros asignados sin señal; coteja el CSV exacto y la cobertura de DTW.

## Verificación

- `.\preparar_desarrollo.ps1 -DryRun` y `.\init.ps1 -RequireUnity`: avatar original y preflight aprobados; las tres suites PowerShell pasaron.
- `python -B .\tests\verificar_analizador.py`: pasaron MAE, DTW, cobertura, tiempos, perfiles, CSV legado, gráficas, JSON y errores de entrada. Se usó `fastdtw` desde la rueda local instalada en un directorio temporal, mediante `PYTHONPATH`.
- `.\tests\run_perfil_ejercicio.ps1 -OmitirMontaje -VerificarOverlayCaptura -PythonPath <directorio temporal>`: importación y compilación aprobadas en Unity 6000.5.8f1, con el avatar original. El banco base de perfiles y reinicio y los overlays pasaron en **640 × 480**, **1536 × 864** y **3840 × 1080**. En cada tamaño:
  - **0 nodos:** Preparación permite entrar a Captura; Grabar informa falta de señal y no crea CSV.
  - **1 nodo:** el CSV conserva solo las tres medidas Euler del sensor, además del tiempo y la condición de carga. Captura avisa **Solo telemetría** y no ofrece Comparar.
  - **3 nodos:** **Continuar con 3 de 6** conserva el foco, el perfil y Sin carga externa. El CSV contiene hombro y codo izquierdos y los tres bloques Euler. El traspaso coteja ruta, bytes, perfil y referencia; DTW devuelve **2 de 4** series y enumera hombro y codo derechos como omitidos.
  - **6 nodos:** se mantiene **Guardar e iniciar**. El CSV incluye los cuatro ángulos de banca y seis bloques Euler.
  - Las ediciones inválidas, desconocidas y duplicadas bloquean con foco; **Ver sensores sin señal** enfoca el slot vacío del caso parcial. Volver a abrir Preparación recupera el vacío explícito, la asignación válida fuera de línea y los mapas guardados. También pasó la regresión manual del banco.
- Evidencia en `%LOCALAPPDATA%\Temp\opencode\H009-d08af272`: `captura-*.log`, `H051/` (CSV, gráficas e informes DTW), `H022-PNG/h051-*.png` (Preparación y Resultados). Se cerraron los procesos del banco y se eliminaron el proyecto de prueba, sus cachés, sus preferencias y los módulos Python temporales.
- La comprobación adicional `.\tests\run_perfil_ejercicio.ps1 -VerificarOverlayCaptura -PythonPath <directorio temporal>`, con montaje habilitado, llegó al final del banco con los marcadores H-051 y H-025 en los tres tamaños. Los logs del Editor, los CSV y las capturas están en `%LOCALAPPDATA%\Temp\opencode\H009-31485cc9`; el resumen está en `H051-cierre-297dec27\banco.log`. El comando envolvente devolvió 1 al propagar `$LASTEXITCODE` tras invocar un script PowerShell sin `exit` explícito; se cotejaron el final del banco y los marcadores de cada log. Se retiraron la copia de prueba, sus cachés y los datos aislados.
- Ambos ensayos usaron transporte serie simulado; no se repitió la prueba física de H-049.
