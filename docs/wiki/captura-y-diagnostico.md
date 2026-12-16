# Captura y diagnóstico

## Del receptor a una toma comparable

El emisor manda paquetes de 22 bytes al receptor por ESP-NOW. El receptor envía tramas ASCII al PC a 1.000.000 baudios. El COM identifica una conexión local: COM5 fue el del ensayo físico H-049. Puerto abierto, tramas válidas y sensores asignados en línea son estados distintos. Consulta la [arquitectura](../architecture.md) y el [flujo de Preparación y Captura](../app_flow.md).

H-051 permite **Continuar con N de M** sin dejar el perfil. Un slot vacío es válido; una MAC inválida o duplicada y un número de nodo desconocido bloquean el avance. Cero sensores asignados con señal no permite grabar. Una toma solo con telemetría se puede guardar, y **Comparar esta sesión** requiere al menos un ángulo. La toma fija sus columnas al iniciar; si se interrumpe, conserva el tramo válido. [Ensayo de captura parcial](../../progress/impl_H-051.md) · [Reglas de continuidad](../architecture.md).

## Leer el diagnóstico

H-053 guarda un `.diagnostico.json` al lado del CSV con la ventana monotónica, el puerto de inicio, tramas aceptadas por slot, descartes observables del Player, filas publicadas o recortadas y motivo de corte. Cada cifra responde a una pregunta distinta: el tiempo observado puede exceder el tramo válido, las tramas aceptadas pueden superar las filas y los contadores del Player no miden pérdidas en radio, firmware, USB ni driver. Si falla el JSON, el CSV publicado sigue disponible para Comparación. [Esquema, casos y límites](../../progress/impl_H-053.md).

H-061 documenta y versiona el [contrato de sesión y análisis](../../docs/contrato-sesion.md): cabeceras CSV, columnas angulares, `SinCargaExterna`, diagnóstico y campos JSON del analizador. La lógica pura de esquema, cabecera, `TomaCsv` y perfiles vive en módulos sin dependencias de Unity y se compila y prueba con `dotnet` en CI; el adaptador `GrabadorDatosCSV` conserva la captura, las fórmulas y la publicación.

H-049 probó corte y recuperación con tres nodos físicos en modo manual. H-051 comprobó la captura parcial **dentro del perfil** con transporte simulado. H-053 comprobó el diagnóstico con pérdida selectiva simulada. Son ensayos complementarios; consulta [validación y distribución](validacion-y-distribucion.md) para ver lo que queda por probar en hardware.

**Relacionado:** [cómo se compara el CSV guardado](comparacion-angular.md).
