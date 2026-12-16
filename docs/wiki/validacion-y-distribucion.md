# Validación y distribución

| Evidencia | Qué respalda | Límite |
|---|---|---|
| [H-049: tres nodos físicos](../../progress/impl_H-049.md) | En COM5 y modo manual, apagar Cadera conservó el tramo válido; los otros dos nodos siguieron transmitiendo. Cadera se recuperó sin reabrir el puerto y el CSV exacto se comparó. | Player anterior a H-051 y H-053; no certifica el perfil parcial ni el JSON con nodos reales. |
| [H-051: perfil parcial simulado](../../progress/impl_H-051.md) | Se ensayaron 0, 1, 3 y 6 nodos simulados. Con tres, Comparación mantuvo perfil, referencia y CSV exacto, con cobertura de 2 de 4. | No caracteriza el enlace físico. |
| [H-053: diagnóstico y rendimiento simulados](../../progress/impl_H-053.md) | Pasaron pérdida selectiva, reintento de guardado y comparación si falla el JSON. El Player aceptó 21.600 tramas por toma de rendimiento sin descartes de cola ni rechazos. | Una toma superó el presupuesto histórico de reemplazos antes de pose en un segmento (6,42 % frente a 5 %); esa medida es distinta de descartes y rechazos. |
| [H-048: actualización en Windows limpio](../../progress/impl_H-048.md) | Una cuenta estándar en Windows 10 LTSC x64 actualizó de beta.2 a una candidata local beta.3, comparó sin Python y conservó datos al desinstalar. | La candidata no se publicó. La prueba no valida Windows 11 ni captura física. |

## Qué falta para ampliar esas conclusiones

- **Primera experiencia:** H-047 requiere observar a 3–5 personas nuevas recuperando una conexión o toma simulada e interpretando la cobertura sin ayuda. Los bancos automatizados sirven para preparar los casos. [Plan de usabilidad](../plan-usabilidad-frontend.md) · [estado de H-047](../../feature_list.json).
- **Integración física:** repetir pérdida selectiva y recuperación con el perfil parcial y el diagnóstico por toma en una revisión que incluya H-051 y H-053. Registrar revisión, nodos y perfil; el ensayo físico anterior da un [protocolo de partida](../../progress/impl_H-049.md#protocolo-de-ensayo).
- **Precisión:** la medición angular instrumentada sigue diferida. El [protocolo H-050](../protocolo-precision-angular.md) fija la referencia y la sincronización necesarias.
- **Distribución:** la última beta publicada registrada en esta ingesta es [0.1.0-beta.2](https://github.com/Cmouthong/Semillero/releases/tag/v0.1.0-beta.2). No incluye H-051 a H-053. Consulta los [releases](https://github.com/Cmouthong/Semillero/releases) para comprobar si hay otra versión disponible.

**Relacionado:** [Captura y diagnóstico](captura-y-diagnostico.md) · [Comparación angular](comparacion-angular.md).
