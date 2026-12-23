# Presets de ejes

## Qué resuelve

Los módulos son intercambiables. En Captura, el avatar toma el mapa fijo de cada **segmento corporal** (`Cadera`, `Pecho`, `Brazo Derecho`, etc.) del catálogo `ConfiguracionSensores`, en modo manual y con perfil. El número o la MAC solo identifican el módulo asignado. Los perfiles de Unity eligen seis segmentos y pueden personalizar los ejes de la telemetría.

Los scripts de presets conservan los ajustes de ejes manuales que usa la telemetría de SINCO y que utilizaba la versión 5.1.2:

```
presets/presets_ejes.json
  body_parts: 13 slots con mapX/mapY/mapZ/calibrated/mount
  exercises:  cada ejercicio con exactamente 6 slots
```

**Los dos catálogos tienen 13 segmentos, con dos pares distintos.** El [catálogo de Unity](../Tesis%20Unity/Assets/Configuracion%20de%20sensores/ConfiguracionSensores.asset) incluye `Pie Izquierdo` y `Pie Derecho` y no incluye manos. El [JSON de presets manuales](../presets/presets_ejes.json) incluye `Mano Izquierda` y `Mano Derecha` y no incluye pies. Son segmentos distintos, sin equivalencia entre catálogos. [H-081](plan-captura-simple.md#h-081-extender-el-montaje-a-los-13-segmentos) revisará la discrepancia. La fila de manos de la guía física corresponde al inventario histórico; queda pendiente una colocación para los pies.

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

En **Preparación**, escribe el número o la MAC en la fila del segmento y guarda. Si cambias un módulo de sitio, borra su asignación anterior o reemplázala antes de guardar: el mismo número no puede ocupar dos segmentos. El mapa fijo pertenece al segmento.

Si necesitas identificar un módulo sin moverlo, lee su MAC con `macs_esp01.bat` en modo **Flasher** y consulta la tabla. Para añadir otro sensor, registra su MAC con un número nuevo en el inventario de `Tesis Unity/Assets/Configuracion de sensores/ConfiguracionSensores.asset`. Conserva los números ya usados.

## Montaje físico estándar

**Antena arriba, bornera azul abajo, componentes hacia fuera.** La correa rodea el segmento. La placa queda plana y firme, sin apoyar los componentes contra la piel. Sujeta la batería para que su peso no gire la placa. Deja libres el interruptor, los cables y el botón RST.

Vista de frente de la placa verde con el módulo morado instalado, según las flechas impresas en el GY-ICM20948V2 y las [seis caras medidas en el nodo 2](../progress/impl_H-070.md#seis-caras-y-repetición-de-d):

```text
                E · antena (+Y)
              ┌─────────────────┐
 C (−X)       │ morado   ESP-01S│      D (+X)
 pines de IMU │          LED    │      lado del ESP
              │ azul     RST    │
              └─────────────────┘
             F · bornera azul (−Y)
        A (+Z) visible · B (−Z) contra la correa
```

Identifica cada borde por sus componentes, aunque mires la placa girada. En el banco H-070 se usaron dos vistas para marcar los bordes; los signos de la tabla corresponden a la cara que apuntaba al techo en cada toma.

| Marca | Cómo reconocerla en las fotos de referencia | Canal dominante en H-070 |
|---|---|---|
| A | Frente visible, con IMU morada, ESP y bornera. Mira hacia fuera. | +Z |
| B | Reverso de la placa, contra la correa. | −Z |
| C | Borde de los pines de la IMU morada. | −X |
| D | Borde del ESP-01S, opuesto a C. | +X |
| E | Borde de la antena del ESP. Va arriba. | +Y |
| F | Borde de la bornera azul. Va abajo. | −Y |

Coloca los módulos de pie, con los brazos relajados y las palmas hacia los muslos. Izquierda y derecha son las de quien lleva los sensores.

| Zona | Centro de la placa y dirección de la cara A | Borde E (antena) |
|---|---|---|
| Brazo derecho o izquierdo | Mitad de la cara externa entre hombro y codo, mirando al costado | Hacia el hombro |
| Antebrazo derecho o izquierdo | Cara externa, por encima de la muñeca, sin cubrir la articulación | Hacia el codo |
| Mano derecha o izquierda | Dorso, si la placa cabe sin limitar la muñeca ni los dedos | Hacia la muñeca |
| Muslo derecho o izquierdo | Mitad de la cara externa, mirando al costado | Hacia la cadera |
| Pierna derecha o izquierda | Cara externa de la pantorrilla, por encima del tobillo | Hacia la rodilla |
| Cadera | Centro del sacro, mirando hacia atrás | Hacia la cabeza |
| Pecho | Centro del esternón, mirando al frente | Hacia la cabeza |
| Cabeza | Centro de la frente, mirando al frente, solo con soporte protector | Hacia la coronilla |

**Primera prueba: brazo derecho, nodo 2.** Con el brazo caído, el módulo morado queda hacia atrás y el ESP hacia delante. En el brazo izquierdo quedan al revés. No gires la placa para que ambos lados parezcan iguales. Marca la correa junto a la antena. Toma una foto de referencia por zona.

En **Configuración manual**, asigna el número `2` (o `5C:CF:7F:12:85:17`) a **Brazo Derecho** y deja vacías las demás filas antes de guardar. Comprueba la señal en Captura y, en la postura de montaje, pulsa **Centrar postura** o **C** sin moverte. El centrado dura la sesión de orientación. Graba una elevación lateral, otra al frente y un giro sobre el eje del brazo, a una altura cómoda y regresando al reposo entre cada gesto. Observa plano, sentido, amplitud, retorno y si el antebrazo y la mano acompañan al brazo. Si se desplazó la placa, recolócala y vuelve a centrar.

Estas posiciones son el estándar propuesto para placas iguales a la fotografiada. El cotejo de etiquetas y canales identifica caras del nodo 2 en mesa. El mapa de **Brazo Derecho** corresponde a esa colocación (`+X` del sensor hacia delante, `+Y` arriba y `+Z` a la derecha) y está comprobado con tramas sintéticas; la validación anatómica corresponde a la toma física. El mapa de pose depende del segmento. El catálogo de presets manuales de telemetría conserva sus ejes.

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

## Flujo histórico de calibración por grupo (5.1.2)

En SINCO, **Ajustar ejes** guarda cambios para la telemetría. El mapa del avatar se configura en el catálogo compartido y la vista no lo edita.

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
- Si el sensor queda girado respecto al montaje estándar, recolócalo antes de capturar.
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
