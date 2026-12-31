# Registro de la wiki

## [2026-12-16] ingesta | Captura, Comparación y validación

- Se creó el [índice](index.md) y se sintetizaron la [arquitectura](../architecture.md), el [flujo de SINCO](../app_flow.md), los informes [H-048](../../progress/impl_H-048.md), [H-049](../../progress/impl_H-049.md), [H-051](../../progress/impl_H-051.md) y [H-053](../../progress/impl_H-053.md), el [protocolo de precisión](../protocolo-precision-angular.md) y el [plan de usabilidad](../plan-usabilidad-frontend.md).
- Páginas: [Captura y diagnóstico](captura-y-diagnostico.md), [Comparación angular](comparacion-angular.md) y [Validación y distribución](validacion-y-distribucion.md). Las conclusiones se basan en los informes rastreados; no se reabrieron los artefactos locales ni se repitieron los ensayos.

## [2026-12-16] ingesta | Retrospectiva del arnés

- Fuentes: informes de implementación [H-054](../../progress/impl_H-054.md), [H-055](../../progress/impl_H-055.md), [H-056](../../progress/impl_H-056.md), [H-057](../../progress/impl_H-057.md) y [H-058](../../progress/impl_H-058.md).
- Revisiones: [H-054](../../progress/review_H-054.md), [H-055](../../progress/review_H-055.md), [H-056](../../progress/review_H-056.md), [H-057](../../progress/review_H-057.md) y [H-058](../../progress/review_H-058.md).
- Páginas: [Lecciones del arnés](lecciones-del-arnes.md) e [índice](index.md). Se identificó una comprobación repetida y se delimitó qué evidencia requiere lectura humana.

## [2026-12-16] ingesta | Evaluación arquitectónica y prioridades deportivas

- Fuentes: [evaluación arquitectónica](../evaluacion-arquitectura.md), [plan de calidad](../plan-calidad-arquitectura.md), [plan de usabilidad](../plan-usabilidad-frontend.md), [arquitectura](../architecture.md), [backlog](../../feature_list.json), [CI](../../.github/workflows/ci.yml), [manual de cálculo y análisis](../../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md) e [informe de implementación de H-060](../../progress/impl_H-060.md).
- Páginas: [Salud arquitectónica y prioridades deportivas](salud-arquitectonica.md) e [índice](index.md). La síntesis evalúa la revisión `a21712d` mediante lectura de código, documentos y CI, sin ejecutar Unity, hardware ni sesiones con usuarios; declara además las dependencias pendientes de H-047 y H-050.

## [2026-12-16] revisión | Contrato de sesión y lógica pura en CI (H-061)

- Fuentes: [contrato de sesión y análisis](../contrato-sesion.md), [arquitectura](../architecture.md), [verificación](../verification.md), [CI](../../.github/workflows/ci.yml), [ContinuidadToma.csproj](../../tests/ContinuidadToma.csproj), [verificar_contrato.py](../../tests/verificar_contrato.py), [feature_list.json](../../feature_list.json) e informe de implementación [H-061](../../progress/impl_H-061.md).
- Páginas: [Captura y diagnóstico](captura-y-diagnostico.md), [Comparación angular](comparacion-angular.md) y [Salud arquitectónica y prioridades deportivas](salud-arquitectonica.md). Se actualiza el estado de las deudas 1 y 2 para la implementación de H-061 sin reescribir la evaluación base `a21712d`. H-067 continúa pendiente.

## [2026-12-16] revisión | Qué tomas se pueden comparar (H-061)

- [Comparación angular](comparacion-angular.md) distingue los CSV válidos de Captura de los [requisitos del par para DTW](../contrato-sesion.md#requisitos-del-par-para-dtw-y-csv-legados). La [prueba sintética C#-Python](../../tests/verificar_contrato.py) cubre ambos resultados de la comparación; el esquema de diagnóstico usa los contadores de [Conexion.cs](../../Tesis%20Unity/Assets/Scripts/Conexion.cs).

## [2026-12-16] ingesta | Recuperación del historial local (H-064)

- [Salud arquitectónica](salud-arquitectonica.md) contrasta el orden propuesto con el [almacenamiento de H-064](../architecture.md#historial-local-h-064) y su [prueba sintética](../../tests/VerificarHistorial.cs). Las fichas permiten recuperar métricas sin depender de la centralización de preferencias.

## [2026-12-17] ingesta | Objetivos angulares configurables (H-065)

- [Salud arquitectónica](salud-arquitectonica.md) recoge la [guía de Captura por fase y cobertura](../architecture.md#guía-angular-por-perfil-h-065) y distingue su evidencia sintética de los ensayos de H-047 y H-050.

## [2026-12-17] ingesta | Informe de sesión para revisión (H-066)

- [Comparación angular](comparacion-angular.md) enlaza la [exportación desde Resultados](../../Tesis%20Unity/Documentacion/Perfiles%20de%20ejercicio.md#exportar-un-informe-de-sesión) y explica cómo interpretar cobertura parcial y métricas legadas ausentes en el informe.

## [2026-12-17] ingesta | Composición y preferencias (H-067)

- [Salud arquitectónica](salud-arquitectonica.md) distingue el diagnóstico original de los [propietarios del layout definidos por H-067](../architecture.md#composición-de-las-vistas-h-067) y enlaza el banco aislado de preferencias legadas.

## [2026-12-23] ingesta | Continuidad de Captura (H-080)

- [Captura y diagnóstico](captura-y-diagnostico.md) y [Comparación angular](comparacion-angular.md) describen las tomas con huecos según el [contrato de sesión](../contrato-sesion.md). Los ensayos físicos previos no acreditan la nueva publicación de tramas y huecos.
