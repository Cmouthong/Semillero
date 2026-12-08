# Flujo de SINCO

El recorrido principal empieza con un ejercicio y termina con una comparación de la captura. La interfaz debe mostrar en qué paso está el usuario, qué puede hacer ahora y cómo retomar el recorrido si algo falla.

```text
Inicio → Preparar captura → Grabar → Sesión guardada → Comparar → Resultados
Inicio → Comparar archivos existentes ────────────────────┘
```

| Vista | Qué muestra | Acción principal | Qué se conserva |
|---|---|---|---|
| Inicio | Ejercicio seleccionado, su familia y la condición de carga si corresponde | Preparar captura | Último perfil y su configuración. La comparación de archivos existentes queda accesible desde aquí. |
| Preparar captura | Nombre del ejercicio, puerto y configuración de sensores del perfil | Guardar e iniciar | MAC y ejes por perfil; la configuración manual conserva sus propios valores. |
| Captura | Avatar, estado de sensores y estado de grabación | Iniciar o detener grabación | El ejercicio activo y la condición de carga durante la sesión. |
| Sesión guardada | Nombre del CSV y confirmación de guardado, dentro de Captura | Comparar esta sesión | Ruta de esa captura y perfil con el que se creó. |
| Comparación | Referencia y sesión evaluada, ambas identificadas y reemplazables | Iniciar comparación | La selección mientras se corrige un error o se cambia uno de los archivos. |
| Resultados | Parecido angular, articulaciones comparadas y procedencia de la referencia | Consultar resultados o comparar otra sesión | CSV originales y resultados ya generados. Una referencia sintética se identifica como demostración. |

## Primera entrega H-013

Se aprovechan el menú, los paneles de Captura y la escena de Comparación existentes. **Comparar esta sesión** aparece como acción de Captura cuando se guarda el CSV de la grabación y puede abandonarse la escena. Abre Comparación con la ruta de la sesión como **archivo evaluado** y el CSV del perfil como **referencia**. El usuario puede revisar o cambiar ambos antes de ejecutar DTW. En modo manual, puede elegir la referencia desde Comparación.

| Situación | Respuesta de la interfaz |
|---|---|
| Entrar a Captura | Identifica el ejercicio en preparación y durante la captura. |
| Empezar sin señal asignada | Muestra el aviso de reintento. No hay sesión nueva para comparar. |
| Detener sin muestras o con error de guardado | Informa del problema. No ofrece un CSV anterior como resultado del intento fallido. |
| Pérdida total después de haber registrado muestras | Si se guardó el tramo válido, permite compararlo bajo el mismo flujo. |
| Abrir Comparación desde Inicio | Permite elegir archivos sin arrastrar automáticamente una sesión de otra entrada anterior. |
| Seleccionar un CSV de perfil sintético | La interfaz y el resultado lo identifican como demostración. |

Verificación: `init.ps1 -RequireUnity`, el banco de perfiles en una copia aislada con telemetría sintética y una comprobación del control de navegación en Unity. El banco debe comprobar el archivo evaluado exacto y la referencia del perfil, además del acceso manual desde Inicio.

## Ajustes de usabilidad H-014

- **Captura:** el resumen y **Comparar esta sesión** deben quedar separados de **Grabar**, **Reiniciar** y **Cambiar EJES** en ultrapanorámico (3840 × 1080), manteniendo los controles alcanzables también en 1536 × 864 y 640 × 480.
- **Comparación:** cancelar el diálogo conserva la selección. Vaciar el campo de referencia o de evaluado deselecciona ese archivo, aunque estuviera precargado. Si falta alguno al iniciar, se identifica el campo faltante y se conserva la otra selección.

## Rediseño de Comparación H-016

Primera entrega visual de **Estudio de movimiento**. Comparación conserva la misma escena y acciones. La **Referencia** y la **Sesión evaluada** ocupan filas propias, con campo y selector asociados. **Iniciar comparación** conduce a los resultados: similitud angular con porcentaje por articulación y reporte desplazable con la procedencia de la referencia. Una demostración sintética se identifica antes y después del análisis. La navegación de vuelta sigue disponible desde ambas vistas.

La interfaz usa azul tinta (`#101D2B`), pizarra (`#203447`), blanco frío (`#F1F6FA`), gris azulado (`#A9BAC8`), cian (`#65D8F1`) y coral (`#FF8A78`). Las etiquetas se alinean a la izquierda y los porcentajes a la derecha. El texto de la acción principal va en tinta sobre cian; los estados y avisos incluyen texto para que el color no sea la única señal. Se comprueban las acciones, el foco y el layout en 640 × 480, 1536 × 864 y 3840 × 1080 usando el banco aislado según el alcance de cada prueba.

## Dirección visual: Estudio de movimiento

| Entrega | Estado | Alcance |
|---|---|---|
| **H-016 · Comparación** | Implementada y aprobada | Dos filas de selección y resultados centrados en la similitud angular. [Informe de implementación](../progress/impl_H-016.md) y [revisión](../progress/review_H-016.md). |
| **H-021 · Inicio** | Implementada y aprobada | El nombre del ejercicio seleccionado encabeza la vista, con su familia y la condición de carga junto al selector. **Preparar captura** es la acción principal; **Comparar archivos** sigue visible como entrada directa. [Revisión](../progress/review_H-021.md). |
| **H-022 · Preparación y Captura** | Implementada y aprobada | Preparación ordena ejercicio, puerto, sensores y ejes. En Captura, el avatar conserva el centro; señal, **Grabar / Detener** y **Comparar esta sesión** comparten la zona de control. [Revisión](../progress/review_H-022.md). |

Las tres entregas comparten la paleta del piloto, **Barlow Semi Condensed** para títulos e **IBM Plex Sans** para controles y lectura. En Captura, **1** muestra el frente del avatar, **2** la parte de atrás, **3** la izquierda y **4** la derecha. Las flechas navegan por la interfaz cuando hay un control enfocado.

## Siguientes mejoras

- Preparación y recuperación de conexión: mostrar el puerto seleccionado y distinguir puerto abierto, espera de señal y señal parcial; mover ajustes avanzados fuera del recorrido habitual.
- Análisis sin bloquear la interfaz: mostrar progreso y conservar ambos archivos ante un error.
