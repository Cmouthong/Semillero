# Sesión actual

- **H-025 cerrada:** calibración visible con botón y atajo, cancelación del borrador de ejes y ayuda en Preparación, Captura y Resultados. La revisión aprobó las tres resoluciones y las regresiones de conexión y comparación. [Revisión](review_H-025.md).
- **H-024 cerrada:** Comparación responde durante el análisis, permite cancelarlo y conserva las dos selecciones al corregir un fallo. La revisión aprobó también el descarte de un resultado pendiente al volver a Inicio. [Revisión](review_H-024.md).
- **H-023 cerrada:** Preparación y Captura distinguen el estado del COM, el tráfico válido y la señal de los segmentos. El reintento conserva la selección y las asignaciones. Pasaron el banco independiente en tres resoluciones, el montaje sintético y la regresión DTW. [Revisión](review_H-023.md).
- **H-018 cerrada:** guías de usuario y técnica consolidadas, con demo sin sensores, recuperación de fallos y contrato CSV/DTW. Pasaron el banco aislado, la suite DTW desde fuente y el preflight. [Revisión](review_H-018.md).
- **H-019 pendiente:** reescritura del README de SINCO con las guías consolidadas.
- **H-020 bloqueada parcialmente:** la revisión aprobó la marca visible **SINCO** y la continuidad de almacenamiento; pasaron el preflight y el banco aislado. [Revisión](review_H-020.md).
- **Renombre pendiente:** GitHub confirma `admin: false` en `Cmouthong/Semillero`; el workflow `CI` está activo y tiene una ejecución exitosa del commit `7587398`. Unity ya está cerrado y `BorradorSesion` guardada. Al intentar el cambio desde `C:\MoCap`, Windows devolvió `WinError 32` por una carpeta o archivo en uso. No se creó `C:\MoCap\SINCO` y `origin` sigue apuntando al remoto actual.
- **H-017 cerrada:** dos guías vigentes, once notas históricas archivadas y cinco auxiliares en sus rutas operativas. [Revisión](review_H-017.md).
- **Rediseño visual:** H-016, H-021 y H-022 están implementadas, aprobadas y publicadas. [Dirección visual](../docs/app_flow.md#dirección-visual-estudio-de-movimiento).
- **Última publicación:** `880f7f7` en `origin/main`, con [CI aprobado](https://github.com/Cmouthong/Semillero/actions/runs/47972867207). Los cierres y la evidencia anterior están en [la bitácora](history.md).

## Pendientes

- **H-005:** la prueba física del sensor #4 está aplazada hasta que el usuario indique retomarla. Falta validar el montaje de 30°, los giros y el neutro tras reiniciar. Pasos en [Traslado a otro equipo](../docs/traslado-unity.md).
- **Build de Windows:** en pausa por decisión del usuario.
- **Manuales DOCX:** conservan el alcance histórico de artes marciales y menciones a ciclismo. No hay Word ni LibreOffice en el equipo para verificar paginación e índices; editar el XML sin esa verificación puede desalinear los índices.

## Datos para retomar H-005

- **Fecha:** 2026-12-04.
- **Estado:** bloqueada por la prueba física del #4. El código y la persistencia sintética están aprobados.
- **Último montaje medido:** 56,05° respecto al plano alineado; falta volver al plano, usar la guía de 30° y repetir los giros.
- **Neutro entre procesos:** el control alineado recuperó la referencia exacta sin **C**, pero el neutro mundial de `Hips` difirió 18,92°. La deriva de ≈0,10°/s en reposo es coherente con el sesgo del giroscopio y la limitación 6-DoF.
- **Detección de reposo:** ventana de 0,65 s con giro medio ≤0,35°/s, RMS ≤1,25°/s y pico ≤3°/s. La reproducción del CSV real dio 368 ventanas elegibles y ninguna con un giro sostenido de 1°/s.
- **Evidencia:** `C:\Semillero-local\H5-fis2`, `C:\Semillero-local\H5-Q01` y `progress/impl_H-005.md`.
- **Alcance:** el build de Windows sigue en pausa.
