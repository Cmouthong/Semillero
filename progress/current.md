# Sesión actual

- **Feature activa:** ninguna. H-015 se cerró con revisión independiente y verificación local en verde; el workflow sigue sin publicarse. Evidencia: [review_H-015.md](review_H-015.md).
- **Última publicación:** H-013 y H-014 en `origin/main` (`9bbc832`). Los cierres y la evidencia anterior están en [la bitácora](history.md).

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
