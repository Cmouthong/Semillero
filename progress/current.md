# Sesión actual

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

## Pendientes

- **Validación de la beta de Windows:** falta probar el instalador en Windows limpio con una cuenta estándar y comprobar el recorrido real con el receptor y nodos. La versión preliminar no está firmada.
- **Manuales DOCX:** conservan el alcance histórico de artes marciales y menciones a ciclismo. No hay Word ni LibreOffice en el equipo para verificar paginación e índices; editar el XML sin esa verificación puede desalinear los índices.

## H-005 cerrada: evidencia de calibración

- **Alcance de cierre:** se retiró del backlog el ensayo físico instrumentado a 30° y la medición formal del neutro. La validación física con la persona fue visual; la persistencia y la independencia de los mapas se verificaron en el banco sintético. Se conservan las mediciones de los ensayos anteriores.

- **2026-12-10, montaje sobre una persona:** COM5, sensor #4. El reinicio inmóvil en mesa redujo la media vectorial del giroscopio de 1,329 a 0,041 °/s. En la copia aislada `H005-persona-a3cccad9` se guardó la referencia `Cadera / Hips / CC:50:E3:3B:C4:81` (48 muestras, media 0,142 °/s y RMS 0,456 °/s). `Editor.log` registra el guardado en la línea 18839, la recarga de Captura en 19002 y la reapertura de COM5 en 19065, sin nuevo guardado. Se verificó la clave de esa copia y el usuario confirmó visualmente el neutro y la respuesta a las inclinaciones anterior y lateral. No se midieron los ángulos del avatar. El uso real de COM5 requirió un ajuste temporal de lectura en esa copia; las fuentes del repositorio no cambiaron.

- **Prueba anterior:** 2026-12-04.
- **Último montaje medido:** 56,05° respecto al plano alineado; falta volver al plano, usar la guía de 30° y repetir los giros.
- **Neutro entre procesos:** el control alineado recuperó la referencia exacta sin **C**, pero el neutro mundial de `Hips` difirió 18,92°. La deriva de ≈0,10°/s en reposo es coherente con el sesgo del giroscopio y la limitación 6-DoF.
- **Detección de reposo:** ventana de 0,65 s con giro medio ≤0,35°/s, RMS ≤1,25°/s y pico ≤3°/s. La reproducción del CSV real dio 368 ventanas elegibles y ninguna con un giro sostenido de 1°/s.
- **Evidencia:** `C:\Semillero-local\H5-fis2`, `C:\Semillero-local\H5-Q01` y `progress/impl_H-005.md`.
- **Alcance:** el build de Windows sigue en pausa.
