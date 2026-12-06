# Sesión actual

- **H-014 cerrada:** la segunda revisión independiente confirmó la disposición de Captura y los ejes globales a 32:9, así como la deselección de cada CSV sin afectar al otro. Pasaron el preflight, el banco de Unity y la suite del analizador. Evidencia: [review_H-014.md](review_H-014.md).
- **H-013 cerrada:** la revisión independiente verificó el archivo y el perfil precargados, la apertura manual desde Inicio y la ausencia de un enlace tras un intento fallido. Pasaron el preflight, el banco de Unity y la suite del analizador. Evidencia: [review_H-013.md](review_H-013.md).
- **H-012 cerrada:** la revisión independiente reprodujo el rechazo sin señal, la detención automática y el guardado del tramo válido. Pasaron el banco de Unity y el preflight. La señal parcial sigue permitida. Evidencia: [review_H-012.md](review_H-012.md).
- **H-011 cerrada:** la revisión independiente confirmó la convención de ambos codos, la carga y el análisis del CSV corregido en Unity y la compatibilidad con grabaciones anteriores. Pasaron la suite del analizador, el preflight y el banco de Unity. Evidencia: [review_H-011.md](review_H-011.md).
- **H-010 cerrada:** el promedio de cadera cuenta una vez y los ángulos se conservan como texto hasta validarlos. La revisión independiente confirmó el rechazo de booleanos incluso en el CSV de 32 769 muestras, la compatibilidad con CSV anteriores y el caso numérico válido con el auxiliar. Evidencia: [review_H-010.md](review_H-010.md).

## Checkpoint anterior — H-009

- **2026-12-05 — H-009 cerrada:** la revisión independiente aprobó el catálogo extensible y el retiro del pedaleo residual. `init.ps1 -RequireUnity` y las dos suites pasaron.
- **Alcance entregado:** menú con banca plana, banca inclinada y press de hombros de pie en **Empuje**, sentadilla en **Piernas** y peso muerto en **Bisagra de cadera**. Añadir una variante de pesas o calistenia solo requiere un asset. **Sin carga externa** es una condición de sesión que no duplica perfiles ni registra kilos.
- **Retiro:** se eliminaron el calculador de bicicleta, los controles de estabilización de pedaleo, la visualización de RPM/potencia y los ejemplos asociados. Se conserva la lectura de grabaciones anteriores compatibles.
- **Analizador:** `comparar_sesiones.py` y `analizador_mocap_dtw.exe` solo producen análisis angular DTW. El auxiliar actualizado se genera con `compilar_analizador.py`; `comparar_sesiones.exe` es de una entrega anterior.
- **Verificación:** banco de Unity en copia limpia (perfiles, guardado de ejes, Sin carga externa, persistencia, H-005 sintética y comparación), suite del analizador con fuente y auxiliar recompilado, y `init.ps1 -RequireUnity`. Sin hardware, sin build distribuible.
- **Evidencia:** [impl_H-009.md](impl_H-009.md) y [review_H-009.md](review_H-009.md). Dirección del catálogo en [Roadmap Unity](../docs/unity-roadmap.md#dirección-del-catálogo-de-entrenamiento).

## Pendientes

- **H-005:** la prueba física del sensor #4 está aplazada hasta que el usuario indique retomarla. Falta validar el montaje de 30°, los giros y el neutro tras reiniciar. Pasos en [Traslado a otro equipo](../docs/traslado-unity.md).
- **Build de Windows:** en pausa por decisión del usuario.
- **Manuales DOCX:** conservan el alcance histórico de artes marciales y menciones a ciclismo. No hay Word ni LibreOffice en el equipo para verificar paginación e índices; editar el XML sin esa verificación puede desalinear los índices.

## Checkpoint anterior — H-006

- **2026-12-05 — H-006 cerrada:** la revisión independiente aprobó el selector y su regresión en una copia limpia de Unity. `init.ps1 -RequireUnity` y las dos suites pasaron.
- **Implementación:** el selector cargó seis slots, MACs y mapas por perfil, recuperó la selección tras reiniciar y Comparación usó el CSV del perfil. Evidencia: [impl_H-006.md](impl_H-006.md).
- **Correcciones:** **Guardar ejes y volver** persistió mapas independientes para el perfil y para Manual. El menú rechazó perfiles sin CSV y Comparación pidió una referencia manual si la selección era inválida. Evidencia: [review_H-006.md](review_H-006.md).
- **Dirección del equipo:** priorizar banca, sentadilla, peso muerto y press de hombros de pie. Ver [Roadmap Unity](../docs/unity-roadmap.md#dirección-del-catálogo-de-entrenamiento).

## Checkpoint anterior — H-005

- **Fecha:** 2026-12-04.
- **Estado:** bloqueada por la prueba física del #4. El código y la persistencia sintética están aprobados.
- **Último montaje medido:** 56,05° respecto al plano alineado; falta volver al plano, usar la guía de 30° y repetir los giros.
- **Neutro entre procesos:** el control alineado recuperó la referencia exacta sin **C**, pero el neutro mundial de `Hips` difirió 18,92°. La deriva de ≈0,10°/s en reposo es coherente con el sesgo del giroscopio y la limitación 6-DoF.
- **Detección de reposo:** ventana de 0,65 s con giro medio ≤0,35°/s, RMS ≤1,25°/s y pico ≤3°/s. La reproducción del CSV real dio 368 ventanas elegibles y ninguna con un giro sostenido de 1°/s.
- **Evidencia:** `C:\Semillero-local\H5-fis2`, `C:\Semillero-local\H5-Q01` y `progress/impl_H-005.md`.
- **Alcance:** el build de Windows sigue en pausa.
