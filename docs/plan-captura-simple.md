# Plan de pruebas rápidas de SINCO

El objetivo es montar un módulo, asignarlo, centrar la postura y guardar una toma. El primer hito obligatorio es mover el brazo derecho con el nodo 2. No ampliar el banco hasta demostrarlo con una toma real.

H-077 quedó cerrada con una recuperación local, sin parche de producto. H-078 es la primera entrega de código. Cada PR siguiente parte de la rama principal tras integrar la anterior.

| Orden | Depende de | Archivos previstos en [Scripts](../Tesis%20Unity/Assets/Scripts), sin extensión `.cs`, y otras rutas |
|---|---|---|
| H-077 | Principal | `GrabadorDatosCSV`, `Conexion`, informe de auditoría en `progress/` |
| H-078 | H-077 | `ControladorHuesosMoCap`, `PilotoRumboCaptura`, `Conexion`, `docs/presets.md` |
| H-079 | H-078 | `SensorConfig`, `ControladorHuesosMoCap`, `ControladorSensibilidadUI`, `Controlador_paneles`, `CompositorMoCap.Captura`, `VistaCapturaMoCap`, `presets/presets_ejes.json` |
| H-080 | H-079 | `Conexion`, `GrabadorDatosCSV`, `ContinuidadToma`, `TomaCsv`, `VistaCapturaMoCap` |
| H-081 | H-080 | `SensorConfig`, `ControladorHuesosMoCap`, `ReglasPerfilEjercicio`, `presets/presets_ejes.json`, `docs/presets.md` |
| H-082 | H-081 | `CompositorMoCap.Captura`, `VistaCapturaMoCap`, `FilaConfiguracionSensor`, `FocoCapturaMoCap`, `PreferenciasMoCap`, `docs/app_flow.md` |

## Comprobaciones comunes

Cada PR puede añadir pruebas en [tests](../tests). Antes de editar, confirmar la dependencia y los archivos de su fila. Adjuntar los resultados unitarios, el registro de la prueba en vivo y la medición de rendimiento. Marcar cada casilla solo con evidencia. Si cambia la interacción, esperar la revisión del operador antes de integrar.

Usar una copia y preferencias de prueba [aisladas](verification.md#unity). No escribir en las preferencias del usuario ni aplicar presets al registro real. No editar ni flashear firmware. Identificar el receptor y usar un solo lector serie. Conservar las tomas y los registros fuera de los datos del usuario.

**Rendimiento.** Medir primero la rama principal y luego la PR en el mismo equipo y versión de Unity. Repetir la misma entrada serie con `tests/PuertoSerieSimulado.cs` y el mismo número de módulos. Registrar los tiempos de fotograma de Unity de tres recorridos de 60 s tras 10 s de calentamiento. Comparar la mediana de los tres percentiles 95 en ms. Fallar si supera en más del 10 % la base. Registrar revisiones, entrada y resultados. Si la base no compila, dejar la comparación pendiente, sin atribuirle un valor.

## H-077. Recuperar la compilación y localizar las rutas

- [ ] Distinguir el estado de `main` del borrador local en `feat/H-072-piloto-brazo`. Preservar los cambios locales antes de preparar una rama limpia. Si el fallo solo existe en el borrador, resolverlo allí y evitar cambios innecesarios en `main`.
- [ ] T00. Guardar aparte el borrador incompleto de `GrabadorDatosCSV.cs` y verificar la copia antes de editar. Resolver la discrepancia entre `TramaAceptada` de un argumento y `ContarTramaAceptada` de dos. Recuperar la compilación sin incorporar la grabación cruda a medias.
- [ ] T01. Trazar desde `Conexion` hasta el avatar y el CSV las rutas de perfil, modo manual y piloto. Anotar dónde se aplican mapa, centrado, sensibilidad y persistencia. Identificar qué ruta usa **Captura** al abrir.
- [ ] Unitarias. Verificar que una trama válida notifica una vez y una rechazada no notifica.
- [ ] En vivo. Abrir **Captura** desde el menú, grabar señal simulada y cerrar. Adjuntar el log sin errores de compilación, el CSV legible y el trazado de T01.
- [ ] Rendimiento. Aplicar la medición común con un módulo en **Captura**.

## H-078. Dejar una ruta de montaje fijo

- [x] Confirmar H-077 cerrada y los archivos de H-078.
- [x] T02. Aislar el [piloto H-072](plan-calibracion-funcional.md#piloto-y-decisión). Conservar el banco de investigación sin activar el piloto en la captura normal.
- [x] T03. Usar una sola ruta de montaje fijo desde la asignación hasta el avatar. El mismo segmento y la misma muestra deben producir la misma orientación desde perfil y modo manual.
- [x] T04. Contrastar la [guía física](presets.md) con la placa. Verificar las caras A y B por los componentes hacia fuera y la correa contra el cuerpo. Localizar C por los pines de la IMU y D por el ESP. Orientar E con la antena arriba y F con la bornera abajo.
- [x] Unitarias. Repetir una secuencia por ambas entradas con preferencias nuevas y con una referencia de montaje antigua. Verificar que la referencia sigue guardada y que no sustituye el mapa fijo.
- [x] En vivo. Montar el nodo 2 según la guía y abrir **Captura**. Conservar localmente la foto del montaje y el registro de recepción sin solicitud de gesto del piloto.
- [x] Rendimiento. Medir la entrada de un módulo por la ruta normal.
- [x] Revisión del operador. Confirmar el montaje y la entrada directa a **Captura**.

Resultados: [implementación H-078](../progress/impl_H-078.md) y [revisión independiente](../progress/review_H-078.md).

## H-079. Guardar la primera toma del brazo derecho

- [x] Confirmar H-078 integrada y los archivos de H-079.
- [x] T05. Asignar solo el nodo 2, `5C:CF:7F:12:85:17`, a `Brazo Derecho`. Aplicar el mapa del segmento, no uno ligado a la MAC.
- [x] T06. Tomar como referencia la postura de pie, brazos abajo y palmas hacia los muslos. Mantener los segmentos ausentes en postura neutra relativa al padre. El antebrazo debe acompañar al brazo.
- [x] T07. Hacer equivalentes **Centrar postura** y la tecla `C`. Repetir el centrado sin modificar mapas ni asignaciones.
- [x] T08. Proporcionar sensibilidad predeterminada ajustable. Comprobar que cambiarla modifica la respuesta sin invertir el movimiento ni alterar el mapa.
- [x] T09. Con firmware normal, elevar el brazo al costado, elevarlo al frente y girarlo sobre su eje. Volver al reposo tras cada gesto y guardar la toma. No exigir postura en T, edición manual de ejes, IA ni calibración guiada.
- [x] Unitarias. Comprobar el mapa, la neutralidad local de los ausentes y la equivalencia de ambos controles de centrado.
- [x] En vivo. Reabrir el CSV real de T09. Contrastar el gesto y el avatar mediante observación registrada o vídeo autorizado. Anotar plano, sentido, amplitud aproximada, retorno y respuesta a pequeños temblores. Verificar que los segmentos sin nodo acompañan al padre.
- [x] Rendimiento. Medir un módulo durante centrado y grabación.
- [x] Revisión del operador. Validar la toma y los controles antes de ampliar el banco.

Resultados y límites de la toma, el centrado y las pruebas de sensibilidad: [implementación H-079](../progress/impl_H-079.md#toma-física-con-el-ajuste).

## H-080. Conservar la toma ante pérdidas de señal

- [x] Confirmar H-079 integrada con la toma real y los archivos previstos para H-080 ([PR #13](https://github.com/Cmouthong/Semillero/pull/13)).
- [x] T10. Iniciar, detener y reabrir grabaciones con 1, 3 y 6 módulos. No exigir seis emisores para guardar.
- [x] T11. Interrumpir un emisor y luego todos. Avisar qué señales faltan, conservar lo recibido y seguir grabando los módulos activos.
- [x] T12. Conservar los datos crudos independientemente de la pose y la sensibilidad. Elegir el formato durante esta entrega.
- [x] T13. Reconectar durante la toma. Identificar por módulo el inicio y fin de cada hueco sin presentar valores retenidos como muestras nuevas. Mantener el [contrato CSV para DTW](../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md) y excluir los huecos de la puntuación.
- [x] Unitarias. Inyectar cortes conocidos y distinguirlos de una pausa del proceso. Cotejar muestras crudas y huecos con la entrada. Comprobar lectura de CSV anteriores y nuevos, fallo de escritura y reintento sin sobrescritura.
- [x] En vivo. Ejecutar T10 en banco. Probar el corte parcial con tres y seis módulos, y el total y la reconexión con las tres configuraciones. Adjuntar avisos, tomas y cronología de cortes. Abrir una toma compatible en **Comparación** y obtener el resultado DTW.
- [x] Rendimiento. Medir la grabación con seis módulos, corte y reconexión.
- [x] Revisión del operador. Confirmar que distingue una pérdida parcial de una total y reconoce la recuperación.

Evidencia y límites: [implementación H-080](../progress/impl_H-080.md).

## H-081. Extender el montaje a los 13 segmentos

En cada etapa, guardar una toma y contrastarla con observación registrada o vídeo autorizado antes de avanzar. Comprobar lado, sentido, retorno y movimiento relativo al padre. Solo marcar un mapa como validado tras comprobarlo físicamente.

- [ ] Confirmar H-080 integrada y los archivos de H-081.
- [ ] T14. Probar ambos brazos por separado y juntos sin invertir los lados.
- [ ] T15. Añadir antebrazos y manos. Distinguir el movimiento propio del heredado.
- [ ] T16. Probar cadera, pecho y cabeza. Distinguir el giro del tronco del giro de cabeza.
- [ ] T17. Probar ambos muslos y ambas piernas. Confirmar la flexión de cada rodilla sin activar el lado opuesto.
- [ ] T18. Completar la matriz de 13 posiciones en tandas de hasta seis nodos. Intercambiar dos módulos y repetir el gesto. El mapa debe permanecer en el segmento.
- [ ] Unitarias. Recorrer las 13 posiciones, rechazar MAC duplicadas y comprobar los mapas tras el intercambio.
- [ ] En vivo. Adjuntar la matriz de segmento, nodo, gesto, observación y toma. Reabrir una sesión de seis nodos simultáneos antes y después del intercambio.
- [ ] Rendimiento. Medir seis segmentos activos durante el movimiento combinado.
- [ ] Revisión del operador. Validar la colocación y el intercambio en el banco.

## H-082. Permitir una prueba autónoma

- [ ] Confirmar H-081 integrada y los archivos de H-082.
- [ ] T19. Simplificar **Captura** para asignar, guardar, centrar y grabar. Reutilizar la persistencia existente. Al reabrir, conservar las asignaciones sin mezclar perfiles y modo manual.
- [ ] T20. Reservar **Ajustar ejes** y la sensibilidad para opciones avanzadas. Completar una toma sin abrirlas.
- [ ] T21. Mostrar una guía visual de colocación, postura inicial y estado de señal coherente con T04.
- [ ] T22. Pedir a un compañero que monte el nodo 2, reproduzca T09 y encuentre la toma sin instrucciones verbales.
- [ ] Unitarias. Verificar la restauración de preferencias aisladas, el foco de teclado y los controles visibles en cada paso.
- [ ] En vivo. Registrar el tiempo hasta grabar, intentos, errores y peticiones de ayuda de T22. Adjuntar la toma y comprobar que el compañero puede repetirla sin asistencia tras reabrir. Verificar teclado y ratón a 640 × 480, 1536 × 864 y 3840 × 1080.
- [ ] Rendimiento. Medir el recorrido de un módulo con la guía y los controles visibles.
- [ ] Revisión del operador. Revisar el recorrido autónomo antes de integrar.
