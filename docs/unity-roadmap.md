# Roadmap Unity

## Estado de la entrega

`Tesis Unity/` es la fuente de trabajo. Se conservaron los siete scripts C# entregados en `Assets/Scripts` y se añadieron doce desde `Scripts_Unity`, con sus GUID originales. `ControladorHuesosMoCap`, `Conexion` y `MadgwickAHRS` ya están recuperados y el proyecto compila en Unity 6000.5.8f1.

Se reconstruyeron `Packages/manifest.json` a partir de `packages-lock.json`, `ProjectVersion.txt` a partir del log original y `EditorBuildSettings.asset` a partir del orden del último build y de los GUID registrados. Se restauraron también referencias de escenas y prefabs a partir de `Library/SourceAssetDB` y recursos de TextMesh Pro con los mismos GUID.

El editor registrado es **6000.5.8f1 (5cb7df797b7d)** y está instalado en este PC. Unity en modo batch requiere una licencia activa.

`EscenaComparacion` usa `GraficoSimilitudMoCap` (uGUI y TextMesh Pro) para mostrar los porcentajes que devuelve `comparar_sesiones.py`. Solo se dibujan las articulaciones con datos y cada barra usa una escala de 0 a 100 %. El botón **Iniciar** y el reporte desplazable de la escena usan controles nativos. La copia parcial de EasyChart quedó archivada en `C:\Semillero-local\EasyChart-parcial`.

El botón **Guardar (aplicar cambios)** de `EscenaCapturaMoCap` conserva su enlace a `GuardarCambiosEIniciar`. Se reconstruyó `Assets/Prefabs/HumanM_Model.prefab` con el FBX humanoide original y se verificaron la malla, los huesos, la cámara, el grabador y el botón. Se regeneraron `Assets/Settings/PC_RPAsset.asset` y `PC_Renderer.asset` con los valores base de URP y sus GUID originales. En Unity se probó el movimiento de cinco segmentos por COM3 y el flujo de captura de dos CSV y comparación con reporte y cuatro barras. Falta repetir la prueba con el sensor de cadera activo y validar el ejecutable de Windows.

## Qué entra en Git

- `Tesis Unity/Assets`, `Packages` y `ProjectSettings`: código, configuración, escenas y `.meta` originales. También se conservan las fuentes Python y la documentación técnica de la aplicación.
- Quedan fuera los archivos generados (`Library`, `Logs`, `UserSettings`, proyectos de IDE y builds), el ejecutable instalado, archivos comprimidos de entrega y grabaciones. Para probar Comparación desde un clon, prepara el analizador con `codigos python/compilar_analizador.py` o coloca una copia autorizada de `comparar_sesiones.exe` en `codigos python/` antes de empaquetar. El postprocesador copia el auxiliar junto al ejecutable.
- Kevin Iglesias Human Animations y RayznGames se conservan localmente en `Assets`. En otro equipo, descarga [Human Basic Motions FREE](https://assetstore.unity.com/packages/3d/animations/human-basic-motions-free-154271) y conserva `Assets/Kevin Iglesias/Human Animations/Models/HumanM_Model.fbx` con su `.meta` (GUID `2faa610713d3b3c439473daa55e8c60a`). El prefab de Tesis MoCap se versiona; el FBX y los demás assets de terceros quedan fuera de Git.
- `C:\Semillero-local` conserva el ZIP recibido, las instantáneas, la copia del build, los archivos generados originales y los registros. Ver [verificación desde una copia limpia](verification.md#unity).

## H-005 — Calibración de montaje persistente por slot

Objetivo: eliminar los dropdowns de ejes y aceptar cualquier rotación de montaje.

**Estado:** `ControladorHuesosMoCap.cs` ya guarda `sensorRotCalibracion` al calibrar la T-pose y calcula una rotación relativa. H-005 sigue bloqueada hasta validar el proyecto recuperado. El trabajo pendiente es:

1. persistir la referencia/el offset **por slot** (hoy se recalcula al arrancar o con `C`),
2. hacer que **sustituya** a `mapX/mapY/mapZ` en vez de convivir con ellos,
3. verificar el resultado con sensores rotados.

Diseño original (sirve igual, con la salvedad anterior):

1. Agregar a `SensorSlot` un `Quaternion offset` o cuatro floats `offsetX/Y/Z/W`.
2. En `ControladorHuesosMoCap`:
   - En T-pose, guardar `q_sensor_ref` y `q_hueso_ref` por slot.
   - Calcular `q_offset` de modo que el sensor y el hueso coincidan en la pose neutral.
   - En runtime aplicar `q_hueso = q_sensor * inverse(q_sensor_ref) * q_hueso_ref` (ajustar según la convención de la app).
3. Eliminar o dejar como override los `mapX/mapY/mapZ`.
4. Guardar los offsets en el `SensorConfig` o en PlayerPrefs.
5. Test: sensor rotado 30 grados en un banco; el avatar debe moverse igual que con el sensor alineado.

Criterio de aceptación:

- No hace falta configurar ejes a mano.
- El offset sobrevive a reinicios.
- Funciona con los 6 sensores intercambiados.

## H-006 — Selector de perfil de ejercicio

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

## H-007 — Integración hardware

- 6 nodos detectados.
- Cada MAC mapeada a un slot.
- Avatar sin saltos ni sensores fuera de línea.
- `init.ps1` verde y `macs_esp01.ps1 -Modo Auditoria` sin `NO_TRANSMITE`.

## H-008 — Manuales

- Unificar 1 Mbps y formato CSV.
- Eliminar referencias a JSON/quaterniones de 16 bytes del firmware actual.
- Documentar el gestor de presets y el arnés.
