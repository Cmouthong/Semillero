# Plan incremental de calidad y arquitectura de SINCO

## Objetivo y punto de partida

Mejorar la fiabilidad de la captura, la corrección de la comparación y la facilidad para cambiar el código sin interrumpir el recorrido **Inicio → Preparación → Captura → Comparación**. La referencia es el modelo de calidad del producto [ISO/IEC 25010:2023](https://www.iso.org/standard/78176.html). Las prioridades y los criterios de este plan son propios de SINCO.

La base de trabajo incluye H-032 a H-035: simulación del puerto y decodificador independiente, ejecución DTW separada de la vista, optimización de la presentación de Captura y cálculo Python sin entrada o presentación. Véanse la [arquitectura actual](architecture.md#arquitectura-y-flujo-de-datos) y la [evidencia por área](verification.md#ci-y-evidencia-por-área). Antes del primer cambio de código, registrar qué revisión o conjunto de cambios incluye esa base y qué pruebas pasaron. La beta publicada y la copia de trabajo son bases distintas.

## Atributos y criterios de aceptación

| Prioridad | Característica y foco | Evidencia esperada |
|---|---|---|
| **P0** | **Fiabilidad:** tolerancia a fallos y recuperación. | Con una toma en curso, simular pérdida de un nodo, pérdida de orientación y pausas justo por debajo y en el umbral vigente de **250 ms**, según la regla aplicable. En un corte, el CSV conserva solo el tramo válido, con las columnas fijadas al iniciar y un motivo visible. Forzar un error de escritura: el reintento conserva los datos de la toma y no publica un CSV incompleto ni sobrescribe uno existente. |
| **P0** | **Adecuación funcional:** corrección de los resultados. | Las sesiones sintéticas idénticas devuelven 100 % y MAE de 0°; un caso con diferencias conocidas verifica el MAE y la puntuación. Una serie no comparable se informa en la cobertura. Las duraciones se muestran por separado y un tiempo inválido activa el eje por muestra según el contrato actual. La precisión angular física se evalúa por separado, con una referencia y protocolo definidos. |
| **P1** | **Mantenibilidad:** modularidad, analizabilidad y capacidad de prueba. | Decodificación, continuidad de la toma y cálculo DTW se prueban sin cargar una escena de captura; el cálculo Python tampoco necesita CSV ni PNG. Una variante de un ejercicio existente se añade con un asset y su CSV, sin editar lógica de Captura o Comparación. |
| **P1** | **Eficiencia de desempeño:** tiempo, recursos y capacidad. | En un PC y un escenario documentados, registrar latencia recepción → aplicación de pose, tiempo de fotograma p95, descartes observables y memoria durante una sesión repetible con seis nodos simulados. Repetir en las mismas condiciones. Fijar presupuestos de aceptación después de la línea base; la tasa del emisor no se toma como FPS ni como frecuencia del CSV. |
| **P1** | **Capacidad de interacción:** operabilidad, prevención de errores y autodescripción. | Preparación y Captura distinguen el estado del COM, la recepción de tramas válidas y la señal de los nodos asignados. Con teclado se puede reintentar el puerto, recuperar un guardado y cancelar Comparación conservando los archivos elegidos. El informe explica la cobertura parcial y el sentido de la puntuación. |
| **P1** | **Compatibilidad:** interoperabilidad y continuidad de datos. | Los CSV actuales y legados dan los resultados esperados con el script y con el auxiliar autónomo. Se preservan argumentos, diagnósticos, códigos de salida, `__JSON_DATA__` y PNG. La actualización conserva preferencias, grabaciones y gráficas. |
| **Transversal** | **Seguridad:** integridad y confidencialidad de archivos locales. | Comprobar que una referencia embebida con nombre inválido no escribe fuera del temporal, que las fuentes CSV se conservan intactas y que las pruebas no usan las preferencias o grabaciones reales. |
| **Entrega** | **Flexibilidad:** instalabilidad. | En Windows limpio y con cuenta estándar, instalar, abrir, comparar sin Python, actualizar y desinstalar; comprobar que los datos de usuario permanecen accesibles. |
| **Transversal** | **Protección (*safety*):** límites del resultado ante degradación. | Sin datos suficientes, no ofrecer una comparación como si la toma estuviera completa. Mostrar las limitaciones del resultado sin presentar la similitud DTW como una evaluación de seguridad o técnica del ejercicio. |

## Dirección de la arquitectura

```text
Escenas Unity → Casos de uso → Reglas de toma y comparación
                     │
                     └─ usa → Contratos de entrada y salida
                                         ↑ implementan
                              Adaptadores de serie, avatar,
                              archivos, preferencias y proceso DTW
```

Las escenas conservan los componentes que Unity serializa, la navegación y la presentación. Los casos de uso coordinan el trabajo; las reglas nuevas reciben datos y tiempos explícitos y no necesitan buscar objetos de escena, leer `PlayerPrefs` ni lanzar procesos. Los adaptadores se conectan en el punto de entrada que ya controla el ciclo de vida. El analizador sigue siendo un proceso local; en Python, [`calcular_dtw.py`](../Tesis%20Unity/codigos%20python/calcular_dtw.py) calcula y `comparar_sesiones.py` se ocupa del CSV, el informe y las gráficas.

La extracción puede comenzar dentro de los archivos y ensamblados existentes. Mover carpetas o introducir un `.asmdef` solo tiene sentido cuando ayude a impedir una dependencia concreta y se haya comprobado su efecto sobre escenas, prefabs y pruebas.

| Principio o patrón | Aplicación en la secuencia |
|---|---|
| **S — Responsabilidad única** · **Máquina de estados** | Extraer primero la regla de continuidad de una toma. La regla decide continuar o cortar, con motivo y punto de corte; el grabador añade o recorta filas, la publicación escribe y la vista informa. Para las transiciones basta una representación explícita mientras siga siendo legible. |
| **O — Abierto/cerrado** · **Configuración por datos** | Usar `PerfilEjercicio` para las variantes que solo cambian segmentos, referencia o presentación. Usar **Estrategia** para el cálculo o la fusión si aparece una segunda implementación que deba convivir con la actual y comparta un contrato de comportamiento. |
| **L — Sustitución de Liskov** · **Pruebas de contrato** | El transporte simulado debe reproducir apertura, fragmentación, fallo y cierre que consume Captura. El script y el auxiliar deben respetar las mismas entradas y resultados; el ejecutor debe poder cancelar y limpiar ambos. |
| **I — Segregación de interfaces** | Separar los datos que necesita el avatar de los estados que muestra la vista y de las acciones que necesita Preparación. Introducir un contrato pequeño cuando un consumidor dependa hoy de detalles ajenos a su tarea. |
| **D — Inversión de dependencias** · **Puertos y adaptadores** | Pasar los tiempos o un reloj sustituible a las reglas que dependan de él. Mantener el puerto físico, la publicación en disco y los procesos fuera de las reglas. Reutilizar los puntos de sustitución existentes antes de añadir otros; no se necesita un contenedor global. |
| **Productor–consumidor** | Mantener la lectura serie separada del trabajo de Unity, con buffers acotados. Medir dónde se acumulan o descartan muestras antes de ajustar esos límites. La vista consume estado de presentación; la frecuencia de actualización visual no gobierna el registro de la toma. |

## Secuencia de implementación

Cada etapa puede dividirse en features pequeñas del [backlog](../feature_list.json); solo una queda `in_progress`. La tabla indica el orden de dependencias, no sustituye el estado del backlog.

| Etapa | Cambio acotado | Puerta para avanzar |
|---|---|---|
| **0. Caracterizar la base** | Correr las pruebas aplicables sobre la base local. Tomar un caso de captura nominal, un corte por pérdida y una comparación conocida. Conservar entradas y resultados observables en un entorno de prueba independiente. | Están anotadas la versión de Unity, la revisión de partida, las dependencias y las pruebas que se pueden repetir. Se distingue evidencia de simulador, Editor, Player y hardware. |
| **1. Aislar la continuidad de la toma** | Empezar en `GrabadorDatosCSV.RevisarSenalDeLaToma`: extraer la decisión usando tiempos, lecturas y estado de orientación explícitos. Inicialmente, conservar el origen temporal, el umbral, el orden respecto a la pose y los mensajes. El componente existente sigue tomando las muestras y aplicando la decisión. | Pruebas directas caracterizan los límites de 250 ms, pérdida simultánea y primer punto de corte. El banco Unity verifica que un sensor tardío no altera las columnas, que el tramo se guarda y que el CSV correcto llega a Comparación. Si aparece un defecto de producto, corregirlo en una entrega distinta del refactor. |
| **2. Medir el flujo y reducir acoplamiento donde aporte** | Medir en Unity con el escenario de seis nodos. Si la evidencia lo justifica, separar en `Conexion` la actualización de vigencia y fusión del manejo del puerto, un límite a la vez. Revisar por separado la precisión de los intervalos de receptor en sesiones largas antes de cambiar el tratamiento de timestamps. | El transporte real y el simulado conservan su contrato. Se presenta un antes y un después con carga equivalente, incluidos descartes observables y p95. Si el problema no se reproduce o la separación no mejora la capacidad de prueba, conservar la estructura actual. |
| **3. Verificar extensibilidad y operación** | Añadir una variante de un ejercicio existente en la copia de ensayo y recorrerla desde el menú hasta el informe. Corregir el primer punto donde una variante de datos obligue a editar código o donde el usuario no pueda interpretar o recuperar un estado. | La variante usa assets, el modo **Sin carga externa** sigue siendo una condición de sesión y se conservan la configuración manual, el foco y las rutas de navegación. Eliminar el asset de ensayo si no se aprueba para el catálogo. |
| **4. Validar el distribuible y el sistema físico** | En la próxima entrega candidata, usar la [receta Windows](distribucion-windows.md) y probar con una cuenta estándar en Windows limpio. Cuando se retomen las pruebas físicas, repetir la toma con varios nodos y una pérdida controlada; definir antes el protocolo para medir precisión angular. | Registrar versión, escenario y resultado del Player, el instalador y el banco físico por separado. Si no se puede hacer un ensayo físico, la mejora de código puede cerrarse con su evidencia simulada; la validación física y cualquier afirmación de precisión quedan pendientes. |

## Cómo mantener el flujo de trabajo

1. **Abrir la feature con una prueba que se pueda repetir.** Ejecutar `.\init.ps1` y, para Unity, `.\preparar_desarrollo.ps1 -DryRun` y `.\init.ps1 -RequireUnity` según [el arnés](harness.md). Identificar la prueba directa y el recorrido existente que el cambio debe conservar. Usar una copia aislada con preferencias de prueba; mantener intactos el avatar, sus referencias y las grabaciones del usuario.
2. **Caracterizar, extraer y conectar.** En un mismo cambio pequeño, fijar primero el comportamiento observado, extraer la regla y conectarla desde el punto de entrada existente. Conservar los nombres, GUID y callbacks que usan las escenas y los contratos de telemetría, almacenamiento y análisis. No combinar la extracción con ajustes de fórmula DTW, calibración, protocolo o frecuencia de muestreo.
3. **Cerrar con la evidencia del nivel afectado.** Para código de Captura: preflight y recorrido afectado en el banco Unity. Para CSV o DTW: suite Python y, cuando cambie el empaquetado o se entregue el auxiliar, la misma suite con `--ejecutable`. Para un distribuible: build real y pruebas de Player e instalador. Enlazar los resultados en `progress/impl_<id>.md` y `progress/review_<id>.md`, y cerrar con el preflight y la revisión aprobados.
4. **Si falla una puerta, aislar el cambio.** Ante un CSV incompatible, un cambio inesperado en el corte, una escena rota o una regresión de rendimiento reproducible, corregir la misma feature antes de avanzar. Si depende de hardware o de otro entorno que no está disponible, documentar qué comprobación queda bloqueada y qué evidencia sí se obtuvo. Mantener disponible el último build verificado; una vez publicado un cambio, revertir solo esa unidad si es necesario, sin modificar los datos del usuario. No se necesitan dos rutas de producción para hacer los refactors.

La primera entrega de código es **aislar la política de continuidad de la toma**. Su definición de cierre es concreta: la decisión se prueba sin escena, el banco Unity conserva el tramo y el motivo en los escenarios de pérdida, y Captura entrega el mismo tipo de CSV a Comparación.
