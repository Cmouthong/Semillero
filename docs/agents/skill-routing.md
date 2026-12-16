# Riesgo y elección de skills en SINCO

## 1. Clasificar por efecto

El líder recorre la tabla de arriba abajo y toma el **mayor riesgo aplicable** a la entrega. Cuenta el efecto de seguir una instrucción, aunque solo cambie Markdown. Si dos niveles son plausibles, usa el superior hasta descartar el daño con evidencia. Para cada área conserva las [pruebas obligatorias](../verification.md#ci-y-evidencia-por-área); la última columna precisa qué demostrar en el informe.

| Nivel | Efecto y ejemplo | Evidencia distintiva |
|---|---|---|
| R4 crítico | Publicar un instalador. | Identificar el artefacto por versión y hash, probar instalación y actualización limpias y ensayar la vuelta a la versión previa conservando datos. |
| R4 crítico | Cambiar el protocolo de firmware de forma incompatible. | Probar el par nuevo y el rechazo de versiones mezcladas en banco; restaurar el par anterior y verificar la recepción. |
| R4 crítico | Migración destructiva de grabaciones. | Ensayar en copia, cotejar registros conservados y eliminados y verificar la restauración desde respaldo. |
| R4 crítico | Redefinir científicamente qué mide un ángulo o índice. | Fijar referencia y tolerancias antes de medir, contrastar ambas definiciones y versionar resultados. Conservar datos crudos y reproducir el cálculo anterior. |
| R3 alto | Cambio compatible entre componentes sin redefinir la medición: añadir un campo opcional al CSV. | Seguir muestras antiguas y nuevas de Captura a Comparación y verificar resultados equivalentes frente a la misma referencia. |
| R2 medio | Comportamiento reversible de un recorrido: volver de Comparación a Inicio conservando la selección. | Mostrar estado antes y después en el camino normal y al cancelar o fallar. |
| R1 bajo | Ajuste local sin cambiar lógica ni formatos: corregir una etiqueta del gestor de presets. | Verificar la salida corregida y que la acción asociada sigue funcionando. |
| R0 documental | Solo orientación, sin efecto operativo: reparar un enlace del arnés. | Resolver destino y ancla desde el origen y recorrer la instrucción como lector. |

**R4** también cubre exposición de datos o daño físico. Antes de aplicar un cambio crítico fuera del ensayo aislado, exige autorización expresa y recuperación demostrada; si faltan, detente.

Si el implementador o el revisor detecta otro alcance o mayor impacto, pausa el paso afectado e informa al líder con el hallazgo. El líder vuelve al [ciclo](../harness.md#ciclo-de-una-feature), actualiza la decisión y reenvía límites y pruebas antes de continuar. Lo ajeno queda para otra sesión. Repite la revisión sobre la entrega final.

## 2. Elegir la ayuda mínima

Empieza sin skills. Si queda una pregunta concreta, elige **una** ayuda por vez según el rol. Los nombres identifican fuentes, no comandos. Para instalar, comprobar o retirar instrucciones y resolver homónimos, consulta el [catálogo opcional](skills.md). Comprueba en el entorno la procedencia, las instrucciones y los efectos antes de invocar. En el catálogo usa `sinco-pstack-tdd` para la regresión de la tabla. Si el destino es ambiguo, falta la ayuda o excede el permiso, usa la columna manual.

| Rol y pregunta | Ayuda opcional | Sin skills |
|---|---|---|
| Líder: ¿qué requisito falta? | Matt Pocock · `grilling` | Pedir un ejemplo aceptado y otro rechazado. |
| Líder: ¿qué consumidores afecta el cambio? | pstack · `blast-radius` | Seguir referencias desde el dato hasta sus lectores. |
| Implementador: ¿qué interfaz necesita el módulo? | Matt Pocock · `codebase-design` | Comparar dos diseños desde el código que los consume y explicitar qué detalles ocultan. |
| Implementador: ¿mejoró el rendimiento? | pstack · `benchmark-checklist` | Repetir la misma carga y métrica antes y después en el mismo equipo; informar mediana y dispersión. |
| Implementador: ¿qué causa el fallo? | Matt Pocock · `diagnosing-bugs` | Reproducir, aislar una variable y contrastar la hipótesis. |
| Implementador: ¿cómo fijar una regresión reproducible? | pstack · `tdd` | Mostrar el fallo antes y el éxito después del arreglo. |
| Revisor independiente: ¿qué fallo podría escapar a las pruebas? | gstack · `review` | Seguir el diff y archivos nuevos hasta un caso límite y comprobarlo. |

Detente al responder la pregunta. Antes de gastar más contexto, tiempo o llamadas, identifica la duda restante y qué decisión cambiaría. Si requiere ampliar recursos o permisos, vuelve al líder. R3 y R4 elevan la evidencia, no el número de agentes ni el modelo requerido.

Conserva los [permisos del rol](../../.agents/README.md). Descarta flujos que editen fuera del encargo, creen commits, publiquen o lancen otros agentes por su cuenta: por ejemplo, `qa` de gstack puede corregir y confirmar cambios; `code-review` de Matt puede delegar. Para enviar datos fuera del entorno exige autorización previa sobre destino y contenido; excluye secretos y datos privados. Sin autorización trabaja localmente.

Si `review` de gstack pretende corregir, delegar o enviar datos fuera, descarta el flujo y revisa manualmente en modo lectura. Solo el revisor independiente emite el veredicto; si falta, usa el [traspaso por archivos](../harness.md#roles-y-herramientas) y espera. El líder conserva el cierre y la publicación.
