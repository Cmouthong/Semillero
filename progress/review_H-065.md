# H-065 · Revisión independiente

## Revisión final · 2026-12-17

**Veredicto final: aprobado para el cierre local.** La corrección resuelve ambos hallazgos y el banco aislado final cubre los criterios de H-065. La aprobación corresponde a las huellas de esta sección. La revisión inicial se conserva abajo.

- **Intervalos y fase.** El Inspector admite hasta tres decimales y la tarjeta usa la misma precisión en una línea dedicada, sin notación científica. Reproduje en .NET el formato exacto de `89.999°–90.001°` y `0.001°–179.999°`, y el rechazo de una cuarta cifra decimal. El banco verifica la malla y el ajuste de ambos extremos en los dos intervalos estrechos de la fixture, primero en Ida y después en la segunda página. F9 abre sin fase; el teclado selecciona y cambia la fase manualmente. La guía de usuario ahora indica la condición de perfil con objetivos antes de mencionar F9.
- **Convención y cobertura.** El arco y la lectura conservan el cálculo y el redondeo del overlay. La consulta de cobertura exige orientación válida y vigente por hueso vinculado después de actualizar la pose. El banco simula la pérdida de un segmento y luego de ambos; la tarjeta conserva el objetivo sin atribuir una medida a la pose retenida. En los PNG de 640×480 vi el intervalo `89.999°–90.001°` completo y las etiquetas 3D del hombro y codo separadas; vi también **Cobertura parcial** y **Sin señal** con `99°–111°`, sin valor ni trazos. El resumen de sensores usa una ventana mayor y puede actualizarse después de la guía, como explica la arquitectura.
- **Navegación y compatibilidad.** Los tres recorridos verificaron foco visible, F9, Tab y Mayús+Tab, Enter, paginación y la vuelta a Montaje, a un perfil anterior sin objetivos y al modo manual. El Inspector importa con el proyecto y muestra el diagnóstico de la validación compartida; el banco ejercita el rechazo y la degradación con un asset sintético duplicado. No hay cambios de escenas ni objetivos en perfiles de producción. La guía permanece configurable, sin evaluación de técnica o seguridad. H-047 y la ejecución física de H-050 siguen pendientes.
- **Compatibilidad CSV.** Cotejé los seis archivos nominales de `H065-CSV/`, con y sin guía por tamaño: la misma cabecera de 24 columnas en todos, seis filas de 24 celdas numéricas finitas por archivo, condición `SinCargaExterna` conservada. El diff solo agrega una consulta al grabador; no altera fórmulas, escritura, formato ni analizador.

### Evidencia final cotejada

Banco del líder: `%LOCALAPPDATA%\Temp\opencode\H065-93d0a1f9\`, Unity `6000.5.8f1`. `importar.log:224` registra la compilación de scripts y `:9627` la salida correcta de la importación. No encontré errores C# ni excepciones de ejecución en los cuatro logs. Las marcas `[H-065] PASS Guia angular` están en `guia-angular-640x480.log:1852`, `guia-angular-1536x864.log:1752` y `guia-angular-3840x1080.log:1753`. Comprobé las dimensiones efectivas de los 18 PNG y que se retiró la copia del proyecto y no quedó un proceso Unity de esa ejecución.

Repetí `.\preparar_desarrollo.ps1 -DryRun`, `.\init.ps1 -RequireUnity` (cinco pruebas PowerShell y preflight verdes) y `dotnet run --project tests/ContinuidadToma.csproj --artifacts-path <temporal>` (`[H-065] PASS validacion de guia angular` y suite completa verde, temporal eliminado). No abrí el Editor. Volví a leer el delta completo de H-065; índice vacío y chequeo de espacios limpio en el alcance. El líder conserva la actualización de `current`, backlog e historial; los jobs `harness` y `analizador` de la revisión publicada siguen siendo condición de fusión.

### Huellas finales (SHA-256)

Recalculadas en el árbol revisado y sobre los logs conservados. La atribución del banco a estas fuentes se cotejó con el informe, la copia de los scripts en el lanzador, las comprobaciones propias del recorrido final y las fechas de escritura de las fuentes anteriores a la importación (`18:41:22`). La copia ya estaba retirada y no quedó un manifiesto de sus fuentes para compararla byte a byte.

```text
8e167e40b7cb013685894f51f2f0a8b4571441bbaeaa67eb582e7205846a5912  Tesis Unity/Assets/Scripts/ControladorHuesosMoCap.cs
b9c7e852524756dffff7b2de94e28fb043abc148e707f0cbb7aa185db974dcec  Tesis Unity/Assets/Scripts/GrabadorDatosCSV.cs
079b2dfd06cfdb6b4806df5942f64c662262e3c8392dd20e9d46e263a8766fb1  Tesis Unity/Assets/Scripts/PerfilEjercicio.cs
b64c6ebad5ca9fc2771ae292a1268d28bde40943074aacba65b2237d5dcd6076  Tesis Unity/Assets/Scripts/ReglasPerfilEjercicio.cs
ad58b50deb84b7843f9165bc40485251e737c6550c41aaf3a947eef6d6e1e38a  Tesis Unity/Assets/Scripts/SuperposicionAngulosArticulares.cs
5a1ae101136e915a3f4b3c9864868a2e09af29b0de48c350c033abbe2e7755da  Tesis Unity/Assets/Scripts/VistaCapturaMoCap.cs
ad4ef589d927a90f0164a650d4c777240821846b0a7410fefee15027e6d94f1e  Tesis Unity/Assets/Editor/InspectorPerfilEjercicio.cs
6d99ffed960121c110632f238f8efdca3cb2676c962aed2b050f917f43c1e820  Tesis Unity/Assets/Editor/InspectorPerfilEjercicio.cs.meta
61d0f52b67789c5eee58accae29efc9baa57cf2625e2bf5f07726f1e406272fa  tests/VerificarLogicaPura.cs
e8ab2c2cb8f9c3b3ef7ad05baf409ffc266fa453112833dc9af663033500defd  tests/VerificarPerfilEjercicio.cs
ac3a4a93784b510260883954c886326b5b226e5ed8cf1b19c029b9b26716c2e5  tests/VerificarGuiaAngular.cs
8f1dfe4f158c8cdf85e2c1122480d6258b7b9da2ebed3394ede26a6f35d0f147  tests/run_perfil_ejercicio.ps1
4159dab062c8449a5b7fbec8418520da29a349283d5dfa130e04e459a4508b53  H065-93d0a1f9/importar.log
cd982ff4ffec5963ebb55230ad26cf7f71d664f6fc2cf27f4933be237536a242  H065-93d0a1f9/guia-angular-640x480.log
8ac6d1ca56333d1615b71d5c963af88acacdabe7af8ef36adb85c83d2d8f0c80  H065-93d0a1f9/guia-angular-1536x864.log
447411c2616ef0e7686eeafd8f7459e36d3efbd20320f6e94b05ef3c2b47ce6d  H065-93d0a1f9/guia-angular-3840x1080.log
```

## Revisión inicial

**Veredicto: rechazado.** El rango que muestra la tarjeta puede diferir del que el Inspector acepta y guarda. Falta además la evidencia gráfica obligatoria para cerrar H-065. Mantener `in_progress`; corregir la presentación y repetir la revisión y el banco sobre las huellas finales.

Revisión manual (R2) de `feat/H-065-guia-angular` contra `38d18b60d3c9386e1e0ab888d95591626cf9eb67`. Contrasté el backlog, el encargo en `current`, el informe de implementación, los cambios preparados y sin preparar y los archivos nuevos de H-065. El índice estaba vacío. Los ajustes locales de URP y Quality, `BorradorSesion`, `.agents/skills/` y `skills-lock.json` quedan fuera de esta entrega. `git diff --check` dio limpio en las rutas revisadas de H-065; el chequeo global señaló espacios finales en el asset local de URP, que preservé. Los cambios de wiki que aparecieron durante la revisión enlazan la guía y mantienen los límites de H-047 y H-050.

## Hallazgos

- **Medio — La tarjeta puede cambiar los límites de un objetivo válido.** [`VistaCapturaMoCap.cs:539`](../Tesis%20Unity/Assets/Scripts/VistaCapturaMoCap.cs#L539) formatea ambos límites con `G4`; [`ReglasPerfilEjercicio.cs:85`](../Tesis%20Unity/Assets/Scripts/ReglasPerfilEjercicio.cs#L85) admite cualquier `float` finito en el dominio, sin esa restricción de precisión. Reproducción sin Editor con PowerShell: `'{0:G4}–{1:G4}' -f [single]89.999,[single]90.001` devuelve `90–90`. Una fila válida de codo en Ida muestra un único valor donde el autor configuró un intervalo. Los límites aceptados también pueden mostrarse en notación científica, en un rótulo de ancho fijo con elipsis. Alinear la precisión que admite el Inspector con la que puede comunicar la tarjeta, y verificar un intervalo fraccionario que no pierda ningún extremo en 640×480. El entero de **Lectura** sí corresponde al redondeo de la superposición existente.
- **Bajo — F9 está documentado de forma ambigua para perfiles vacíos.** [Perfiles de ejercicio](../Tesis%20Unity/Documentacion/Perfiles%20de%20ejercicio.md#consultar-una-guía-angular) indica que F9 alterna la superposición en Captura antes de mencionar la condición. En la escena actual, sin objetivos no se agrega el componente ni el control, como espera el banco. Conviene anteponer «si el perfil tiene objetivos» al atajo.

## Criterios y checkpoints

| Criterio | Evidencia y límite |
|---|---|
| Rangos por articulación y fase, compatibilidad | .NET reprodujo listas nulas y vacías, límites inclusivos, rangos de ancho cero, lados y fases distintos, duplicados y valores inválidos con diagnóstico por perfil y fila. En la vista, un perfil vacío, manual o inválido no instala la guía. La selección empieza vacía y solo cambia con el botón de fase; una lectura o el movimiento no la infieren. Falta probar en el Editor la deserialización de perfiles anteriores y el retorno a ellos. |
| Convención angular, cobertura y CSV | El arco y el entero de la tarjeta proceden de la misma geometría y el mismo `Vector3.Angle` del overlay anterior. Los intervalos se muestran junto al valor en esa escala sin clasificar el movimiento ni introducir otra fórmula; su formato tiene el defecto descrito arriba. La guía comprueba por hueso el vínculo, la validez de la orientación y la vigencia del dato del grabador (puerto abierto y edad menor de 250 ms); el `LateUpdate` del overlay corre después del controlador de pose. Sin ambos segmentos se ocultan arcos y lectura, se mantiene el objetivo y se distingue uno vigente de ninguno. El cambio en el grabador añade una consulta; no toca el plan, el cálculo ni la escritura de CSV. Falta evidencia simulada de la transición y el cotejo de los seis CSV. |
| Validación en Inspector y límites | El Inspector presenta el error de la misma validación reproducida en .NET. Una guía inválida no invalida el resto del perfil. La tarjeta dice «No evalúa la técnica ni la seguridad», usa colores neutros y no añade rangos normativos a producción. La documentación conserva como pendientes H-047 y el ensayo físico de H-050. Falta confirmar en el Editor la presentación y el diagnóstico del Inspector. |
| Foco y navegación | La ruta de Tab omite controles ocultos mediante `FocoCapturaMoCap`; al ocultar Montaje o Guía, se restaura el foco a F9 si estaba en la tarjeta que desaparece. El banco cubre F9, Tab, Mayús+Tab, Enter, paginación y el retorno al modo manual. Su ejecución gráfica debe acreditar foco, legibilidad, encuadre y transiciones en los tres tamaños. |

- Ejecuté `.\init.ps1`, `.\preparar_desarrollo.ps1 -DryRun` y `.\init.ps1 -RequireUnity` al principio y al cierre: cinco pruebas PowerShell verdes, avatar preparado y preflight verde. No abrí el Editor. Los avisos de hardware no bloquean esta revisión.
- SDK .NET `11.0.100`: `dotnet run --project tests/ContinuidadToma.csproj --artifacts-path <temporal>` devolvió 0, con `[H-065] PASS validacion de guia angular` y suite de continuidad/contrato verde. Se eliminó el temporal propio. El parser de PowerShell 5.1 aceptó `tests/run_perfil_ejercicio.ps1`.
- El checkpoint de Unity exige importación, compilación y recorrido real del banco; el preflight no lo acredita. Antes de cerrar, el líder debe conservar `importar.log`, tres `[H-065] PASS Guia angular` (640×480, 1536×864 y 3840×1080), capturas y los pares de CSV nominales del banco aislado, todos vinculados a las mismas huellas que la revisión final. CI `harness` y `analizador` sobre la última revisión siguen siendo condición de fusión; no corresponde ensayo físico ni un nuevo distribuible para este alcance.

## Huellas de la revisión (SHA-256)

```text
8e167e40b7cb013685894f51f2f0a8b4571441bbaeaa67eb582e7205846a5912  Tesis Unity/Assets/Scripts/ControladorHuesosMoCap.cs
b9c7e852524756dffff7b2de94e28fb043abc148e707f0cbb7aa185db974dcec  Tesis Unity/Assets/Scripts/GrabadorDatosCSV.cs
b7f0702d3889060f71fa2f7cb0947faf6363173a05bf549459c63a95e0927464  Tesis Unity/Assets/Scripts/PerfilEjercicio.cs
4ff11c9201fdf3158d83869e33ed1b57a907e1554bccae2e3dc75a9743b00ebc  Tesis Unity/Assets/Scripts/ReglasPerfilEjercicio.cs
e6a01d2bdc274b7cdf9a3ef38dc8514a8c13c3de0025b9506a9a1dd99d9f4970  Tesis Unity/Assets/Scripts/SuperposicionAngulosArticulares.cs
de76851748a023344bee69e1ad02bb8720ef97b8d14653bbb3266e81ba110bde  Tesis Unity/Assets/Scripts/VistaCapturaMoCap.cs
ad4ef589d927a90f0164a650d4c777240821846b0a7410fefee15027e6d94f1e  Tesis Unity/Assets/Editor/InspectorPerfilEjercicio.cs
6d99ffed960121c110632f238f8efdca3cb2676c962aed2b050f917f43c1e820  Tesis Unity/Assets/Editor/InspectorPerfilEjercicio.cs.meta
4ec121bd1bc9222afedf55fa864c58ba7b06ccb3dbb3f324105c49527dc6402c  tests/VerificarLogicaPura.cs
e8ab2c2cb8f9c3b3ef7ad05baf409ffc266fa453112833dc9af663033500defd  tests/VerificarPerfilEjercicio.cs
b0e4574dabc7a2237b24c1bb825f8f1450da89fd30e2809105ccc5d06265a505  tests/VerificarGuiaAngular.cs
8f1dfe4f158c8cdf85e2c1122480d6258b7b9da2ebed3394ede26a6f35d0f147  tests/run_perfil_ejercicio.ps1
```
