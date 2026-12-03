# Presets de ejes

## Qué resuelve

Los sensores son intercambiables. El mapa de ejes se guarda por **slot corporal** (`Cadera`, `Pecho`, `Brazo Derecho`, etc.), no por sensor. Un ejercicio elige 6 slots; los mapas se heredan del slot.

```
presets/presets_ejes.json
  body_parts: 13 slots con mapX/mapY/mapZ/calibrated/mount
  exercises:  cada ejercicio con exactamente 6 slots
```

## Identificación física de los sensores

Marca los módulos con estos números. El número pertenece a la MAC, aunque el sensor cambie de parte del cuerpo o se reinicie la app.

| Etiqueta | MAC |
|---|---|
| 1 | `5C:CF:7F:12:80:EF` |
| 2 | `5C:CF:7F:12:85:17` |
| 3 | `A4:CF:12:E8:A8:EA` |
| 4 | `CC:50:E3:3B:C4:81` |
| 5 | `CC:50:E3:6E:56:C8` |
| 6 | `D8:F1:5B:15:3D:F1` |

En **Captura**, escribe el número o la MAC en la fila de la parte del cuerpo y guarda. Si cambias un sensor de sitio, borra su asignación anterior o reemplázala antes de guardar: el mismo número no puede ocupar dos slots. Los mapas de ejes siguen siendo del slot corporal.

Si necesitas identificar un módulo sin moverlo, lee su MAC con `macs_esp01.bat` en modo **Flasher** y consulta la tabla. Para añadir otro sensor, registra su MAC con un número nuevo en el inventario de `Tesis Unity/Assets/Configuracion de sensores/ConfiguracionSensores.asset`. Conserva los números ya usados.

## Comandos

Menú para doble clic:

```
presets_ejes.bat
```

Aplicar un ejercicio directo:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\aplicar_preset_ejes.ps1 `
  -Ejercicio "Press banca plano"
```

Aplicar y abrir la app:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\aplicar_preset_ejes.ps1 `
  -Ejercicio "Sentadilla" -LanzarApp
```

Dry-run (no escribe):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\aplicar_preset_ejes.ps1 `
  -Ejercicio "Peso muerto" -DryRun
```

Capturar la calibración actual:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capturar_preset_ejes.ps1
```

Capturar solo algunos slots:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capturar_preset_ejes.ps1 `
  -Slots "Pecho,Cadera"
```

## Flujo de calibración (una vez por grupo)

1. Monta un sensor en el slot (ej. `Pecho`) con la orientación deseada.
2. Abre `Tesis.exe`, entra a **Captura de datos**.
3. En **Configuración de ejes**, ajusta `X`, `Y`, `Z` hasta que el avatar se mueva correctamente.
4. Pulsa **Guardar e Iniciar**.
5. Ejecuta `capturar_preset_ejes.ps1`.
6. Repite para `Cadera`, `Brazo`, `Antebrazo`, `Muslo` y `Pierna`.
7. Los ejercicios ya heredan esos mapas.

Grupos de calibración:

| Grupo | Slots |
|---|---|
| tronco | Cadera, Pecho |
| cabeza | Cabeza |
| brazo | Brazo Izquierdo, Brazo Derecho |
| antebrazo | Antebrazo Izquierdo, Antebrazo Derecho |
| mano | Mano Izquierda, Mano Derecha |
| muslo | Muslo Izquierdo, Muslo Derecho |
| pierna | Pierna Izquierda, Pierna Derecha |

Si izquierda y derecha se montan en espejo, valida ambos lados; puede requerir un signo distinto.

## Ejercicios incluidos

- Press banca plano
- Press banca inclinado
- Press militar
- Sentadilla
- Peso muerto
- Curl de biceps
- Extension de triceps
- Push-up
- Dip
- Pull-up
- Sentadilla calistenica

Cada uno usa 6 slots. Los mapas salen de `body_parts`; editar un ejercicio no cambia los mapas, solo la selección de slots.

## Limitaciones

- La app 5.1.2 solo acepta `x, -x, y, -y, z, -z`. No corrige rotaciones arbitrarias.
- Si el sensor queda girado 30 grados, remonta o espera el offset de cuaternión (`docs/unity-roadmap.md`).
- `calibrated=false` significa "mapa por defecto sin validar". El script avisa.
- No aplices presets con `Tesis` abierto: la app puede sobrescribir el registro al guardar.

## Registro

```
HKCU\Software\DefaultCompany\Tesis
MoCap_MapX_<Slot>
MoCap_MapY_<Slot>
MoCap_MapZ_<Slot>
```

El script crea la clave si no existe, pero la app debe haberse abierto al menos una vez para tener el resto de configuración.
