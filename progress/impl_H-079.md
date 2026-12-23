# H-079 · Primera toma del brazo derecho

Implementación de T05–T08 en `feat/H-079-captura-brazo-derecho`, base `eb4c789` (H-078 integrada). Riesgo observado **R2** por la referencia de pose y el centrado en el recorrido normal de Captura. Sin skills ni cambios de firmware.

| Criterio | Implementación |
|---|---|
| T05 · Mapa por segmento | `SensorConfig.cs`, `ConfiguracionSensores.asset` y `Conexion.cs`: el catálogo de pose tiene un mapa específico para **Brazo Derecho**. Con `+Xs` al frente, `+Ys` arriba y `+Zs` hacia la derecha en reposo, según las [caras de H-070](impl_H-070.md#seis-caras-y-repetición-de-d) y la [colocación propuesta](../docs/presets.md#montaje-físico-estándar), el cambio de mano transforma el pseudovector del giro en `(-zs, -ys, -xs, w)`. Se almacena como `z, y, -x` porque `MapearCuaternion` invierte la salida X e Y. Los mapas editables de telemetría, sus valores predeterminados y el JSON de presets conservan su formato y valores previos. |
| T06 · Postura neutra local | `ControladorHuesosMoCap.cs`: Captura guarda la pose de pie a partir de la geometría del avatar, con una holgura lateral al bajar ambos brazos y con las palmas hacia los muslos. Sin orientación válida, un segmento usa su rotación neutra respecto a su padre real; así el antebrazo y la mano acompañan al brazo. El controlador legado conserva la referencia en T y el montaje persistente. |
| T07 · Botón y C | `CompositorMoCap.Captura.cs` y `VistaCapturaMoCap.cs`: **Centrar postura (C)** muestra las instrucciones de la pose de pie. Se reutiliza `SolicitarCalibracion` de `Controlador_paneles` para ambos controles, incluidas las guardas de foco, captura ocupada y ventana de quietud. Centrar reemplaza solo la referencia de orientación en memoria. |
| T08 · Sensibilidad | `ControladorSensibilidadUI.cs` toma el valor de conexión (50 % de fábrica). En el controlador de pose fija se interpola con una semivida dependiente de la sensibilidad y del tiempo de fotograma. La rama de reposo anterior usaba velocidad angular derivada de `Quaternion.Angle` más un umbral de giroscopio y podía retener el objetivo durante un giro lento. La pose fija ahora actualiza su objetivo con cada muestra válida, converge en reposo y aplica el objetivo directamente a 100 %. La ruta H-005 y la fusión para telemetría conservan su comportamiento. |

Documentación de uso y bancos: `README.md`, `docs/architecture.md`, `docs/app_flow.md`, `docs/presets.md`, `docs/verification.md` y `Tesis Unity/Documentacion/Perfiles de ejercicio.md`.

**Corrección del [hallazgo 4 de la revisión](review_H-079.md#hallazgos-y-recomendación).** [Capturar con sensores](../README.md#capturar-con-sensores) aclara que con solo **Brazo Derecho** se guarda y se puede reabrir un CSV de telemetría, y que **Comparar esta sesión** requiere series articulares respaldadas. Se comprobaron los enlaces del apartado y de esta corrección. El cambio es documental y no requirió ejecutar Unity.

## Verificación

- `powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1` y la misma invocación con `-RequireUnity`: ambos pasaron las seis pruebas del arnés. La repetición de cierre con `-RequireUnity` pasó también el preflight estático de Unity. Logs `H079-impl-init.log`, `H079-impl-init-unity.log` y `H079-impl-init-unity-final.log`.
- `git diff --check`: pasó.
- `python -B .\tests\verificar_contrato.py` con `fastdtw` en el `PYTHONPATH` temporal: pasaron los CSV completos, parciales, con telemetría, cadera derecha, cobertura parcial, compatibilidad legada y rechazos del analizador (`H079-impl-contrato.log`, bajo `%LOCALAPPDATA%/Temp/opencode`).
- `python -B .\tests\verificar_analizador.py`: pasaron DTW, cobertura, repeticiones, gráficas, JSON y CLI legado (`H079-impl-analizador.log`).
- `python -B .\tests\verificar_wiki.py` y `python -B .\tests\verificar_referencias.py`: pasaron. Referencias: `H079-impl-referencias.log`.
- El nuevo caso `tests/VerificarBrazoDerecho.cs` entra por Inicio → Preparación → Captura. Alterna el nodo 2 y el 5 con uno solo asignado, inyecta tramas crudas con gravedad en el marco del sensor y contrasta cuaternión, dirección hombro–codo y normal de la palma. Incluye elevación lateral, frontal, giro axial, retorno, pérdida de señal, respuesta a 0,8 °/s en tres niveles y centrado repetido con los dos controles.
- `.\tests\run_perfil_ejercicio.ps1 -VerificarOverlayCaptura -PythonPath <carpeta de fastdtw>`: el límite de 600 s venció durante la primera importación de animaciones FBX (`H009-261ea1eb/importar-timeout.log`). La repetición en la misma copia aislada, con la caché parcial y un límite de 1200 s por proceso por lotes, completó la importación y la compilación (`H009-261ea1eb/importar.log`).
- En `H009-261ea1eb/perfiles-pausa.log` pasaron el caso de H-078 (mapa manual/perfil, remapeo y Euler del CSV alrededor de 180°) y el nuevo H-079. Para ambos módulos, los giros de 38,4° lateral, frontal y axial dieron errores de 0,547°, 0,675° y 0,181°; el mayor residual al volver fue 0,386°. A 0,8 °/s, la respuesta durante el giro fue 0,736°, 0,764° y 0,768° a 1 %, 50 % y 100 %, y convergió a la misma amplitud en reposo. También pasaron ambas formas de centrar, la pose con descendientes sin señal y la conservación de las preferencias. El recorrido general, posterior al caso H-079, se detuvo porque la prueba de telemetría manual inyectó una única lectura y no la registró antes de una pausa del Editor. Se hace determinista ese paso con el mismo `LateUpdate` del grabador antes de detener la toma; la guarda de continuidad en producción se conserva.
- La repetición pasó **perfiles** y **reinicio**, incluidas las comprobaciones de H-029, H-053, H-078 y H-079. Los logs finales son `H009-261ea1eb/perfiles.log` y `reinicio.log`.
- Pasaron los overlays **640 × 480, 1536 × 864 y 3840 × 1080**, incluidos el centrado, los atajos y las guardas durante la grabación. El runner no pudo mover `Temp` entre procesos por un archivo ocupado. Se completaron los tamaños pendientes con `tests/Invoke-UnityDesktop.ps1`, los mismos argumentos del banco y renombrando `Temp` dentro de la copia antes de reabrirla. Se cotejaron los siete marcadores de Captura y los tres de teclado en cada `captura-*.log`.
- `.\tests\unity_h005.ps1 -Directorio <carpeta nueva fuera del repositorio>`: **Guardar** y **Recuperar** pasaron en procesos separados, incluidas la postura en T, persistencia, giros lentos y el rechazo del cuaternión anulado por el mapa legado (`H079-H005-3940c6b6/Guardar.log`, `Recuperar.log`). El script devolvió 1 en la limpieza por rutas de más de 260 caracteres en `PackageCache`; se retiró manualmente el remanente de la copia aislada con el prefijo de ruta larga de Windows y se conservaron los logs.
- Se cerraron los procesos de los bancos y se retiraron sus copias, cachés y preferencias aisladas. Los logs, PNG y CSV generados se conservaron en las carpetas de evidencia de `%LOCALAPPDATA%/Temp/opencode`.

## Ajuste del detector de quietud después del segundo ensayo físico

- El operador volvió a informar que **Centrar postura** rechazaba el reposo. Las 20 solicitudes de `%LOCALAPPDATA%/Temp/opencode/H079-rendimiento-fisico-7466f940` fueron rechazadas. En `quietud-020` hubo una ventana de **0,784 s**, giro medio de **0,487 °/s**, RMS de **0,913 °/s** y pico de **2,03 °/s**: falló el límite de media de **0,35 °/s**. Otras ventanas se vaciaron por picos superiores a **3 °/s** o excedieron el cambio direccional admitido.
- En `Conexion.cs`, `UsaMontajeFijo` selecciona los umbrales de Captura fija: **6 °/s** de pico, **0,75 °/s** de media vectorial, **3 °/s** RMS y **2°** de variación direccional (`cos(2°) ≈ 0,99939`). Se conservan los umbrales estrictos de H-005, la ventana de **0,65 s**, la continuidad y vigencia de **0,15 s**, la magnitud de gravedad y la alineación con el filtro. El ajuste no depende del slider.
- El recálculo con Python sobre las 20 trazas y los tiempos de solicitud reprodujo los **20 rechazos** con la política anterior. Con los límites nuevos habrían pasado `004`, `016` y `020`, y se habrían rechazado las otras 17. Subir únicamente la media a **0,6 °/s** habría admitido `020` y no habría resuelto los otros dos casos. El recálculo conserva los controles de vigencia, continuidad, magnitud y alineación, y no acredita una nueva aceptación en el Player.
- `tests/H005CapturaEditor.cs` compara las dos políticas con las mismas tramas crudas sin puerto: reposo con sesgo, oscilación, pico y cambio direccional moderados, giro sostenido de **1 °/s**, movimiento excesivo y gravedad fuera de rango. El caso combinado pasó a sensibilidad **1 %** y **100 %**. `.\tests\unity_h005.ps1 -Directorio <carpeta nueva fuera del repositorio>` pasó **Guardar** y **Recuperar**, con `[H-079] PASS quietud fija y legado` en `H079Q-1633f/Guardar.log`. Se retiró la copia aislada y se conservaron este log y `Recuperar.log`. Pasaron `.\init.ps1 -RequireUnity` (`H079-impl-quietud-init-unity.log`) y `git diff --check`.

## Toma física con el ajuste

En el Player aislado, con el firmware habitual, se configuró un único vínculo: **Brazo Derecho**, nodo 2 (`5C:CF:7F:12:85:17`), por COM3. El registro de `H079-rendimiento-fisico-e723e29d/player.log` recoge ocho centrados aceptados de dieciséis solicitudes; cuatro consecutivos precedieron a la primera toma, cortada por una pausa. Después se aceptó otro centrado y se guardó la toma de 53,5 s. El operador confirmó que funcionaron tanto el botón **Centrar postura** como `C`.

Se reabrió `Registros_MoCap/SesionMoCap_2026-12-23_15-02-22-417.csv`: 3.079 filas de telemetría en 53,501 s, 3.210 tramas aceptadas, corte normal, sin filas recortadas ni descartes observados del Player. El CSV de un brazo contiene Euler del sensor y tiempo. No hay series articulares suficientes para Comparación.

La traza `pose-20261223-150222417.csv` no capturó las marcas F8. Se identificaron las fases por la orientación del avatar y la confirmación del operador de que coincidían con los gestos y retornos observados:

| Gesto | Ventana | Observación |
|---|---|---|
| Elevación lateral | 2–8 s | Hacia la derecha, ≈93° máximos; en 8–12 s quedó a 3–7° del inicio. |
| Elevación frontal | 14–20 s | Hacia delante con componente a la derecha, ≈90° máximos; en 20–24 s quedó a 14–15° del inicio. |
| Giro axial | 36–42 s | Con el brazo cerca del costado: ≈−52° a +43° respecto a la referencia de la fase, con hasta 12° de movimiento fuera del eje. |

En el último segundo la dirección del brazo estaba a 2–3° de la inicial. El antebrazo conservó su rotación relativa al brazo (`codo_delta_local_deg = 0,0000` en toda la traza). En el reposo aparente inicial, la dirección osciló hasta 0,32° respecto de su media; no hubo una observación física separada de la respuesta a un giro pequeño. El banco sintético sí verifica la respuesta a 0,8 °/s. Los ángulos describen el avatar, no la amplitud anatómica ni una precisión clínica. Se conservaron logs, trazas y CSV, y se retiraron el Player y sus preferencias aisladas.

## Rendimiento con el ajuste de quietud

Se repitieron tres ventanas de 60 s tras 10 s de calentamiento con el candidato final y la misma entrada de un módulo de la base `eb4c789`. En Unity 6000.5.8f1, D3D11 y 1536 × 864 a 60 FPS, cada ventana incluyó un centrado aceptado y una toma guardada. Todos los recorridos tuvieron foco durante la medición. Los registros del candidato tienen 3.537–3.539 filas, 3.539–3.541 tramas aceptadas por grabación y cero descartes del Player.

| Versión | P95 de CPU por recorrido (ms) | Mediana (ms) |
|---|---|---:|
| Base `eb4c789` | 16,6895 · 16,7040 · 16,6880 | 16,6895 |
| H-079 con ajuste de quietud | 16,6940 · 16,7250 · 16,7058 | 16,7058 |

Variación **+0,098 %**, dentro del límite **+10 %**. El límite de fotogramas domina esta prueba. Evidencia en `%LOCALAPPDATA%/Temp/opencode/H079-rendimiento-base-5e2b859f` y `H079-rendimiento-candidato-d3b4d6b4`; se retiraron las copias y las preferencias aisladas.

## Observación de giros pequeños

En `H079-rendimiento-fisico-0c7c7aa5`, el nodo 2 volvió a centrar correctamente (48 muestras, giro medio 0,558 °/s y RMS 1,100 °/s). Se reabrió `Registros_MoCap/SesionMoCap_2026-12-23_15-37-41-806.csv`: 1.493 filas, 1.493 tramas aceptadas, corte normal y cero descartes observados del Player. `pose-20261223-153741811.csv` registra giros axiales en ambos sentidos con el brazo cerca del costado durante los primeros 18 s, seguidos de una elevación. El operador confirmó que el Player siguió los giros reales en el mismo sentido, incluidos los pequeños. La observación es cualitativa: la traza contiene también giros mayores y no separa por marca cada giro pequeño ni mide su amplitud física. El antebrazo conservó su rotación relativa durante toda la toma.
