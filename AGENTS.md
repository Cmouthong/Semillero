# SINCO · mapa para agentes

Para cambiar el repositorio, sigue el [ciclo del arnés](docs/harness.md#ciclo-de-una-feature) y tu [rol](.agents/README.md). Desde la raíz, ejecuta `.\init.ps1` al iniciar y al cerrar. Consulta el [backlog](feature_list.json) para estados y criterios y la [sesión actual](progress/current.md) para retomar el trabajo.

| Necesitas… | Empieza por… |
|---|---|
| Operar SINCO o probar sin sensores | [README](README.md) |
| Entender una decisión, su evidencia o sus límites | [Wiki](docs/wiki/index.md) y [cuándo actualizarla](docs/wiki/AGENTS.md) |
| Cambiar código, datos o navegación | [Arquitectura](docs/architecture.md), [convenciones](docs/conventions.md) y [recorridos](docs/app_flow.md) |
| Elegir pruebas y justificar el cierre | [Verificación por área](docs/verification.md#ci-y-evidencia-por-área) y [checkpoints](CHECKPOINTS.md) |
| Asignar módulos o calibrar | [Inventario y presets manuales](docs/presets.md) y [calibración de SINCO](docs/architecture.md#calibración) |

Las fuentes actuales están en `Tesis Unity/`. **Tesis MoCap 5.1.2** es una [entrega anterior](docs/architecture.md#versiones-y-almacenamiento). Para reconstruir el diagnóstico de aquel banco, consulta `git show 5487e922bd6b5ad2a187bf6e634fd429ef7d5e4d:AGENTS.md` con el historial disponible. Los puertos, capturas y pendientes de esa nota son históricos.

## Preparar un clon para trabajar en Unity

En un clon nuevo o antes de abrir, compilar o probar `Tesis Unity/`, ejecuta `.\preparar_desarrollo.ps1 -DryRun`. Si el par original es válido, continúa. Si falta o es incompatible, **pregunta antes de restaurar**: «¿Quieres que restaure el proyecto Unity para que puedas trabajar con el avatar original? Si ya tienes el `.unitypackage` o una copia autorizada del FBX con su `.meta`, indícame dónde está».

Con permiso y Unity cerrado, usa `.\preparar_desarrollo.ps1 -OrigenAvatar "C:\Ruta\Human Basic Motions FREE.unitypackage"` según la [guía de restauración](docs/architecture.md#restaurar-el-avatar-original). Si falta la copia, comparte esa guía y [Human Basic Motions FREE](https://assetstore.unity.com/packages/3d/animations/human-basic-motions-free-154271). Conserva el FBX y su `.meta` fuera de Git; respeta los conflictos locales. Si se omite, continúa solo con trabajo independiente del Editor y registra las pruebas pendientes.

Importa con la versión de [ProjectVersion.txt](Tesis%20Unity/ProjectSettings/ProjectVersion.txt) y deja resolver los paquetes. Para tareas Unity ejecuta `.\init.ps1 -RequireUnity` antes de editar y al cerrar. La comprobación estática no sustituye importar, compilar y [probar las escenas y el banco aislado](docs/verification.md#unity).

## 8. Cómo flashear y probar

Identifica los dispositivos en Windows antes de abrir un puerto:

```powershell
Get-CimInstance Win32_PnPEntity | Where-Object { $_.Name -match 'COM\d+|CP210|FT232' } |
    Select-Object Status, Name, DeviceID
```

- **Receptor USB CP210x:** ESP32 DevKit V1 clásico, ESP32 Dev Module (`esp32:esp32:esp32`, core 3.x), [sketch_oct23a](sketch_oct23a/sketch_oct23a.ino). Lee su MAC al arrancar a 1.000.000 baudios.
- **Emisor ESP-01S + ICM-20948:** **3,3 V, nunca 5 V**. [sketch_oct23b](sketch_oct23b/sketch_oct23b.ino), `receiverAddress` igual a la MAC del receptor real. Generic ESP8266 Module, [core 3.1.2](https://arduino.esp8266.com/stable/package_esp8266com_index.json), flash 1 MB sin FS, CPU 80 MHz, cristal 26 MHz. Flasher [FTDI FT232R](https://ftdichip.com/drivers/vcp-drivers/) en PROG (GPIO0 a tierra al reiniciar), carga a 115200; vuelve a UART y deja el nodo quieto durante la calibración inicial.
- **Prueba:** ambos sketches usan ESP-NOW canal 1, 22 bytes; el firmware antiguo de 20 bytes es incompatible. Mantén el [protocolo serie](docs/architecture.md#arquitectura-y-flujo-de-datos) sincronizado con los lectores. Desconecta el flasher para capturar. Usa exclusivamente el COM del receptor, nunca Bluetooth; un solo lector a la vez. Cierra el Monitor Serie y el script antes de abrir Captura. Verifica un nodo por su MAC de **emisor** y movimiento, luego el conjunto. Si falla, sigue el [diagnóstico serie](docs/architecture.md#diagnóstico-del-enlace-serie).

### 8.4 Script para obtener MACs sin Arduino

Con [macs_esp01.ps1](macs_esp01.ps1), sustituye los puertos de ejemplo. `Flasher` lee un chip en PROG con `esptool.exe`. Para auditar, ejecuta `Receptor` con todos los nodos encendidos, confirma que `macs_detectadas.csv` sea de esa captura y después usa `Auditoria` con cada chip en PROG. Respalda los CSV previos: se sobrescriben. `NO_TRANSMITE` en `macs_auditoria.csv` indica ausencia en esa muestra.

```powershell
.\macs_esp01.ps1 -Modo Flasher -PuertoFlasher COM6
.\macs_esp01.ps1 -Modo Receptor -PuertoReceptor COM3 -Segundos 30
.\macs_esp01.ps1 -Modo Auditoria -PuertoFlasher COM6
```

## Limpieza de verificaciones

Usa preferencias de prueba aisladas. Al terminar, incluso si falla la prueba, cierra sus procesos y elimina solo las copias temporales, cachés de Unity y binarios de prueba creados para la tarea. Conserva logs, capturas y grabaciones de evidencia; protege el proyecto de trabajo, las preferencias y los datos del usuario.
