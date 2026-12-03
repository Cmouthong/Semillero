# Checkpoints — estado final correcto

## Arnés

- [ ] `.\init.ps1` termina con código 0.
- [ ] `feature_list.json` tiene como máximo una feature `in_progress`.
- [ ] `progress/current.md` describe la sesión activa.
- [ ] `progress/history.md` tiene el resumen de la sesión anterior.
- [ ] No hay archivos temporales ni debug sin contexto.

## Gestor de presets

- [ ] `presets/presets_ejes.json` tiene 13 `body_parts` y ejercicios de 6 slots.
- [ ] Todos los mapas son `x, -x, y, -y, z, -z`.
- [ ] `tests/test_presets.ps1` pasa.
- [ ] `aplicar_preset_ejes.ps1 -DryRun` muestra la tabla sin escribir.
- [ ] `aplicar_preset_ejes.ps1` escribe `MoCap_MapX/Y/Z_<Slot>`.
- [ ] `capturar_preset_ejes.ps1` lee los mapas desde PlayerPrefs y marca `calibrated`.
- [ ] No se aplica con `Tesis` abierto (salvo `-Force` explícito).

## Firmware

- [ ] `sketch_oct23a` compila para `esp32:esp32:esp32` con core 3.x.
- [ ] `sketch_oct23b` compila para ESP-01S con core esp8266 3.1.2.
- [ ] El receptor imprime tramas `{MAC,timestamp,...}` a 1.000.000.
- [ ] El emisor tiene la MAC `68:09:47:9E:79:6C` en `receiverAddress`.
- [ ] Los 6 nodos se detectan (o se sabe cuál falla con la auditoría).

## App Tesis MoCap

- [ ] Abre COM3, no COM4/COM5/COM6.
- [ ] Las MACs registradas coinciden con los ESP-01S.
- [ ] Los paneles dejan de mostrar `SENSOR FUERA DE LÍNEA`.
- [ ] `Player.log` no muestra errores de parseo repetidos.
- [ ] El avatar se mueve al mover cada sensor.

## Unity futuro

- [ ] H-005: offset de cuaternión probado con sensor rotado.
- [ ] H-006: perfil de ejercicio aplica 6 slots sin edición manual.
- [ ] Tests de integración con 6 nodos.
