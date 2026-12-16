# Lecciones del arnés

## Retrospectiva H-054–H-058

**Prioridad: comprobar que se puede llegar a la evidencia.** [H-054](../../progress/impl_H-054.md) resolvió rutas y anclas con Python, [H-055](../../progress/impl_H-055.md) con PowerShell y [H-057](../../progress/impl_H-057.md) volvió a preparar una comprobación con Python. Los informes documentan trabajo repetido en documentos distintos. No demuestran roturas en la wiki ni permiten estimar tiempo ahorrado.

Las revisiones de [H-054](../../progress/review_H-054.md), [H-055](../../progress/review_H-055.md) y [H-057](../../progress/review_H-057.md) repitieron la validación en clones. Compartir una prueba permite que ambos roles comprueben las mismas reglas sin depender de cómo cada uno normalice los títulos.

**Qué conservar de las pruebas.** En [H-056](../../progress/impl_H-056.md), invocar el script desde otra carpeta reveló un fallo que una ejecución con raíz explícita podía ocultar. La [revisión](../../progress/review_H-056.md) repitió ese recorrido. En [H-058](../../progress/impl_H-058.md), alterar datos o una condición en copias aisladas permitió distinguir un control eficaz de uno que solo acepta el caso actual. El [revisor](../../progress/review_H-058.md) también retiró un CSV y luego cambió una columna: cada defecto produjo un diagnóstico distinto. En la wiki importa distinguir un destino roto de una página existente pero invisible desde el índice.

**Decisión y límite.** El [control de navegación](../verification.md#navegación-de-la-wiki) cubre ambos defectos y las anclas de Markdown. Un enlace válido aún puede apuntar al ensayo equivocado. Como muestran los cambios de riesgo con formato idéntico en los [supuestos de H-055](../../progress/impl_H-055.md), decidir si la evidencia respalda la conclusión exige leer la fuente.

En el siguiente corte, el líder puede contrastar los informes de cambios en la wiki con el resultado del control: ¿bastó el comando común para comprobar la navegación sin rehacer scripts? Sin cambios de wiki en el tramo, el efecto queda sin medir. Esta síntesis usa los informes rastreados; no reproduce los ensayos originales.
