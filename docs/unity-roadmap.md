# Roadmap Unity

El workspace **no** tiene el proyecto Unity (`Assets/`, `ProjectSettings/`, `Packages/`). Tiene el build instalado y dos copias de scripts C# (`TesisMoCap\Tesis_Data\`, 17 archivos; `Scripts_Unity\`, 19 archivos), que divergen entre sí. Para cambiar la app de verdad hace falta el proyecto completo. Este documento deja el plan para cuando esté disponible.

## H-005 — Offset de cuaternión por sensor

Objetivo: eliminar los dropdowns de ejes y aceptar cualquier rotación de montaje.

**Estado real (2026-12-02):** parte de esto **ya está implementado** en el build 5.1.2. `ControladorHuesosMoCap.cs` ya tiene `sensorRotCalibracion` y `CalibrarTPose()`, y calcula `qRelLocal = Inverse(sensorRotCalibracion[bone]) * rawSensorRot`. Por lo tanto H-005 no es “agregar el offset”, sino:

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
