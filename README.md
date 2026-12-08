# SINCO — sistema de captura de movimiento

SINCO es el nombre del proyecto y de la aplicación en las escenas actuales de Unity. Usa nodos ESP-01S + ICM-20948 y un receptor ESP32 DevKit V1. El ejecutable instalado conserva el nombre **Tesis MoCap 5.1.2**; la carpeta local y el repositorio remoto al que apunta `origin` todavía se llaman `Semillero`.

## Arranque rápido

Desde la raíz del repositorio:

```powershell
.\init.ps1
```

Si `init.ps1` termina con `[OK] Entorno listo`, consulta [AGENTS.md](AGENTS.md) y [`progress/current.md`](progress/current.md) para retomar el trabajo. Si la política local impide ejecutar el script, usa `powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1`.

## Componentes

| Ruta | Qué es |
|---|---|
| `sketch_oct23a\sketch_oct23a.ino` | Receptor ESP32, salida serial a 1 Mbps |
| `sketch_oct23b\sketch_oct23b.ino` | Emisor ESP-01S, 60 Hz, 22 bytes |
| `Tesis Unity\` | Proyecto Unity parcialmente recuperado: código C#, escenas, prefabs y configuración |
| `presets\presets_ejes.json` | Presets de ejes por slot y ejercicio |
| `scripts\` | Gestor de presets |
| `macs_esp01.ps1` / `.bat` | MACs y auditoría de módulos ESP-01S |
| `tests\` | Pruebas ejecutables |
| `docs\` | Arquitectura, convenciones, verificación |
| `progress\` | Estado de sesiones |
| `docs\manuales\` | Manuales de usuario y sistema |
| `references\firmware-legacy\` | Firmware anterior y visor HTML de referencia |
| `backups\MANIFEST.md` | Ubicación y verificación del respaldo local |

## Arnés

Trabaja una sola feature por sesión: [`feature_list.json`](feature_list.json) admite como máximo una `in_progress`. Registra la sesión en [`progress/current.md`](progress/current.md) y el cierre en [`progress/history.md`](progress/history.md).

Ejecuta `.\init.ps1` al iniciar y antes de cerrar. Antes de marcar una feature `done`, deben pasar las pruebas y la revisión independiente según [el arnés](docs/harness.md) y [los checkpoints](CHECKPOINTS.md).

## Unity

El proyecto recuperado está en `Tesis Unity\` y ya compila y ejecuta las escenas en el Editor **Unity 6000.5.8f1**. Quedan pendientes la validación desde un clon limpio y la del ejecutable de Windows. Para trabajar en Unity, ejecuta `.\init.ps1 -RequireUnity` antes de editar y antes de cerrar. Consulta [el inventario de recursos](docs/unity-roadmap.md) y [la verificación desde una copia limpia](docs/verification.md#unity).

La app instalada se abre desde `C:\Program Files (x86)\TesisMoCap\Tesis.exe`. La copia del build, `Scripts_Unity` y el ZIP quedaron fuera de Git en `C:\Semillero-local\`.

En el proyecto actual, empieza por `Assets/Scenes/MenuPrincipal.unity`. Consulta [Entrenamiento en SINCO](Tesis%20Unity/Documentacion/Perfiles%20de%20ejercicio.md) para elegir un perfil, grabar y comparar; la [guía de registro y análisis](Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md) explica cómo preparar el auxiliar vigente.

## Presets de ejes

```powershell
.\presets_ejes.bat
```

Calibra los ejes de cada slot corporal en la app y guarda los cambios. Captura los mapas con la opción **C** del menú de presets. Con `Tesis.exe` cerrado, aplica el preset del ejercicio y vuelve a abrir la app. Los mapas quedan asociados al slot y al montaje; puedes intercambiar nodos conservando la orientación de montaje. Ver [la guía de presets](docs/presets.md).

## Hardware

- Receptor: **ESP32 DevKit V1** (ESP32-WROOM-32 con CP2102), `COM3` en el equipo del proyecto, MAC `68:09:47:9E:79:6C`.
- Nodos: **ESP-01S + ICM-20948**; el flasher FTDI (`COM6` en este equipo) se usa para programar los ESP-01S a 3,3 V.
- Nodo → receptor: **ESP-NOW**, canal 1, paquetes binarios de **22 bytes** a unos **60 Hz** por nodo. Usa el par `sketch_oct23b` / `sketch_oct23a`; el firmware legado de 20 bytes no es compatible.
- Receptor → PC: **1.000.000 baudios**. Cada muestra es una línea de texto CSV: `{MAC,timestamp,ax,ay,az,gx,gy,gz,mx,my,mz,t}`.
- Para capturar, cierra el Monitor Serie de Arduino, desconecta el flasher y selecciona en **Captura de datos** el puerto real del receptor. Registra la MAC de cada nodo en su slot y pulsa **Guardar e Iniciar**.

## Documentación

- [AGENTS.md](AGENTS.md) — contexto y mapa.
- [docs/harness.md](docs/harness.md) — cómo trabaja el arnés.
- [docs/verification.md](docs/verification.md) — cómo verificar.
- [docs/unity-roadmap.md](docs/unity-roadmap.md) — trabajo futuro en Unity.
- [Manual de Usuario Semillero](docs/manuales/Manual%20de%20Usuario%20Semillero.docx) — montaje, conexión y captura.
- [Manual de Sistema — GIMATICA](docs/manuales/Manual%20de%20Sistema_Semillero_GIMATICA.docx) — arquitectura y protocolo de la entrega; para el alcance y las referencias del entrenamiento actual, usa la guía de Unity enlazada arriba.
