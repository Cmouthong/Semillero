# Arquitectura — SINCO

## Capas

```
[ESP-01S + ICM-20948]  --ESP-NOW-->  [ESP32 DevKit V1]  --USB 1 Mbps-->  [SINCO]
        firmware b                    firmware a                        aplicación Unity
                                                                              |
                                                                        PlayerPrefs
                                                                              |
                                                                     [presets de ejes]
```

### 1. Nodos ESP-01S

- Leen el ICM-20948 por I2C (SDA GPIO0, SCL GPIO2).
- Empaquetan 22 bytes: `seq`, 9 valores `int16`, temperatura.
- Transmiten a 60 Hz por ESP-NOW al receptor.
- Calibran el sesgo del giroscopio al arrancar.

### 2. Receptor ESP32

- Recibe paquetes de todos los nodos y los encola.
- Convierte a texto: `{MAC,timestamp,ax,ay,az,gx,gy,gz,mx,my,mz,t}`.
- Serial USB a 1.000.000 baudios.
- No filtra por MAC; la app identifica cada nodo.

### 3. Aplicación Unity

- Lee el serial, valida MAC y parsea CSV.
- Aplica Madgwick local 6-DoF.
- Mueve el avatar Humanoid.
- Guarda MACs y mapas de ejes en PlayerPrefs.
- En las fuentes actuales, el menú ofrece perfiles de ejercicio. `ConfigurarEscenaEjercicio` lee catálogo y preferencias de Unity y entrega el perfil a Captura o Comparación. Captura aplica los slots a una copia de `SensorConfig`, compartida por conexión, avatar, grabador y paneles. La referencia de montaje H-005 se recupera para el mismo slot, hueso y MAC.
- Comparación alinea series de ángulos con DTW mediante el auxiliar Python y destaca las articulaciones configuradas en el perfil cuando hay datos en ambos CSV.
- Las fuentes de trabajo están en `Tesis Unity\Assets\Scripts\`. Ver [el estado de recuperación](unity-roadmap.md).

### 4. Presets de ejes

- `presets/presets_ejes.json` define 13 slots y ejercicios de 6 slots.
- `capturar_preset_ejes.ps1` lee los mapas actuales de PlayerPrefs y los guarda.
- `aplicar_preset_ejes.ps1` escribe los mapas del ejercicio en PlayerPrefs.
- Es la vía sin recompilar para "predeterminar" ejes por parte del cuerpo.

### 5. Arnés

- `init.ps1` valida el entorno.
- `feature_list.json` controla el alcance.
- `progress/` conserva el estado.
- `.agents/` define roles.
- `tests/` demuestra que los scripts funcionan.

## Decisiones

- **El enlace serial del receptor a la PC usa 1 Mbps.** La opción `Upload Speed` del IDE (por ejemplo, 921600) solo se aplica al cargar firmware.
- **El paquete actual es de 22 bytes.** El código viejo de 20 bytes no es compatible.
- **La app instalada es un build de Unity.** Los cambios en `Assets/Scripts` se incorporan al generar e instalar un nuevo build.
- **La identidad de almacenamiento sigue siendo `DefaultCompany` / `Tesis`.** SINCO es la marca visible en las escenas actuales. La versión instalada 5.1.2 y su copia archivada conservan el nombre Tesis MoCap y comparten `Player.log`. Se conservan las claves de PlayerPrefs y los destinos del gestor de presets. En el Editor, `Registros_MoCap` sigue junto a `Assets`; en el ejecutable, junto a `Tesis_Data`. El cambio de marca no requiere migración.
- **Los presets se atan al slot corporal**, no al sensor físico, porque los sensores son intercambiables.
- **Los mapas iniciales y el montaje calibrado cumplen funciones distintas.** El ejecutable archivado 5.1.2 trae auto-calibración T-pose; las fuentes actuales también pueden guardar una referencia explícita de montaje por slot, hueso y MAC (ver [el estado de recuperación](unity-roadmap.md)).

## Riesgos conocidos

- Conflicto de puerto COM entre Arduino y Tesis.
- MAC mal digitada o no registrada en la app.
- Sensores montados con orientaciones distintas.
- App compilada sin proyecto fuente disponible.
- Nodos ESP-01S con flash de 1 MB y alimentación de 3.3 V.
