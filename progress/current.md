# Sesión actual

- **H-079 cerrada localmente (R2).** En COM3 con el nodo 2, el operador confirmó el centrado de pie con botón y C y el seguimiento de la elevación lateral, frontal y giro axial. Se reabrió el CSV de 53,5 s (3.079 filas) y otra toma confirmó el sentido de los giros pequeños. Pasaron la regresión H-005, el contrato CSV y el rendimiento (p95 +0,098 %). [Informe](impl_H-079.md) · [Revisión aprobada](review_H-079.md). H-080 sigue después de integrar H-079.
- **H-077 cerrada localmente (R2).** El borrador H-080 quedó respaldado. `GrabadorDatosCSV.cs` coincide con `origin/main`. Pasaron compilación, toma simulada, relectura en Unity aislado y revisión independiente. [Informe y auditoría](impl_H-077.md) · [Revisión](review_H-077.md).
- **H-078 cerrada (R2).** Pasaron los bancos manual/perfil, CSV, centrado, H-005 y rendimiento. Captura recibió 602 tramas en diez segundos por COM5 con el nodo 2 montado; el operador confirmó la entrada directa. [Informe](impl_H-078.md) · [Revisión](review_H-078.md). Siguiente entrega: H-079.

## Investigación en pausa

- **Piloto H-072 separado.** Las tres tomas con T válida se cerraron por `Ambiguedad` en la primera bajada. No hubo gesto reservado ni activación. Se restauró el firmware habitual y se verificó la señal normal. El banco experimental y sus trazas se conservan aparte de Captura.
- **H-070 cerrada localmente (R2).** El nodo #2 completó la prueba de seis caras y tres giros en COM5. [Informe](impl_H-070.md) y [revisión aprobada](review_H-070.md).
- **H-071 integrada (R2).** El estimador de [CAFA](../docs/plan-calibracion-funcional.md) alinea el rumbo con tres bajadas dirigidas. Pasaron los gestos reservados, rotaciones compuestas, límites de rechazo y regresiones H-069 y H-005. [Informe](impl_H-071.md), [revisión aprobada](review_H-071.md) y [PR #11](https://github.com/Cmouthong/Semillero/pull/11).
- **H-069 cerrada localmente (R2).** En Captura aislada, 32 casos sintéticos reproducen mezcla, cruce e inversión; H-005 pasa en procesos separados. [Comando](../docs/verification.md#unity), [resultados](impl_H-069.md) y [revisión aprobada](review_H-069.md).
- **Continuidad CAFA:** H-072 queda bloqueada hasta que el equipo autorice retomar el ensayo físico. H-073 a H-076 dependen de ese piloto. Se conservan el [plan CAFA](../docs/plan-calibracion-funcional.md) y los [criterios originales](../feature_list.json).

## Antecedentes recientes

- **H-067 cerrada localmente (R3):** composición compartida de las vistas y un adaptador compatible con las preferencias legadas. La [revisión independiente](review_H-067.md) aprobó el código y se cumplió su condición con el [banco final](impl_H-067.md#correcciones-de-revisión-y-banco-del-líder) `H009-05362ce1`.
- **Antecedente:** H-066 integrada por [PR #9](https://github.com/Cmouthong/Semillero/pull/9) (`20aa28e`), con [CI de main verde](https://github.com/Cmouthong/Semillero/actions/runs/50209366398).
- **Antecedente:** H-065 integrada por [PR #8](https://github.com/Cmouthong/Semillero/pull/8) (`1c6d6c2`), con [CI de main verde](https://github.com/Cmouthong/Semillero/actions/runs/50187751227). H-047 y la ejecución física de H-050 siguen pendientes.
- **Antecedente:** H-064 integrada por [PR #7](https://github.com/Cmouthong/Semillero/pull/7) (`38d18b6`), con [CI de main verde](https://github.com/Cmouthong/Semillero/actions/runs/49978719306). H-066 y H-067 siguen pendientes.
- **Antecedente:** H-063 cerrada e integrada por [PR #6](https://github.com/Cmouthong/Semillero/pull/6) (CI [49959334409](https://github.com/Cmouthong/Semillero/actions/runs/49959334409) verde); [revisión independiente](review_H-063.md) e [informe](impl_H-063.md).
- **Restricciones vigentes:** H-020 bloqueada por permisos de administración y bloqueo de carpeta; H-047 requiere 3–5 participantes nuevos. El ensayo instrumentado de [H-050](impl_H-050.md) sigue aplazado.
- **Continuidad:** [backlog](../feature_list.json) · [wiki](../docs/wiki/index.md) · [historial](history.md).

## Antecedentes hasta H-053

- **H-053 cerrada:** el CSV guardado tiene un JSON de diagnóstico con la ventana, los contadores del Player y el motivo de corte. Pasaron pérdida selectiva, reintento, colisiones y Comparación aunque falle el auxiliar. [Ensayos y rendimiento](impl_H-053.md) · [Revisión aprobada](review_H-053.md).
- **H-052 cerrada:** la resta entera conservó los deltas de 16/17 ms en 8 y 24 horas simuladas y durante el cruce del contador. Pasaron las [pruebas focales y el banco de Captura](impl_H-052.md). [Revisión aprobada](review_H-052.md).
- **H-051 cerrada:** **Continuar con N de M** conserva el perfil. Los [ensayos simulados](impl_H-051.md) pasaron con 0, 1, 3 y 6 nodos en tres tamaños, incluido el CSV parcial exacto, la cobertura DTW de 2 de 4 y la regresión de montaje. [Revisión aprobada](review_H-051.md).
- **H-050 cerrada:** [protocolo de precisión angular](../docs/protocolo-precision-angular.md) del codo izquierdo con encoder independiente, sincronización verificable y criterios de error, repetibilidad y cobertura que se firman antes de medir. [Revisión aprobada](review_H-050.md). La ejecución física sigue pendiente.
- **H-049 cerrada:** el [ensayo físico](impl_H-049.md) guardó una toma con tres nodos en COM5 y conservó el tramo al apagar Cadera. El nodo se recuperó sin reintentar el puerto, el CSV exacto se comparó (89,48 % en 2 de 2 series) y se guardó otra toma con los tres nodos. [Revisión aprobada](review_H-049.md).
- **H-048 cerrada:** en Windows 10 LTSC limpio con cuenta estándar pasaron la actualización beta.2 → beta.3, Captura sin sensores, ambos selectores nativos, el análisis legado sin Python y la desinstalación con datos conservados. [Resultados](impl_H-048.md) · [Revisión](review_H-048.md). H-047 queda pendiente de participantes.
- **H-046 cerrada:** **Probar sin sensores** abrió los dos CSV incluidos en un Player Windows x64. Se conservaron el perfil, los ajustes y las grabaciones al volver a Comparación manual. Pasaron Inicio y teclado en tres tamaños y el banco general en copia nueva. [Resultados](impl_H-046.md) · [Revisión](review_H-046.md).
- **H-045 cerrada:** **Descenso con apoyo** se probó en el banco aislado desde Inicio hasta Resultados, sin cambios en producción. Pasaron la configuración manual, la recuperación de asignaciones y **Sin carga externa** como condición de sesión. [Resultados](impl_H-045.md) · [Revisión](review_H-045.md).
- **H-044 cerrada:** Modo de pantalla queda fuera del informe. Pasaron disposición, teclado, retorno del foco y contraste en tres tamaños; también F11 y ambos selectores en Player Windows x64 al 125 %. [Resultados](impl_H-044.md) · [Revisión](review_H-044.md).
- **H-043 cerrada:** Resultados muestra similitud angular, cobertura, duraciones y procedencia sin desplazar. El banco verificó 100 % con 1 de 4 series, duraciones cortas y ausentes, informe y PNG, y compatibilidad con el auxiliar de beta.2. [Resultados](impl_H-043.md) · [Revisión](review_H-043.md).
- **H-042 cerrada:** Comparación muestra nombre, procedencia y ubicación de cada CSV. Pasaron edición, cancelación, foco y precarga exacta en tres tamaños, además de ambos selectores nativos en Player Windows x64. [Resultados](impl_H-042.md) · [Revisión](review_H-042.md).
- **H-041 cerrada:** Captura muestra el nombre y estado de cada segmento; MAC, cuaterniones y temperatura están en **Detalles del sensor**. Pasaron foco, montaje y continuidad del CSV en tres tamaños. [Resultados](impl_H-041.md) · [Revisión](review_H-041.md).
- **H-040 cerrada:** la política de intervalo y vigencia se prueba sin escena desde `Conexion`. La comparación con H-039 cumplió los presupuestos y el ensayo de sesiones largas caracterizó la pérdida de precisión del timestamp sin cambiar el protocolo. [Resultados](impl_H-040.md) · [Revisión](review_H-040.md).
- **H-039 cerrada:** dos tomas de 60 s con seis nodos simulados en el Player guardaron sus CSV. Quedaron registrados latencia hasta la pose, p95 de fotograma, descartes observables, memoria y las tres cadencias del flujo. [Resultados y presupuestos](impl_H-039.md) · [Revisión](review_H-039.md).
- **H-038 cerrada:** Preparación separa receptor y sensores y permite enfocar la primera fila sin señal. Captura distingue la señal actual de la última toma y destaca la acción disponible. Pasaron recuperación, guardado y foco en tres tamaños. [Revisión](review_H-038.md).
- **H-037 cerrada:** la política de continuidad y corte se comprueba sin escena. Captura simulada conservó el tramo válido, el reintento y el traspaso a Comparación en tres tamaños. [Revisión](review_H-037.md).
- **H-036 cerrada:** `829b1f4` queda como referencia de ambos planes. Pasaron captura nominal, pérdida de señal, reintento y comparación en el Editor; se conservaron capturas y navegación por flechas en tres tamaños. [Revisión](review_H-036.md).
- **Plan de usabilidad y front end:** [secuencia](../docs/plan-usabilidad-frontend.md). H-046 habilitó la demostración desde Inicio. Sigue la evaluación con usuarios nuevos (H-047).
- **Plan de calidad y arquitectura:** [secuencia](../docs/plan-calidad-arquitectura.md). H-045 verificó la extensión del catálogo por datos y documentó sus límites.
- **H-035 cerrada:** `calcular_dtw.py` devuelve resultados estructurados que el script usa para el informe y las gráficas. Pasaron cálculo directo, suite integral con Python y el auxiliar de Windows, y copia del respaldo desde el Editor. [Revisión](review_H-035.md).
- **H-034 cerrada:** Captura reutiliza las asignaciones normalizadas y actualiza los textos cuando cambia su estado. La mediana del tramo de presentación bajó un 48–53 % con señal parcial simulada; pasaron tres resoluciones. [Revisión](review_H-034.md).
- **H-033 cerrada:** el trabajo DTW valida los CSV, ejecuta el analizador y devuelve un resultado estructurado a Comparación. Pasaron el banco sin escena, el ensayo .NET y Comparación a tres resoluciones. [Revisión](review_H-033.md).
- **H-032 cerrada:** el simulador usa el hilo y la decodificación de producción sin reescribir `Conexion.cs`. Pasaron las pruebas de formatos, perfiles y Captura simulada en tres resoluciones. [Revisión](review_H-032.md).
- **Beta de Windows:** [SINCO 0.1.0-beta.2](https://github.com/Cmouthong/Semillero/releases/tag/v0.1.0-beta.2) incluye la licencia MIT del código propio. Pasaron la actualización desde beta.1, la comprobación del texto instalado y la conservación de CSV y gráficas. [CI del tag](https://github.com/Cmouthong/Semillero/actions/runs/48862953577).
- **H-031 cerrada:** la [revisión del primer instalador](review_H-031.md) aprobó la instalación por usuario, la desinstalación y el Player de ensayo.
- **CI corregida:** `799f731` selecciona un solo `tar.exe` cuando Windows y Git aportan dos en `PATH`; [pasaron ambos jobs](https://github.com/Cmouthong/Semillero/actions/runs/48849506142).
- **H-030 cerrada:** `preparar_desarrollo.ps1` restaura el avatar original de una fuente autorizada según el inventario. Un clon importó y abrió las tres escenas en Unity. [Revisión](review_H-030.md).
- **H-029 cerrada:** Captura acumula muestras numéricas; el CSV se formatea y escribe en segundo plano. El banco Unity verificó el reintento, la retirada y restitución del CSV y el traspaso a Comparación. [Revisión](review_H-029.md).
- **H-028 cerrada:** Resultados muestra similitud angular, cobertura y duraciones al abrir el informe. Pasaron la suite desde Python, la presentación en tres resoluciones y una prueba focal del auxiliar Windows. [Revisión](review_H-028.md).
- **H-027 cerrada:** la toma fija sensores y ángulos respaldados al iniciar. Una pérdida o pausa guarda el tramo previo con un diagnóstico. La telemetría sin ángulos conserva el CSV sin ofrecer Comparar. Pasaron Captura con señal simulada a tres resoluciones y DTW legado. [Revisión](review_H-027.md).
- **H-026 cerrada:** SINCO lee bloques ASCII acotados del CP210x. En Unity, el sensor #4 transmitió por COM5, se guardó un CSV con 119 muestras y se recuperó la señal al reabrir el puerto. Pasó el banco de Captura en tres resoluciones. [Revisión](review_H-026.md).
- **H-019 cerrada:** el README de SINCO reúne el arranque desde copia limpia, la demo sin sensores, la ruta con hardware y las guías vigentes. Pasaron el preflight, el banco aislado y la comparación del ejemplo de banca. [Revisión](review_H-019.md).
- **H-025 cerrada:** calibración visible con botón y atajo, cancelación del borrador de ejes y ayuda en Preparación, Captura y Resultados. La revisión aprobó las tres resoluciones y las regresiones de conexión y comparación. [Revisión](review_H-025.md).
- **H-024 cerrada:** Comparación responde durante el análisis, permite cancelarlo y conserva las dos selecciones al corregir un fallo. La revisión aprobó también el descarte de un resultado pendiente al volver a Inicio. [Revisión](review_H-024.md).
- **H-023 cerrada:** Preparación y Captura distinguen el estado del COM, el tráfico válido y la señal de los segmentos. El reintento conserva la selección y las asignaciones. Pasaron el banco independiente en tres resoluciones, el montaje sintético y la regresión DTW. [Revisión](review_H-023.md).
- **H-018 cerrada:** guías de usuario y técnica consolidadas, con demo sin sensores, recuperación de fallos y contrato CSV/DTW. Pasaron el banco aislado, la suite DTW desde fuente y el preflight. [Revisión](review_H-018.md).
- **H-020 bloqueada parcialmente:** la revisión aprobó la marca visible **SINCO** y la continuidad de almacenamiento; pasaron el preflight y el banco aislado. [Revisión](review_H-020.md).
- **Renombre pendiente:** GitHub confirma `admin: false` en `Cmouthong/Semillero`; el workflow `CI` está activo y tiene una ejecución exitosa del commit `7587398`. Unity ya está cerrado y `BorradorSesion` guardada. Al intentar el cambio desde `C:\MoCap`, Windows devolvió `WinError 32` por una carpeta o archivo en uso. No se creó `C:\MoCap\SINCO` y `origin` sigue apuntando al remoto actual.
- **H-017 cerrada:** dos guías vigentes, once notas históricas archivadas y cinco auxiliares en sus rutas operativas. [Revisión](review_H-017.md).
- **Rediseño visual:** H-016, H-021 y H-022 están implementadas, aprobadas y publicadas. [Dirección visual](../docs/app_flow.md#dirección-visual-estudio-de-movimiento).
- **Última publicación:** `1eeba37` en `origin/main`, con [CI aprobado](https://github.com/Cmouthong/Semillero/actions/runs/48375786855). Los cierres y la evidencia anterior están en [la bitácora](history.md).

## Notas de distribución y manuales al cierre de H-053

- **Validación de la beta de Windows:** H-048 verificó la instalación y los datos en Windows 10 limpio con cuenta estándar. H-049 verificó el recorrido físico con tres nodos en un Player de ensayo aislado. La candidata de H-048 no está firmada ni publicada.
- **Manuales DOCX:** conservan el alcance histórico de artes marciales y menciones a ciclismo. No hay Word ni LibreOffice en el equipo para verificar paginación e índices; editar el XML sin esa verificación puede desalinear los índices.

## H-005 cerrada: evidencia de calibración

- **Alcance de cierre:** se retiró del backlog el ensayo físico instrumentado a 30° y la medición formal del neutro. La validación física con la persona fue visual; la persistencia y la independencia de los mapas se verificaron en el banco sintético. Se conservan las mediciones de los ensayos anteriores.

- **2026-12-10, montaje sobre una persona:** COM5, sensor #4. El reinicio inmóvil en mesa redujo la media vectorial del giroscopio de 1,329 a 0,041 °/s. En la copia aislada `H005-persona-a3cccad9` se guardó la referencia `Cadera / Hips / CC:50:E3:3B:C4:81` (48 muestras, media 0,142 °/s y RMS 0,456 °/s). `Editor.log` registra el guardado en la línea 18839, la recarga de Captura en 19002 y la reapertura de COM5 en 19065, sin nuevo guardado. Se verificó la clave de esa copia y el usuario confirmó visualmente el neutro y la respuesta a las inclinaciones anterior y lateral. No se midieron los ángulos del avatar. El uso real de COM5 requirió un ajuste temporal de lectura en esa copia; las fuentes del repositorio no cambiaron.

- **Prueba anterior:** 2026-12-04.
- **Último montaje medido:** 56,05° respecto al plano alineado; falta volver al plano, usar la guía de 30° y repetir los giros.
- **Neutro entre procesos:** el control alineado recuperó la referencia exacta sin **C**, pero el neutro mundial de `Hips` difirió 18,92°. La deriva de ≈0,10°/s en reposo es coherente con el sesgo del giroscopio y la limitación 6-DoF.
- **Detección de reposo:** ventana de 0,65 s con giro medio ≤0,35°/s, RMS ≤1,25°/s y pico ≤3°/s. La reproducción del CSV real dio 368 ventanas elegibles y ninguna con un giro sostenido de 1°/s.
- **Evidencia:** `C:\Semillero-local\H5-fis2`, `C:\Semillero-local\H5-Q01` y `progress/impl_H-005.md`.
- **Alcance histórico:** durante ese ensayo de H-005 se pausó el build de Windows. Para la validación posterior consulta [H-048](impl_H-048.md).
