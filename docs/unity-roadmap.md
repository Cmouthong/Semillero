# Roadmap Unity

## Estado de la entrega

`Tesis Unity/` es la fuente de trabajo. Se conservaron los siete scripts C# entregados en `Assets/Scripts` y se añadieron doce desde `Scripts_Unity`, con sus GUID originales. `ControladorHuesosMoCap`, `Conexion` y `MadgwickAHRS` ya están recuperados. El código recibido y el build 5.1.2 son referencias de versiones distintas; la combinación aún no se ha compilado.

Faltan `Packages/manifest.json`, `ProjectSettings/ProjectVersion.txt` y `ProjectSettings/EditorBuildSettings.asset`, además de assets y `.meta` referenciados por las escenas y prefabs. El archivo de proyecto generado daba **6000.5.8f1**; en este PC está **6000.5.9f1**. Recupera los originales antes de abrir la copia de trabajo por primera vez, especialmente los `.meta`, porque los GUID enlazan las escenas con los assets. `.\init.ps1 -RequireUnity` lista los problemas verificables. El ZIP `…-002.zip` archivado no contiene los tres archivos de configuración citados.

## Qué entra en Git

- `Tesis Unity/Assets`, `Packages` y `ProjectSettings`: código, configuración, escenas y `.meta` originales. También se conservan las fuentes Python y la documentación técnica de la aplicación.
- Quedan fuera los archivos generados (`Library`, `Logs`, `UserSettings`, proyectos de IDE y builds), el ejecutable instalado, archivos comprimidos de entrega y grabaciones. Para probar la comparación desde un clon, usa una captura de prueba o un CSV de referencia autorizado; para exportar video, prepara el auxiliar Python antes de empaquetar el build.
- EasyChart, Kevin Iglesias Human Animations y RayznGames se conservan localmente en `Assets`; recupera los paquetes autorizados con sus `.meta` originales en esas mismas rutas al preparar otro equipo. No se incluyen en Git.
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
