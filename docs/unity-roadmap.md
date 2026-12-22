# Roadmap Unity

## Próxima implementación: captura simple con montaje estándar

El [plan de captura simple](plan-captura-simple.md) organiza H-077 a H-082 en el [backlog](../feature_list.json). Primero se recupera la compilación del espacio de trabajo. El primer hito físico es una grabación del brazo derecho con el brazo inicialmente relajado, sin editar ejes. La ampliación al resto del cuerpo depende de esa prueba.

El [plan CAFA](plan-calibracion-funcional.md) queda como investigación futura. La prueba de H-072 se detuvo antes de validar el gesto frontal. La captura simple puede avanzar de forma independiente.

El arranque y la arquitectura vigentes están en la [guía técnica de SINCO](architecture.md). Esta página conserva el inventario de recuperación, el procedimiento detallado de montaje y las notas de planificación anteriores.

## Historial de recuperación

`Tesis Unity/` es la fuente de trabajo. Se conservaron los siete scripts C# entregados en `Assets/Scripts` y se añadieron doce desde `Scripts_Unity`, con sus GUID originales. `ControladorHuesosMoCap`, `Conexion` y `MadgwickAHRS` ya están recuperados y el proyecto compila en Unity 6000.5.8f1.

Se reconstruyeron `Packages/manifest.json` a partir de `packages-lock.json`, `ProjectVersion.txt` a partir del log original y `EditorBuildSettings.asset` a partir del orden del último build y de los GUID registrados. Se restauraron también referencias de escenas y prefabs a partir de `Library/SourceAssetDB` y recursos de TextMesh Pro con los mismos GUID.

El editor registrado es **6000.5.8f1 (5cb7df797b7d)** y está instalado en este PC. Unity en modo batch requiere una licencia activa.

`EscenaComparacion` usa `GraficoSimilitudMoCap` (uGUI y TextMesh Pro) para mostrar los porcentajes que devuelve `comparar_sesiones.py`. Solo se dibujan las articulaciones con datos y cada barra usa una escala de 0 a 100 %. El botón **Iniciar** y el reporte desplazable de la escena usan controles nativos. La copia parcial de EasyChart quedó archivada en `C:\Semillero-local\EasyChart-parcial`.

El botón **Guardar (aplicar cambios)** de `EscenaCapturaMoCap` conserva su enlace a `GuardarCambiosEIniciar`. Se reconstruyó `Assets/Prefabs/HumanM_Model.prefab` con el FBX humanoide original y se verificaron la malla, los huesos, la cámara, el grabador y el botón. Se regeneraron `Assets/Settings/PC_RPAsset.asset` y `PC_Renderer.asset` con los valores base de URP y sus GUID originales. En Unity se probó el movimiento de cinco segmentos por COM3 y el flujo de captura de dos CSV y comparación con reporte y cuatro barras. Falta repetir la prueba con el sensor de cadera activo y validar el ejecutable de Windows.

## Qué entra en Git

- `Tesis Unity/Assets`, `Packages` y `ProjectSettings`: código, configuración, escenas y `.meta` originales. También se conservan las fuentes Python y la documentación técnica de la aplicación.
- Quedan fuera los archivos generados (`Library`, `Logs`, `UserSettings`, proyectos de IDE y builds), el ejecutable instalado, archivos comprimidos de entrega y grabaciones. Para probar Comparación desde un clon, instala las dependencias de Python o genera `analizador_mocap_dtw.exe` con `codigos python/compilar_analizador.py`. El postprocesador copia el auxiliar actual, si está presente, junto al ejecutable. Consulta la [guía de traslado](traslado-unity.md).
- Kevin Iglesias Human Animations y RayznGames se conservan localmente en `Assets`. En otro equipo, descarga [Human Basic Motions FREE](https://assetstore.unity.com/packages/3d/animations/human-basic-motions-free-154271) y conserva `Assets/Kevin Iglesias/Human Animations/Models/HumanM_Model.fbx` con su `.meta` (GUID `2faa610713d3b3c439473daa55e8c60a`). El prefab de Tesis MoCap se versiona; el FBX y los demás assets de terceros quedan fuera de Git.
- `C:\Semillero-local` conserva el ZIP recibido, las instantáneas, la copia del build, los archivos generados originales y los registros. Ver [verificación desde una copia limpia](verification.md#unity).

## H-005 — Calibración de montaje persistente por slot

En el proyecto Unity, pulsa **C** en Captura con los sensores activos y quietos en T-pose. Se guardan en PlayerPrefs las orientaciones de referencia del sensor y del hueso bajo `MoCap_MontajeV1_<Slot>_<Hueso>_<MAC>`. Calibra de nuevo si cambias la orientación de montaje o usas otra MAC en ese slot. Volver a una combinación ya calibrada recupera su propia referencia; cambiar la MAC no borra la anterior. La calibración automática, los sensores fuera de línea y las tramas antiguas que ya traen cuaternión no escriben estas claves.

**C** comprueba cada slot con una ventana móvil de 0,65–0,80 s de tramas crudas, sin huecos mayores de 150 ms y con la última muestra dentro de esos mismos 150 ms. Exige que la magnitud de la **media vectorial** del giroscopio sea ≤0,35 °/s, su RMS ≤1,25 °/s y ningún pico supere 3 °/s. La media detecta giros coherentes aunque sean lentos; el RMS evita que la agitación se cancele. Se mantiene la exigencia de aceleración cercana a 1 g (±8 %), dirección estable y concordancia con la gravedad estimada. Consulta `[MOCAP T-pose]` en el log para ver qué slots guardaron o por qué se rechazaron. Un rechazo conserva la referencia y la animación actual del slot. La ventana no prueba la postura ni distingue un giro por debajo de su umbral de un sesgo residual, o toda aceleración sostenida de la gravedad. **R** recarga la configuración. Si el slot, hueso, MAC y sesión no cambian, mantiene el neutro temporal legacy y no rearma la autocalibración.

Para los slots calibrados, Captura calcula la orientación candidata como `q_sensor_actual * inverse(q_sensor_ref) * q_hueso_ref` en el marco del avatar, antes de aplicar las restricciones anatómicas, la estabilización opcional y el suavizado. El cuaternión del sensor usa una conversión fija de los ejes de Madgwick a los de Unity, independiente de los dropdowns. Los dropdowns siguen disponibles para slots sin referencia, tramas antiguas y consumidores del cuaternión legacy. El protocolo, las lecturas crudas y el formato de grabación no cambian. Este cambio requiere un nuevo build para llegar al ejecutable instalado.

### Arranque y rumbo

Madgwick 6-DoF observa la gravedad y puede integrar giros relativos, pero **una T-pose inmóvil no determina el rumbo**. En la rama de montaje, el yaw lento necesita conservar el giro medido: no se emplean la zona muerta, el aprendizaje de sesgo en Unity, el retorno de yaw a cero ni la congelación visual de reposo de la rama legacy. Se usa el sesgo ya corregido en el emisor. Cualquier sesgo residual puede aparecer como deriva y el ruido puede verse en reposo; la gravedad no permite separar ambos de un giro vertical lento. El magnetómetro se sigue recibiendo como telemetría. El offset corrige la relación rígida sensor–hueso cuando el marco horizontal del filtro coincide con el marco de captura; no alinea por sí solo marcos con rumbos de origen distintos.

1. Para una prueba reproducible con **30° de inclinación sin giro inicial de rumbo**, marca los ejes horizontales del banco y la pose neutra del segmento. Inicia la recepción con el segmento estable en esa pose, sin mover el sensor durante el arranque. En Captura, pulsa **C** cuando las lecturas estén estables.
2. Prueba giros conocidos alrededor de dos ejes horizontales del banco (por ejemplo, X y Z). Vuelve a la pose neutra entre giros. Usa **Cadera** para una prueba de ejes sin las restricciones de codo y rodilla.
3. Reinicia Captura o reconecta y repite exactamente el arranque en la pose marcada, antes de la primera trama. Repite los dos giros **sin pulsar C**. Un cambio en la inclinación inicial cambia el marco de arranque; esperar quieto después de haber empezado en otra pose no recupera el marco anterior.
4. Si el montaje incluye un rumbo inicial desconocido, necesitas un segundo dato físico además de la gravedad. Una forma de darlo es iniciar cada sesión con el sensor quieto en una plantilla orientada respecto al banco/cuerpo (ejes de Madgwick convertidos a X derecha, Y arriba, Z frente), luego colocarlo en el montaje manteniendo el flujo y hacer la T-pose. Si reinicias el filtro, repite el arranque en esa plantilla y vuelve a colocar el sensor con el mismo montaje. Sin ese arranque referenciado, una calibración estática no garantiza que un giro real alrededor de X se represente alrededor de X. La plantilla y la deriva durante esa maniobra requieren verificación física.

El banco programático de [H-005](../progress/impl_H-005.md) verifica dos ejes y persistencia entre procesos de Editor. La validación con el sensor físico se coordina aparte.

## H-006 — Selector de perfil de ejercicio (diseño histórico)

Para la configuración vigente, consulta [Añadir un perfil](architecture.md#añadir-un-perfil).

Objetivo: elegir "Press banca plano", "Sentadilla", etc. y que la app cargue:

- slots activos,
- MACs,
- mapas/offsets,
- CSV de referencia,
- configuración de cámara/avatar.

Diseño:

1. Crear un `ScriptableObject` `PerfilEjercicio` con:
   - nombre,
   - lista de 6 `SlotConfig`,
   - referencia CSV,
   - parámetros de comparación.
2. Pantalla de selección en el menú principal.
3. Al seleccionar, aplicar a `SensorConfig` y guardar en PlayerPrefs.
4. El perfil no debe incluir datos personales.

Criterio de aceptación:

- Cambiar de ejercicio no requiere editar dropdowns.
- El perfil se puede duplicar y editar sin tocar código.
- La app recuerda el último perfil.

### Dirección del catálogo de entrenamiento

El equipo probará cuatro movimientos prioritarios: **press de banca, sentadilla, peso muerto y press de hombros de pie**. El press de banca plano y el inclinado son variantes del mismo movimiento. Ambas variantes y el press de hombros de pie pertenecen a **Empuje**; sentadilla y peso muerto conservan familias distintas. El catálogo debe permitir añadir variantes con pesas y perfiles de calistenia sin cambiar el flujo de Captura o Comparación. Cuando sea aplicable, **Sin carga externa** será una opción de sesión, sin duplicar el perfil ni requerir registrar kilogramos.

Los perfiles editables de H-006 son el punto de extensión. El modelo debe distinguir el ejercicio y su variante de la asignación de sensores y de la carga de la sesión. Dos variantes pueden compartir los slots y usar distintas referencias o articulaciones destacadas. Mantener la calibración asociada al vínculo físico `slot + hueso + MAC`: cambiar de variante o de carga no requiere recalibrar si el vínculo y el montaje siguen iguales.

Aplicar inversión de dependencias en los límites que ya cambian: Captura y Comparación consumen la configuración seleccionada; los componentes de Unity resuelven catálogo y preferencias (`Resources`, `PlayerPrefs`). Evitar condiciones por nombre de ejercicio en la recepción, el avatar o el comparador. H-009 separa estas responsabilidades y retira los controles, métricas y ejemplos heredados ajenos al entrenamiento de fuerza.

La incorporación de un perfil debería poder probarse añadiendo un asset sin editar las escenas ni los algoritmos. Validar primero los tres perfiles de empuje del equipo y después completar el catálogo con peso muerto; sentadilla ya existe. Los CSV sintéticos sirven para verificar el flujo. Las pruebas de movimiento del equipo requieren referencias representativas por variante.

## H-007 — Integración hardware

- 6 nodos detectados.
- Cada MAC mapeada a un slot.
- Avatar sin saltos ni sensores fuera de línea.
- `init.ps1` verde y `macs_esp01.ps1 -Modo Auditoria` sin `NO_TRANSMITE`.

## H-008 — Manuales

- Unificar 1 Mbps y formato CSV.
- Eliminar referencias a JSON/quaterniones de 16 bytes del firmware actual.
- Documentar el gestor de presets y el arnés.
