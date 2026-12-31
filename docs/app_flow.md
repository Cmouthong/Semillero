# Flujo de SINCO

Mapa de navegación y registro de diseño. Las instrucciones de operación, demostración y recuperación están en la [guía de usuario de SINCO](../Tesis%20Unity/Documentacion/Perfiles%20de%20ejercicio.md); el arranque y la verificación, en la [guía técnica](architecture.md).

```text
Inicio → Preparar captura → Grabar → Sesión guardada → Comparar → Resultados
Inicio → Comparar archivos existentes ────────────────────┘
Inicio → Probar sin sensores → Comparación con dos CSV de demostración → Resultados
Inicio → Historial → Filtrar por perfil → Consultar sesiones por fecha → Inicio
```

| Vista | Qué muestra | Acción principal | Qué se conserva |
|---|---|---|---|
| Inicio | Ejercicio, familia y condición de carga si corresponde | Preparar captura | Último perfil y su configuración. **Comparar archivos** y **Probar sin sensores** también están disponibles. |
| Historial | Sesiones locales por fecha, incluidas las que aún no tienen análisis | Filtrar por perfil y contrastar similitud, repeticiones y rango de movimiento | Al volver se conserva la selección de Inicio. Consultar el historial no modifica CSV, diagnósticos ni gráficas. |
| Preparar captura | Ejercicio, puerto guardado, puertos detectados, estado del enlace y sensores | Guardar e iniciar / Continuar con N de M | Reintentar puerto conserva las ediciones; MAC y ejes se guardan por perfil o en modo manual. |
| Ajustar ejes | Mapas de telemetría por segmento y mapa global, desde Preparación o Captura | Guardar ejes y volver / Cancelar | Cancelar descarta el borrador local; ambas acciones devuelven el foco a Ajustar ejes en la vista de origen. |
| Captura | Avatar, señal, ayuda y resultado del centrado, estado de grabación | Centrar postura (C) / Iniciar o detener grabación | El avatar usa el mismo mapa fijo por segmento en manual y con perfil. Centrar es opcional y solo ajusta la orientación de la sesión. |
| Guía angular de Captura | Objetivos configurados por articulación y fase, con el estado de señal de cada lectura | **Ángulos (F9)** → **Elegir fase**, si el perfil tiene objetivos | La guía no cambia el perfil, la calibración ni el CSV. |
| Sesión guardada | Nombre del CSV y confirmación de guardado, dentro de Captura | Comparar esta sesión | Ruta de esa captura y perfil con el que se creó. |
| Comparación | Referencia y sesión evaluada, estado del análisis y avisos por fila | Iniciar comparación / Cancelar análisis | Ambos CSV y su procedencia al cancelar, corregir un error o volver desde Resultados. |
| Resultados | Similitud angular, cobertura, duraciones y procedencia de ambos CSV | Consultar el informe, exportar el HTML o cambiar archivos | CSV originales y PNG. Los ejemplos de **Probar sin sensores** se identifican como demostración. Un fallo de exportación no cierra Resultados. |

## Primera entrega H-013 (histórico)

Se aprovechan el menú, los paneles de Captura y la escena de Comparación existentes. **Comparar esta sesión** aparece como acción de Captura cuando se guarda el CSV de la grabación y puede abandonarse la escena. Abre Comparación con la ruta de la sesión como **archivo evaluado** y el CSV del perfil como **referencia**. El usuario puede revisar o cambiar ambos antes de ejecutar DTW. En modo manual, puede elegir la referencia desde Comparación.

| Situación | Respuesta de la interfaz |
|---|---|
| Entrar a Captura | Identifica el ejercicio en preparación y durante la captura. |
| Empezar con módulos asignados pero sin señal | La toma espera señal y registra la ausencia inicial. Si se detiene sin recibir nada, no publica un CSV. |
| Detener sin muestras o con error de guardado | Informa del problema. No ofrece un CSV anterior como resultado del intento fallido. |
| Pérdida total después de haber registrado muestras | Si se guardó el tramo válido, permite compararlo bajo el mismo flujo. |
| Abrir Comparación desde Inicio | Permite elegir archivos sin arrastrar automáticamente una sesión de otra entrada anterior. |
| Seleccionar un CSV de perfil sintético | La interfaz y el resultado lo identifican como demostración. |

Verificación: `init.ps1 -RequireUnity`, el banco de perfiles en una copia aislada con telemetría sintética y una comprobación del control de navegación en Unity. El banco debe comprobar el archivo evaluado exacto y la referencia del perfil, además del acceso manual desde Inicio.

## Ajustes de usabilidad H-014 (histórico)

- **Captura:** el resumen y **Comparar esta sesión** deben quedar separados de **Grabar**, **Reiniciar** y **Cambiar EJES** en ultrapanorámico (3840 × 1080), manteniendo los controles alcanzables también en 1536 × 864 y 640 × 480.
- **Comparación:** cancelar el diálogo conserva la selección. Vaciar el campo de referencia o de evaluado deselecciona ese archivo, aunque estuviera precargado. Si falta alguno al iniciar, se identifica el campo faltante y se conserva la otra selección.

## Rediseño de Comparación H-016 (histórico)

Primera entrega visual de **Estudio de movimiento**. Comparación conserva la misma escena y acciones. La **Referencia** y la **Sesión evaluada** ocupan filas propias, con campo y selector asociados. **Iniciar comparación** conduce a los resultados: similitud angular con porcentaje por articulación y reporte desplazable con la procedencia de la referencia. Una demostración sintética se identifica antes y después del análisis. La navegación de vuelta sigue disponible desde ambas vistas.

La interfaz usa azul tinta (`#101D2B`), pizarra (`#203447`), blanco frío (`#F1F6FA`), gris azulado (`#A9BAC8`), cian (`#65D8F1`) y coral (`#FF8A78`). Las etiquetas se alinean a la izquierda y los porcentajes a la derecha. El texto de la acción principal va en tinta sobre cian; los estados y avisos incluyen texto para que el color no sea la única señal. Se comprueban las acciones, el foco y el layout en 640 × 480, 1536 × 864 y 3840 × 1080 usando el banco aislado según el alcance de cada prueba.

## Dirección visual: Estudio de movimiento

| Entrega | Estado | Alcance |
|---|---|---|
| **H-016 · Comparación** | Implementada y aprobada | Dos filas de selección y resultados centrados en la similitud angular. [Informe de implementación](../progress/impl_H-016.md) y [revisión](../progress/review_H-016.md). |
| **H-021 · Inicio** | Implementada y aprobada | El nombre del ejercicio seleccionado encabeza la vista, con su familia y la condición de carga junto al selector. **Preparar captura** es la acción principal; **Comparar archivos** sigue visible como entrada directa. [Revisión](../progress/review_H-021.md). |
| **H-022 · Preparación y Captura** | Implementada y aprobada | Preparación ordena ejercicio, puerto, sensores y ejes. En Captura, el avatar conserva el centro; señal, **Grabar / Detener** y **Comparar esta sesión** comparten la zona de control. [Revisión](../progress/review_H-022.md). |

Las tres entregas comparten la paleta del piloto, **Barlow Semi Condensed** para títulos e **IBM Plex Sans** para controles y lectura. En Captura, **1** muestra el frente del avatar, **2** la parte de atrás, **3** la izquierda y **4** la derecha. Las flechas navegan por la interfaz cuando hay un control enfocado.

## Recuperación del receptor (H-023)

En Preparación puedes escribir el COM o elegirlo de la lista. **Reintentar puerto** prueba esa selección; **Guardar e iniciar** la guarda. Si el puerto falla, SINCO mantiene el nombre elegido. Un puerto abierto puede estar esperando tramas válidas o recibir tramas de un nodo sin asignar; la toma puede empezar con al menos un módulo asignado y solo conserva entregas de esas asignaciones.

En Captura, **Reintentar puerto** vuelve a probar el mismo COM y se habilita también durante una toma si ese puerto falla. El estado de señal cuenta los sensores asignados en línea. Si falta uno, indica su segmento; si faltan varios, sus tarjetas en la lista muestran **Sin señal**. Para elegir otro COM, usa **Reiniciar** y vuelve a Preparación.

## Señal actual y última toma (H-038)

En Preparación, **Receptor USB** indica el estado del COM y si llegan tramas válidas. **Sensores asignados** muestra cuántas asignaciones válidas tienen señal. Por ejemplo, «Recibe tramas» y «0 de 6 en línea» pueden aparecer juntos cuando transmite un nodo sin asignar. Con el puerto abierto, **Ver sensores sin señal** desplaza la lista y enfoca la primera MAC válida sin señal, en el orden actual y sin modificar las ediciones. Los errores de asignación aparecen junto al campo correspondiente.

En Captura, **Señal actual** y **Última toma o intento** se leen por separado. Si vuelve la señal después de un intento fallido, el aviso sigue describiendo ese intento. La acción principal cambia entre **Grabar**, **Detener**, **Reintentar CSV** y **Comparar esta sesión**. Si se ofrece comparar el CSV guardado, **Grabar nueva** sigue disponible como acción secundaria. Si falla la escritura, también puedes **Descartar CSV**.

Al guardar la toma, SINCO escribe un archivo `.diagnostico.json` junto al CSV, con el mismo nombre base. Registra el puerto, el intervalo observado, las tramas que el Player aceptó por sensor, los descartes que pudo contar y el motivo del corte si lo hubo. Comparación sigue usando el CSV.

## Captura parcial con un perfil (H-051)

Puedes conservar el perfil elegido y continuar si solo está disponible una parte de sus sensores. Por ejemplo, **Continuar con 3 de 6** abre Captura con el perfil de banca. Un campo vacío deja el segmento sin asignar. Una MAC inválida, duplicada o un número de nodo desconocido se debe corregir en Preparación. Las filas distinguen los segmentos sin asignar de los que tienen una MAC válida pero no reciben señal. Preparación indica si la señal actual permite solo telemetría o cuántos ángulos podrían salir si se obtiene orientación al grabar.

Cada toma fija sus columnas según los módulos asignados. Durante la grabación, **Estado de la toma** identifica una pérdida parcial, una pérdida de todos los módulos o una recuperación. Si un corte termina entre fotogramas y el lector siguió activo, al reanudar se indican los módulos que perdieron señal y ya se recuperaron. **Detener** conserva también lo recibido antes y después de los cortes. El [archivo de continuidad](contrato-sesion.md#continuidad-y-tramas-originales-continuidadtsv) acompaña al CSV con las tramas originales, los huecos y las pausas del proceso. Si solo hay telemetría, puedes guardar; **Comparar esta sesión** requiere al menos un ángulo medido. Al comparar, se conserva la referencia del perfil y Resultados muestra cuántas series pudieron compararse.

## Análisis y recuperación en Comparación (H-024)

Al iniciar, se lee **Analizando las sesiones…** junto a **Cancelar análisis**. La acción ocupa el mismo lugar y recibe el foco; las dos filas siguen visibles. **Volver al inicio** también cancela la ejecución al salir. Para conservar los archivos y volver a intentar en la misma vista, elige **Cancelar análisis** y espera a que reaparezca **Iniciar comparación**.

Si un archivo falta o no se puede abrir, la fila indica cuál debes corregir. Si el analizador rechaza los datos, revisa que los CSV tengan muestras con ángulos y columnas en común. Si falla el auxiliar autónomo y el script de respaldo está presente, SINCO prueba Python; un fallo de ambos deja disponibles las dos selecciones. Los detalles técnicos quedan en el log de Unity con la etiqueta `[COMPARADOR]`.

## Archivos de Comparación (H-042)

Cada fila muestra el rol, el nombre del CSV, la carpeta y cómo se cargó: desde el perfil, desde Captura, con el selector o mediante la edición del campo. Una referencia embebida de demostración se indica como **Demo del perfil**. Si dos CSV tienen el mismo nombre, la vista destaca la parte de la carpeta que los distingue, aunque esté en un directorio intermedio.

El campo **Ruta** sigue editable. Muestra `/` como separador y se desplaza horizontalmente al mover el cursor. Para copiar la ruta original completa, enfoca el campo y usa **Ctrl+A** y **Ctrl+C**. **Enter** o salir del campo confirma la edición; **Escape** restaura la ruta y su procedencia. Al confirmar un campo vacío se quita solo ese archivo. Para una referencia incluida en el perfil, el campo contiene su nombre, ya que el CSV no tiene una ruta en disco para seleccionar. Cancelar el selector mantiene la fila y devuelve el foco a su botón. Cancelar el análisis o elegir **Cambiar archivos** en Resultados deja ambas selecciones y sus orígenes tal como estaban. Un error de CSV lleva el foco al campo de la primera fila afectada.

## Resumen de Resultados (H-043)

El porcentaje y la cobertura quedan juntos arriba. **100 % y 1 de 4** significa que la única serie comparada coincide tras el alineamiento angular; las otras tres quedan fuera de la puntuación. El informe las identifica, sin añadir barras de 0 %. La similitud angular no evalúa el ritmo, la técnica ni la seguridad del movimiento.

Debajo de las cifras se leen la duración y la procedencia de cada CSV. Si el analizador no publica una duración utilizable para uno de los archivos, ese campo dice **duración no disponible**. Las barras, el informe completo y las rutas están en el área desplazable; el analizador sigue guardando los PNG en `Graficos` dentro de la carpeta de registros.

## Modo de pantalla y teclado (H-044)

**Modo de pantalla (F11)** permanece a la vista mientras se desplaza el reporte. En las barras, el asterisco identifica las articulaciones destacadas por el perfil. **Tab** avanza entre controles disponibles y **Mayús+Tab** retrocede; una lista desplegada conserva las flechas y **Escape**. Al cerrar **Detalles del sensor**, el foco vuelve al botón que abrió el detalle.

## Ayuda junto a la acción (H-025)

Preparación indica dónde identificar el COM del receptor y qué poner en cada fila de sensores. **Aplicar a todos** cambia el borrador de ejes de telemetría. El [mapa fijo del avatar](presets.md#montaje-físico-estándar) se aplica al abrir Captura. Con señal, ponte de pie con los brazos abajo y las palmas hacia los muslos, quédate inmóvil y pulsa **Centrar postura** o **C** con el foco fuera de los campos de edición. El resultado indica cuántos segmentos se centraron para la sesión y por qué se rechazaron los demás. La sensibilidad empieza en 50 %; en los controles de la vista del avatar puedes reducirla para suavizar la respuesta o subirla para reducir el retardo.

## Probar sin sensores (H-046)

Desde Inicio, **Probar sin sensores** carga la referencia sintética existente y una toma evaluada sintética, ambas de press banca plano. Los dos CSV vienen con SINCO y se identifican como demostración antes y después del análisis. Se puede sustituir cualquier fila con el selector o escribiendo otra ruta; cancelar conserva los orígenes. Al volver a Inicio, **Comparar archivos** abre con la referencia del perfil seleccionado, si la hay, y el evaluado vacío.

**Sin carga externa** describe el mismo gesto sin peso añadido. Es una condición de la sesión y la demostración no la modifica.

## Siguientes mejoras

- [Plan incremental de usabilidad y front end](plan-usabilidad-frontend.md): prioridades por vista, dirección visual, orden de ejecución y criterios de validación.
