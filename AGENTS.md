# AGENTS.md — SINCO / Sistema de captura de movimiento

> **Archivo de traspaso para agentes.** Léelo completo antes de tocar firmware, hardware o la aplicación.
>
> - **Última actualización:** 2026-12-03 (America/Bogota)
> - **Estado:** firmware del receptor y de los nodos funcionando; la app `Tesis MoCap` ya recibe datos. Quedan pendientes la calibración de ejes por slot, la auditoría del sexto módulo y la integración con 6 nodos.
> - **Objetivo inmediato:** mantener el sistema funcionando, calibrar ejes por slot y dejar lista la integración con 6 nodos. La app ya recibe datos; el siguiente trabajo es presets/montaje y auditoría de módulos.
> - **Control de versiones:** SINCO es la marca de las fuentes actuales en `Tesis Unity\`. La carpeta del workspace y el repositorio de GitHub configurado como `origin` todavía se llaman `Semillero`. El ejecutable Tesis MoCap 5.1.2, los respaldos binarios y la entrega original están archivados fuera del repositorio en `C:\Semillero-local\`.
> - **Estado de Unity:** un clon con el avatar original restaurado ya se importó y abrió las tres escenas principales en Unity 6000.5.8f1. Para preparar otro clon, sigue la sección siguiente.

---

## Preparar un clon para trabajar en Unity

En un clon nuevo, o antes de una tarea que requiera abrir, compilar o probar `Tesis Unity/`, comprueba el avatar desde la raíz con `.\preparar_desarrollo.ps1 -DryRun`. Si ya está preparado, continúa sin preguntar. Si falta el par original o la comprobación indica que es incompatible, **pregunta antes de restaurar**: «¿Quieres que restaure el proyecto Unity para que puedas trabajar con el avatar original? Si ya tienes el `.unitypackage` o una copia autorizada del FBX con su `.meta`, indícame dónde está». Si el usuario prefiere omitirlo, continúa con lo que pueda hacerse sin importar el proyecto y aclara qué pruebas de Unity quedan pendientes. Las tareas de firmware, documentación o Python que no necesiten el Editor pueden continuar sin este paso.

Si acepta, con Unity cerrado ejecuta el script con la ruta autorizada:

```powershell
.\preparar_desarrollo.ps1 -OrigenAvatar "C:\Ruta\Human Basic Motions FREE.unitypackage"
```

También se admite el FBX junto a su `.meta` original, o la carpeta que los contiene. Si el usuario no tiene una copia, comparte el enlace oficial a [Human Basic Motions FREE](https://assetstore.unity.com/packages/3d/animations/human-basic-motions-free-154271) y la [guía de descarga y restauración](docs/architecture.md#restaurar-el-avatar-original). El [inventario](docs/recursos-desarrollo.json) registra el destino, el GUID y la huella del FBX comprobado. El script conserva el avatar y su `.meta`, y no sobrescribe archivos locales en conflicto. El avatar se mantiene fuera de Git. Se verificó el par de la versión 2.4.2; si el paquete actual de Asset Store no pasa la validación, usa una copia autorizada del par comprobado.

Después de restaurar, abre `Tesis Unity/` con Unity Hub y el Editor de `ProjectSettings/ProjectVersion.txt` (**6000.5.8f1**). Deja que Unity resuelva los paquetes y, tras la importación, ejecuta `.\init.ps1 -RequireUnity`. Python o el auxiliar se preparan para Comparación, y el codificador solo si se necesita MP4; consulta el inventario. Un preflight correcto no sustituye abrir y probar las escenas.

---

## Arnés de trabajo (leer primero)

Para preguntas sobre decisiones, evidencia o límites de SINCO, empieza en la [wiki del proyecto](docs/wiki/index.md). Su [esquema de mantenimiento](docs/wiki/AGENTS.md) explica cuándo actualizarla. El backlog y los informes de verificación conservan su función en el arnés.

Este workspace usa un arnés adaptado de `ejemplo-harness-subagentes-main`:

| Archivo | Rol |
|---|---|
| `init.ps1` | Verificación obligatoria al iniciar y antes de cerrar |
| `preparar_desarrollo.ps1` y `docs/recursos-desarrollo.json` | Restauración autorizada del avatar original e inventario de dependencias |
| `feature_list.json` | Backlog; máximo una feature `in_progress` |
| `CHECKPOINTS.md` | Criterios de estado final correcto |
| `progress/current.md` | Sesión viva |
| `progress/history.md` | Bitácora append-only |
| `docs/harness.md` | Cómo funciona el arnés |
| `docs/presets.md` | Gestor de ejes por slot/ejercicio |
| `.agents/` | Roles líder, implementador y revisor |

Flujo: `.\init.ps1` → elegir una feature `pending` → implementar → tests → `progress/impl_<id>.md` → revisión → `done`.

Reglas duras:

- Una sola feature a la vez.
- No declarar `done` sin `init.ps1` y tests verdes.
- El líder no implementa; el implementador no se autoaprueba; el revisor no edita.
- Los subagentes escriben en `progress/` y devuelven solo la ruta del reporte.
- Para una tarea Unity, ejecutar `.\init.ps1 -RequireUnity` antes de editar y antes de cerrar. La verificación estática no sustituye importar, compilar y probar las escenas.
- Al terminar una verificación, cierra sus procesos y elimina las copias temporales del software, las cachés de Unity y los binarios de prueba creados para la tarea. Conserva los logs, capturas y grabaciones que documentan el resultado, y deja intactos el proyecto de trabajo y los datos del usuario.

---

## 0. Cómo retomar el trabajo

1. Lee este archivo completo.
2. Revisa el estado actual de puertos con:
   ```powershell
   [System.IO.Ports.SerialPort]::GetPortNames()
   Get-CimInstance Win32_PnPEntity |
     Where-Object { $_.Name -match 'COM\d+|CP210|FT232' } |
     Select-Object Status, Name, DeviceID
   ```
3. Cierra el Monitor Serie de Arduino y desconecta el flasher FTDI antes de abrir `Tesis MoCap`.
4. Abre `C:\Program Files (x86)\TesisMoCap\Tesis.exe`, entra a **Captura de datos**, escribe `COM3` y registra la MAC de cada nodo.
5. Si sigue sin funcionar, revisa `Player.log` y usa la sección 7 de este documento.

---

## 1. Resumen del sistema

Sistema de captura de movimiento humano (MoCap) con:

- **Nodos corporales:** ESP-01S (ESP8266) + IMU **ICM-20948**.
- **Estación central:** **ESP32 DevKit V1** (ESP32-WROOM-32 clásico, no ESP32-S3) + USB CP2102.
- **Comunicación nodo → receptor:** **ESP-NOW**, canal 1, ~60 Hz.
- **Comunicación receptor → PC:** serial USB a **1.000.000 baudios**, tramas de texto.
- **Aplicación:** **Tesis MoCap 5.1.2** (Unity 6000.5.8f1), instalada en `C:\Program Files (x86)\TesisMoCap\`.
- **Uso:** la app filtra los datos con Madgwick, mueve un avatar 3D y permite grabar/comparar sesiones.

Flujo:

```
[ESP-01S + ICM-20948] --ESP-NOW 2.4 GHz--> [ESP32 DevKit V1] --USB serial 1 Mbps--> [Tesis MoCap]
       nodo emisor                           receptor/gateway                         Unity
```

---

## 2. Hardware actual e identificadores

| Elemento | Detalle |
|---|---|
| Receptor | **ESP32 DevKit V1** (ESP32-WROOM-32, CP2102), puerto **COM3** |
| MAC del receptor | **`68:09:47:9E:79:6C`** |
| Nodos | **ESP-01S** (ESP8266), flasheados con `sketch_oct23b` |
| IMU | **ICM-20948** (GY-ICM20948v2), I2C a 400 kHz |
| Pines I2C en ESP-01S | **SDA = GPIO0**, **SCL = GPIO2** |
| Alimentación | **3.3 V** en los ESP-01S; nunca 5 V |
| Flasher ESP-01S | **“ESP prog V1.0 IOTMCU”**, chip USB **FTDI FT232R**, puerto **COM6** |
| Driver del flasher | FTDI VCP **2.12.36.20** ya instalado en este PC |
| Driver del receptor | Silicon Labs **CP210x** ya instalado |
| App | `C:\Program Files (x86)\TesisMoCap\Tesis.exe` |

> El flasher **no es CH340**. Es FTDI FT232R (`VID_0403&PID_6001`). Si se usa en otro PC, el driver oficial es
> <https://ftdichip.com/drivers/vcp-drivers/>.

### Puertos en este PC

| Puerto | Dispositivo | Uso |
|---|---|---|
| **COM3** | CP210x / ESP32 DevKit V1 | Receptor |
| **COM6** | FT232R / ESP Prog | Flasher de ESP-01S |
| COM4, COM5 | Bluetooth serial | **No usar**; la app puede abrirlos por error |

El orden que devuelve `SerialPort.GetPortNames()` en este PC puede ser `COM4, COM5, COM6, COM3`. Eso es relevante para el bug de la app (sección 7).

---

## 3. Firmware

### 3.1 Receptor — `sketch_oct23a.ino`

- Archivo: `sketch_oct23a\sketch_oct23a.ino` (la carpeta y el `.ino` deben llamarse igual, requisito de Arduino).
- Placa objetivo: **ESP32 DevKit V1** (el comentario dice “ESP32-S3”, pero el código es genérico y compila para `esp32:esp32:esp32`).
- Core probado: **esp32 3.3.12**.
- Compila sin errores (verificado 2026-12-02 con `arduino-cli` 1.6.0): **880.332 bytes (67% flash)**, **46.072 bytes RAM (14%)**.
- Usa `esp_now_recv_info_t`, por lo que requiere **core ESP32 3.x**. En core 2.x no compila sin adaptar el callback.
- Configuración:
  - `WIFI_CHANNEL = 1`
  - `BAUDIOS = 1000000`
  - cola de recepción de 128 elementos
  - estadísticas cada 10 s (`[STATS] ...`)
- Imprime su MAC al arrancar:
  ```
  --- RECEPTOR ESP-NOW ALTA FIDELIDAD ---
  MAC del Receptor: 68:09:47:9E:79:6C
  Canal: 1
  [OK] Esperando telemetria...
  ```
- Formato de salida (una línea por paquete):
  ```
  {MAC,timestamp,ax,ay,az,gx,gy,gz,mx,my,mz,t}
  ```
  Ejemplo:
  ```
  {A4:CF:12:34:56:78,12345,0.9812,0.0421,-0.1033,1.24,-0.55,0.08,23.4,-11.2,40.1,31.25}
  ```
- Unidades:
  - `ax, ay, az`: **g**
  - `gx, gy, gz`: **deg/s** (sesgo ya corregido en el emisor)
  - `mx, my, mz`: **µT**
  - `t`: **°C**
  - `timestamp`: milisegundos desde el primer paquete recibido
- **No** incluye la MAC del receptor en la trama: la primera MAC es la del **nodo emisor**.

Compilación/carga verificada (2026-12-02; ejecutar desde la raíz del repositorio; `arduino-cli` compila directamente el `.ino`, sin copiarlo a `build\`):

```powershell
$cli = "$env:LOCALAPPDATA\Programs\Arduino IDE\resources\app\lib\backend\resources\arduino-cli.exe"
$sketch = (Resolve-Path .\sketch_oct23a\sketch_oct23a.ino).Path
& $cli compile --fqbn esp32:esp32:esp32 $sketch
& $cli upload -p COM3 --fqbn esp32:esp32:esp32 $sketch
```

> La ruta de `arduino-cli` depende del usuario de Windows. `init.ps1` la resuelve igual con `$env:LOCALAPPDATA`; no la hardcodees a `C:\Users\<alguien>`.

> En Arduino IDE: placa **ESP32 Dev Module**, puerto **COM3**, velocidad de subida 921600 (o 115200 si falla). Monitor Serie a **1.000.000**.

### 3.2 Emisor — `sketch_oct23b.ino`

- Archivo: `sketch_oct23b\sketch_oct23b.ino` (carpeta y `.ino` con el mismo nombre).
- Placa objetivo: **ESP-01S / ESP8266**.
- **No compila para ESP32**: incluye `ESP8266WiFi.h`, `espnow.h` y `user_interface.h`.
- Configuración:
  - envío a **60 Hz** con `micros()`, periodo 16.667 µs
  - acelerómetro **±16 g**, giroscopio **±2000 dps**
  - DLPF interno ~24 Hz
  - calentamiento térmico y calibración del sesgo del giroscopio
  - paquete binario de **22 bytes**:
    ```cpp
    struct __attribute__((__packed__)) PacketEstructural {
      uint16_t seq;
      int16_t ax, ay, az;
      int16_t gx, gy, gz;
      int16_t mx, my, mz;
      int16_t t;
    };
    ```
- Serial de depuración del nodo: **115200**.
- **MAC de destino obligatoria** en `sketch_oct23b\sketch_oct23b.ino`, línea 45 (verificado):
  ```cpp
  uint8_t receiverAddress[] = {0x68, 0x09, 0x47, 0x9E, 0x79, 0x6C};
  ```
  Si no coincide exactamente con la MAC del receptor, los nodos transmiten a una dirección inexistente y el receptor no recibe nada.
- Flasheo:
  - Core **esp8266 by ESP8266 Community** (3.1.2 recomendado). **Verificado 2026-12-02: no está instalado en este equipo**; `arduino-cli core list` solo muestra `esp32:esp32 3.3.12`. Instalarlo antes de compilar:
    ```powershell
    & $cli core install esp8266:esp8266
    ```
    Con la URL de packages si el índice no está configurado: `https://arduino.esp8266.com/stable/package_esp8266com_index.json`.
  - Placa **Generic ESP8266 Module**.
  - `Flash Size: 1MB (FS:none)`, `Upload Speed: 115200`, `CPU: 80 MHz`, `Crystal: 26 MHz`.
  - El ESP-01S debe estar en modo **PROG** (GPIO0 a GND al resetear).
  - Al terminar, pasar a modo **UART**, abrir serial a **115200** y dejar el nodo quieto: hace calentamiento y calibración (hasta 60 s).

### 3.3 Compatibilidad crítica

- El par **válido** es `sketch_oct23a.ino` (receptor) + `sketch_oct23b.ino` (emisor). Ambos usan el paquete de **22 bytes**.
- El código viejo en `references\firmware-legacy\ICM20948\Emisor.cpp` y `Receptor.cpp` usa **20 bytes** y **no es compatible** con `sketch_oct23a`.
- El receptor descarta cualquier paquete cuyo tamaño no sea exactamente `sizeof(PacketEstruct) == 22`.
- No mezclar versiones nuevas y viejas.

---

## 4. Protocolo serial receptor → PC

| Parámetro | Valor |
|---|---|
| Baudios | **1.000.000** |
| Bits | 8 |
| Paridad | Ninguna |
| Stop bits | 1 |
| Flujo | Ninguno |
| Fin de línea | `\n` |
| Codificación | ASCII |

La app `Tesis MoCap` y el visor HTML (`references\firmware-legacy\ICM20948\Test_dersarollo 2.html`) abren a **1.000.000**, igual que indican ambos manuales. El valor `921600` que aparece como `Upload Speed` en la captura del manual de usuario se aplica a la carga del firmware.

---

## 5. Aplicación Tesis MoCap

### 5.1 Instalación

- Instalador: `C:\Users\<usuario>\Downloads\Instalador_TesisMoCap_v5.1.2.exe` (en este PC está en `%USERPROFILE%\Downloads`).
- **Hay dos copias de la app en este PC**, y son el mismo build (mismo `Assembly-CSharp.dll`):
  - `C:\Program Files (x86)\TesisMoCap\` — **instalación real** (fecha 2026-08-19), 353 MB.
  - `C:\Semillero-local\TesisMoCap\` — copia archivada fuera del repositorio (261 MB).
  - El `Player.log` es **único** para ambas (`%LOCALAPPDATA%Low\DefaultCompany\Tesis\Player.log`). Para saber cuál se ejecutó, mira la primera línea: `Mono path[0] = '...\Tesis_Data\Managed'`.
- Ejecutable: `C:\Program Files (x86)\TesisMoCap\Tesis.exe`.
- Versión: **5.1.2**
- Motor: **Unity 6000.5.8f1**
- Carpetas de la copia archivada:
  - `Tesis_Data\` — datos y **archivos `.cs` de referencia**
  - `codigos python\` — scripts de comparación/video (`comparar_sesiones.py`, etc.)
  - `Registros_MoCap\` — grabaciones (vacía actualmente)
  - `Videos\`
- **Importante:** la app instalada ejecuta `Tesis_Data\Managed\Assembly-CSharp.dll`. El código editable está en `Tesis Unity\Assets\Scripts\`; sus cambios requieren compilar e instalar un nuevo build. Ver 5.6.

### 5.2 Logs y configuración

- Log de Unity:
  ```
  %LOCALAPPDATA%Low\DefaultCompany\Tesis\Player.log
  ```
- Log anterior:
  ```
  %LOCALAPPDATA%Low\DefaultCompany\Tesis\Player-prev.log
  ```
- PlayerPrefs (registro de Windows):
  ```
  HKCU\Software\DefaultCompany\Tesis
  ```
- Clave del puerto: **`MoCap_COM`**. Valor guardado actual: **`COM3`** (verificado 2026-12-02).
- Claves de MAC: **`MoCap_MAC_<NombreDelSensor>`**.
- Claves de ejes: **`MoCap_MapX_<NombreDelSlot>`**, `MoCap_MapY_…`, `MoCap_MapZ_…`.

Para ver el log en vivo:

```powershell
Get-Content "$env:USERPROFILE\AppData\LocalLow\DefaultCompany\Tesis\Player.log" -Wait
```

### 5.3 Cómo abre el puerto (`Conexion.cs`)

Archivo de referencia del ejecutable: `C:\Semillero-local\TesisMoCap\Tesis_Data\Conexion.cs`.

- `portName` por defecto: `"COM2"`.
- `BAUD_RATE = 1000000`.
- `ConnectToPort()`:
  1. Intenta abrir `portName`.
  2. Si falla, recorre **todos** los puertos de `SerialPort.GetPortNames()` y abre **el primero que pueda**.
  3. Configura `DtrEnable = false` y `RtsEnable = false`.
  4. Lanza un hilo `ReadSerialData`.
- **No hay reintento automático** si el puerto no está disponible al inicio. Para reconectar hay que desactivar/activar `Conexion` (lo hace `GuardarCambiosEIniciar`) o reiniciar la app.
- `Update()` avisa cada 1.5 s:
  ```
  [SISTEMA] Puerto abierto (COMx) pero sin datos entrantes...
  ```
- `ReadSerialData()` lee con `ReadExisting()`, acumula en `bufferLectura`, separa por `\n` y encola líneas.
- `ProcessData()`:
  - Limpia `\r`, espacios y prefijos basura; se queda con lo que está entre `{` y `}`.
  - Acepta JSON con comillas o CSV plano.
  - Valida la MAC con `EsMacFormatoValido`: exactamente 17 caracteres, formato `AA:BB:CC:DD:EE:FF`.
  - Para CSV con timestamp: detecta `hasTimestamp` si hay >= 11 campos, `parts[1]` no contiene `.`, es entero y es > 100.
  - Interpreta los campos como aceleración, giroscopio, magnetómetro y temperatura.
  - Aplica **Madgwick local 6-DoF** en Unity.
  - Si la trama tiene 10 campos, asume que el giroscopio viene en **rad/s** y lo convierte a deg/s (compatibilidad con el MPU-9250 viejo).
- `Conexion.OnEnable()` limpia diccionarios, carga las MAC configuradas y llama a `ConnectToPort()`.

### 5.4 Cómo se elige el puerto al iniciar (`GestorConfiguracionInicial.cs`)

Archivo de referencia del ejecutable: `C:\Semillero-local\TesisMoCap\Tesis_Data\GestorConfiguracionInicial.cs`.

- `InicializarPuertoCOM()`:
  - Obtiene `SerialPort.GetPortNames()`.
  - Si hay puertos, elige **el último** de la lista:
    ```csharp
    puertoAutodetectado = puertosDisponibles[puertosDisponibles.Length - 1];
    ```
  - Escribe ese valor en el campo `inputPuertoCOM`.
  - Lo asigna a `sistemaConexion.portName` y guarda `MoCap_COM`.
- `GuardarCambiosEIniciar()`:
  - Lee `MoCap_COM` (por defecto `"COM2"`).
  - Si el usuario escribió algo en `inputPuertoCOM`, usa ese valor.
  - Guarda `MoCap_COM`, asigna `sistemaConexion.portName` y hace `enabled = false; enabled = true;` para reconectar.
- **Riesgo:** el “último puerto” no siempre es la ESP32. Si el flasher FTDI (COM6) o un Bluetooth (COM4/COM5) aparecen después, la app puede seleccionar el dispositivo equivocado.

### 5.5 Configuración de MACs y huesos

- `SensorConfig.sensores` es una lista de `SensorSlot` con:
  - `Nombre` (ej. “Muslo Derecho”)
  - `MacAddress`
  - `HuesoAsociado`
  - mapeo de ejes `mapX`, `mapY`, `mapZ`, `mapW`
- `GestorUI_MoCap.GenerarPaneles()` **solo crea paneles para slots con MAC no vacía**.
- `Mostrar_dato` muestra `SENSOR FUERA DE LÍNEA` si no hay datos de esa MAC en el último segundo.
- Si llega una MAC **no configurada**, `Conexion` la agrega a `SensoresActivos` y escribe en el log:
  ```
  [NUEVO SENSOR DETECTADO] MAC: ...
  ```
  Pero **no se mapea a ningún hueso** ni se crea panel, así que el avatar no se mueve.
- La UI de MAC acepta texto sin colons y lo formatea (`FilaConfiguracionSensor.FormatearAMacEstandar`).
- Las MAC se guardan en `PlayerPrefs` como `MoCap_MAC_<Nombre>`.

### 5.6 Fuente de trabajo de Unity

- `Tesis Unity\Assets\Scripts\` conserva los siete scripts de la entrega e incorpora los doce que faltaban desde `Scripts_Unity`, con sus `.meta` originales. Cinco scripts presentes difieren de esa instantánea; se conservaron los de la entrega.
- La instantánea completa `Scripts_Unity` quedó en `C:\Semillero-local\Scripts_Unity\`. Los `.cs` de la copia instalada se archivan con el ejecutable.
- **El build 5.1.2 ya trae auto-calibración T-pose** (tecla `C`); el proyecto recuperado también contiene `CalibrarTPose()`. La persistencia por slot y la sustitución de los mapas siguen pendientes. Ver `docs/unity-roadmap.md`.

---

## 6. Estado actual y problema reportado

### 6.1 Lo que ya funciona

- El receptor ESP32 está flasheado con `sketch_oct23a`.
- La MAC del receptor es `68:09:47:9E:79:6C`.
- Los ESP-01S están flasheados con `sketch_oct23b`.
- En la última captura (2026-12-02 18:09), con **6 nodos encendidos**, se detectaron **5 MACs**:
  ```
  5C:CF:7F:12:85:17
  A4:CF:12:E8:A8:EA
  CC:50:E3:3B:C4:81
  CC:50:E3:6E:56:C8
  D8:F1:5B:15:3D:F1
  ```
  Falta identificar el sexto módulo (ver auditoría en 8.4).
- **Estado real de las MAC en la app** (leído del registro el 2026-12-02 19:50): 12 de los 13 slots tienen MAC; **`Cabeza` está vacía**. Solo **dos** no siguen el patrón secuencial de ejemplo:
  - `Brazo Izquierdo` = `5C:CF:7F:12:85:17` (coincide con la captura de 18:09).
  - `Muslo Izquierdo` = `60:01:94:00:78:98` (no aparece en esa captura; verificar con la auditoría).
  - Las otras **diez son valores de ejemplo** `84:CC:A8:12:34:5x/6x`, y ningún nodo las transmite: Cadera `…:50`, Pecho `…:51`, Antebrazo Izquierdo `…:54`, Brazo Derecho `…:55`, Antebrazo Derecho `…:56`, Pierna Izquierda `…:58`, Pie Izquierdo `…:59`, Muslo Derecho `…:60`, Pierna Derecha `…:61`, Pie Derecho `…:62`.
  - **Consecuencia:** aunque el serial entregue 5 MACs, el avatar solo puede mover los huesos de esos dos slots. Reemplazar las diez de ejemplo por las reales es requisito de H-007.
- La nota anterior sobre “Brazo Derecho figura como `CC:5D:E3:6E:56:C8`” **ya no aplica**: el registro tiene `84:CC:A8:12:34:55`.
- `macs_detectadas.csv` (2026-12-02 19:30) contiene **solo 1 MAC** (`A4:CF:12:E8:A8:EA`, 496 paquetes). El archivo se sobrescribe en cada captura, así que la lista de 5 MACs de arriba no está allí.
- Al abrir el **Monitor Serie de Arduino** a **1.000.000**, aparecen las tramas de los sensores.
- Eso demuestra que:
  - los nodos leen el ICM-20948,
  - transmiten por ESP-NOW,
  - el receptor recibe,
  - el puerto COM3 y el driver CP210x funcionan.

### 6.2 Lo que falla

> “Los datos de los sensores ya aparecen en la terminal de Arduino una vez se utiliza el ESP32, pero quiero corregir ese error [la app no los muestra].”

La app `Tesis MoCap` no está mostrando los sensores / no mueve el avatar, aunque el serial sí tiene datos.

### 6.3 Causas probables, en orden

1. **Conflicto de puerto COM (causa principal).**
   - El Monitor Serie de Arduino mantiene **COM3** abierto.
   - `Tesis MoCap` intenta abrir COM3, falla y su fallback abre **el primer puerto disponible**.
   - En este PC el orden es `COM4, COM5, COM6, COM3`; si COM3 está ocupado, la app abre **COM4 (Bluetooth)** o **COM6 (flasher)**.
   - La app puede decir “Conectado” pero no recibe datos, y en `Player.log` aparece `Conectado exitosamente en COM4` (o COM6) y luego `Puerto abierto ... pero sin datos entrantes`.
   - **Solo un programa puede tener abierto COM3 a la vez.** Arduino IDE y `Tesis MoCap` no pueden leer simultáneamente.

2. **La app seleccionó el puerto equivocado al iniciar.**
   - `InicializarPuertoCOM()` elige el último puerto de `GetPortNames()`.
   - Si el flasher está conectado, puede elegir COM6; si la ESP32 no estaba conectada al iniciar, puede quedarse con COM4/COM5/COM6.
   - Aunque luego se escriba COM3, si no se pulsa **“Guardar e Iniciar”**, `Conexion.portName` no cambia.

3. **MAC del nodo no registrada en la app.**
   - La app recibe la trama, pero si la MAC no está en `SensorConfig` no se mapea a ningún hueso.
   - En el log aparece `[NUEVO SENSOR DETECTADO]`, pero no hay panel ni movimiento.
   - La MAC que se registra en la app debe ser la del **ESP-01S emisor**, no la `68:09:...` del receptor.
   - Formato exacto: `AA:BB:CC:DD:EE:FF` (la UI puede formatearla).

4. **La app se abrió antes que la ESP32.**
   - `ConnectToPort()` se llama una sola vez en `OnEnable`; no hay reintento.
   - Si el puerto no existía o estaba ocupado, la app queda sin conexión hasta que se guarde/reconecte o se reinicie.

5. **DTR/RTS en `false`.**
   - `Conexion.cs` configura `DtrEnable = false` y `RtsEnable = false`.
   - En algunas placas ESP32 con auto-reset por CP2102, esto puede dejar la placa en reset/bootloader o impedir que arranque la aplicación.
   - Es una hipótesis secundaria; verificarla solo después de descartar el conflicto de puerto.

6. **Baudios incorrectos.**
   - La app usa 1.000.000; el receptor usa 1.000.000. Si se cambia uno, no se comunican.
   - Ambos manuales especifican 1 Mbps para la captura; la velocidad de carga del firmware se configura por separado.

7. **Firmware viejo de 20 bytes.**
   - Si algún nodo tiene el `Emisor.cpp` viejo, el receptor descarta sus paquetes por tamaño.
   - Verificar que todos los nodos usen `sketch_oct23b` (22 bytes).

8. **Problema de parseo por timestamp.**
   - `ProcessData()` solo detecta el timestamp si `parts[1]` es entero y **> 100**.
   - Durante los primeros ~100 ms de la sesión, el timestamp puede ser menor; la app puede interpretar mal esa primera trama. Es transitorio y no explica la ausencia total de datos.

---

## 7. Cómo diagnosticar y corregir

### 7.1 Prueba operativa recomendada (la más rápida)

1. **Cierra el Monitor Serie de Arduino** (o cierra Arduino IDE por completo).
2. **Desconecta el flasher FTDI** (COM6) si no lo estás usando.
3. Si es posible, **deshabilita los puertos Bluetooth COM4/COM5** en el Administrador de dispositivos, o al menos no los uses.
4. Abre `Tesis.exe`.
5. Entra a **Captura de datos**.
6. En el campo de puerto escribe **`COM3`** (no dejes el autodetectado).
7. Registra la MAC del ESP-01S que esté encendido, en la extremidad correspondiente.
8. Pulsa **“Guardar e Iniciar”**.
9. Observa el log:
   ```powershell
   Get-Content "$env:USERPROFILE\AppData\LocalLow\DefaultCompany\Tesis\Player.log" -Wait
   ```
   Debe aparecer:
   ```
   [SISTEMA CONEXION] Conectado exitosamente en COM3 a 1000000 baudios.
   ```
   y no debe aparecer `Conectado ... COM4/COM5/COM6`.

### 7.2 Verificar que COM3 realmente tiene datos

Con Arduino cerrado y la app cerrada (solo un programa puede abrir el puerto):

```powershell
$p = New-Object System.IO.Ports.SerialPort 'COM3',1000000,'None',8,'One'
$p.ReadTimeout = 2000
$p.DtrEnable = $false
$p.RtsEnable = $false
try {
  $p.Open()
  Start-Sleep -Milliseconds 1000
  1..10 | ForEach-Object {
    try { $p.ReadLine() } catch { }
  }
} finally {
  if ($p.IsOpen) { $p.Close() }
  $p.Dispose()
}
```

- Si salen líneas `{...}`, el receptor y los nodos están bien; el problema es la app (puerto/MAC/parseo).
- Si no sale nada, revisa que los nodos estén encendidos, que la MAC de destino en `b` sea la correcta y que el receptor esté en `sketch_oct23a`.

> Nota: en una prueba de esta sesión se abrió COM3 a 1M y no llegaron líneas en 3 s. Probablemente los nodos estaban apagados o el puerto se abrió con DTR/RTS en false. No usar esa prueba aislada como conclusión.

### 7.3 Verificar la MAC configurada

- En la app, la MAC de cada extremidad debe ser la del **ESP-01S**, no la del receptor.
- Puedes obtener la MAC de cada nodo:
  - del Monitor Serie del receptor (primera columna de cada trama),
  - o de la etiqueta/sticker del ESP-01S,
  - o del log de la app cuando detecta un sensor nuevo.
- Si la app no tiene la MAC, aparecerá `SENSOR FUERA DE LÍNEA` aunque el serial reciba datos.

### 7.4 Verificar el log de la app

Busca en `Player.log`:

| Mensaje | Significado |
|---|---|
| `Conectado exitosamente en COM3` | Puerto correcto |
| `Conectado exitosamente en COM4/COM5/COM6` | **Puerto equivocado**; cerrar Arduino/desconectar flasher |
| `Puerto abierto (COMx) pero sin datos entrantes` | Puerto abierto, pero no llegan tramas o es otro dispositivo |
| `[NUEVO SENSOR DETECTADO]` | Llegan datos de una MAC no configurada |
| `[PARSE] Error procesando dato` | Trama mal formada o baudios incorrectos |
| `Configuración cargada: N sensores vinculados` | MACs y huesos cargados |

### 7.5 Corrección de fondo (si se puede modificar la app)

La app instalada es un build de Unity. Los `.cs` de `Tesis_Data` **no se ejecutan**; el runtime usa `Assembly-CSharp.dll`.

Para corregir de verdad el comportamiento de puerto habría que:

1. Completar la entrega de `Tesis Unity\` y validar una importación limpia (faltantes en `docs/unity-roadmap.md`).
2. Cambiar `Conexion.ConnectToPort()` para:
   - preferir explícitamente COM3 o el puerto configurado,
   - no abrir Bluetooth/flasher como fallback,
   - reintentar cada N segundos,
   - opcionalmente usar `DtrEnable/RtsEnable = true`.
3. Recompilar y reinstalar.

Alternativa de parche binario (no recomendada sin respaldo):

- Respaldar `Tesis_Data\Managed\Assembly-CSharp.dll`.
- Usar dnSpy/ILSpy para editar `ConnectToPort`/`InicializarPuertoCOM`.
- Probar en una copia.

**No editar los `.cs` de `Tesis_Data` esperando que la app cambie en caliente.**

### 7.6 Workaround avanzado (solo si se necesita Arduino y app a la vez)

Se puede usar un splitter de puertos virtual (com0com + hub4com) para replicar COM3 en dos puertos. No está instalado y no es necesario para la operación normal. La solución correcta es **no tener dos programas sobre el mismo COM**.

---

## 8. Cómo flashear y probar

### 8.1 Receptor ESP32

```powershell
$cli = "C:\Users\Mario\AppData\Local\Programs\Arduino IDE\resources\app\lib\backend\resources\arduino-cli.exe"
& $cli core list
# Debe existir esp32:esp32 3.3.12
& $cli board list
# Debe aparecer COM3
```

En Arduino IDE:

- Placa: **ESP32 Dev Module**
- Puerto: **COM3**
- Core: **esp32 3.3.12**
- Monitor: **1.000.000**

### 8.2 Nodos ESP-01S

1. Core **esp8266 3.1.2** ya instalado (verificado el 2026-12-02).
2. Si se usa otro PC, agregar la URL:
   ```
   https://arduino.esp8266.com/stable/package_esp8266com_index.json
   ```
3. Placa: **Generic ESP8266 Module**.
4. Puerto: **COM6** (FTDI).
5. `Flash Size: 1MB (FS:none)`, `Upload Speed: 115200`.
6. Modo **PROG** y 3.3 V.
7. Grabar `sketch_oct23b` con la MAC del receptor actualizada.

### 8.3 Prueba mínima de un nodo

1. Un solo ESP-01S encendido.
2. Receptor con `sketch_oct23a`.
3. Monitor Serie a 1M: deben salir tramas con la MAC del nodo.
4. Cerrar Arduino.
5. Abrir `Tesis MoCap`, poner COM3, registrar esa MAC, “Guardar e Iniciar”.
6. El panel del sensor debe dejar de decir `SENSOR FUERA DE LÍNEA`.
7. Mover el sensor y verificar el avatar.

### 8.4 Script para obtener MACs sin Arduino

Desde la raíz del repositorio:

- `macs_esp01.bat` — menú para doble clic.
- `macs_esp01.ps1` — script de captura y auditoría.

**Modo Flasher (recomendado para etiquetar cada ESP-01S):**

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\macs_esp01.ps1 -Modo Flasher
```

- Usa `esptool.exe` y el flasher FTDI en **COM6**.
- El ESP-01S debe estar en modo **PROG**.
- No requiere receptor, nodos encendidos ni Arduino IDE.
- Lee la MAC directamente del chip.

**Modo Receptor (para ver todos los nodos activos):**

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\macs_esp01.ps1 -Modo Receptor -Segundos 30
```

- Abre **COM3 a 1.000.000** y parsea las tramas `{MAC,...}`.
- Requiere que los nodos estén encendidos y transmitiendo.
- **Cierra `Tesis MoCap` y el Monitor Serie de Arduino** (solo un programa puede abrir COM3).
- Guarda el resultado en `macs_detectadas.csv` en la raíz del repositorio.
- Si hay varios nodos, los lista todos; para asociarlos a una extremidad, enciende uno a la vez o usa la app.

**Modo Auditoría (detectar módulos que no transmiten):**

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\macs_esp01.ps1 -Modo Auditoria
```

Uso:

1. Enciende **todos** los nodos y ejecuta el modo **Receptor** (opción 2) para generar `macs_detectadas.csv`.
2. Ejecuta el modo **Auditoría** (opción 3).
3. El script va pidiendo cada ESP-01S: lo colocas en el flasher, pulsas Enter y lee su MAC con `esptool`.
4. Compara esa MAC con la última captura:
   - `OK`: el módulo sí transmitió.
   - `NO_TRANSMITE`: el módulo no aparece en la captura; es el sospechoso.
   - Si `esptool` no puede leer la MAC, el ESP-01S podría estar dañado.
5. Guarda `macs_auditoria.csv` en la raíz del repositorio con `MAC,Estado,Fecha`.

Si hay 6 nodos encendidos y solo aparecen 5, la auditoría identifica cuál de los 6 módulos no está transmitiendo. Ese es el objetivo actual.

También se puede ejecutar el `.bat` y elegir la opción 1, 2 o 3.

---

## 8.5 Ejes, montaje y perfiles de ejercicio

Los sensores son **intercambiables**: no están atados a una parte del cuerpo. Por eso el preset debe atarse al **slot corporal** de la app (`Cadera`, `Pecho`, `Brazo Derecho`, etc.), no al sensor físico.

### 8.5.1 Regla importante

Los ejes no dependen del ejercicio elegido, sino de **cómo quedó montado el sensor**. El ejercicio define:

- qué segmentos se usan,
- en qué parte del cuerpo va cada sensor,
- qué movimiento de referencia se compara.

Si el sensor no se mueve de sitio, el mismo mapa de ejes sirve para press banca, press inclinado, press militar, etc.

La app 5.1.2 solo permite permutaciones/signos (`x, -x, y, -y, z, -z`) y calibración T-pose. No trae perfiles por ejercicio ni offset automático de cuaternión.

### 8.5.2 Configuraciones sugeridas de 6 sensores

| Ejercicio | 6 slots sugeridos | Notas de montaje |
|---|---|---|
| Press banca plano | Pecho, Brazo Der., Brazo Izq., Antebrazo Der., Antebrazo Izq., Cadera | Pecho en esternón; brazos en cara lateral; cadera en sacro para arco/leg drive |
| Press banca inclinado | Los mismos 6 | Pecho un poco más alto (clavícula); mismo mapa si no se gira el sensor |
| Press militar / hombros | Pecho, Brazo Der., Brazo Izq., Antebrazo Der., Antebrazo Izq., Cadera | Similar a banca, pero de pie/sentado |
| Sentadilla | Cadera, Pecho, Muslo Der., Muslo Izq., Pierna Der., Pierna Izq. | Muslos y piernas en cara lateral, lejos de la rodilla |
| Peso muerto | Cadera, Pecho, Muslo Der., Muslo Izq., Pierna Der., Pierna Izq. | Cadera y pecho son clave para el bisagra de cadera |
| Curl / tríceps / brazos | Pecho, Cadera, Brazo Der., Antebrazo Der., Brazo Izq., Antebrazo Izq. | Para unilateral se puede usar un solo brazo + tronco |
| Push-up / dip | Pecho, Cadera, Brazo Der., Brazo Izq., Antebrazo Der., Antebrazo Izq. | Manos/antebrazos para seguir la barra o el apoyo |
| Pull-up | Pecho, Cadera, Brazo Der., Brazo Izq., Antebrazo Der., Antebrazo Izq. | Antebrazos siguen la flexión del codo |
| Sentadilla calisténica | Cadera, Pecho, Muslo Der., Muslo Izq., Pierna Der., Pierna Izq. | Igual que sentadilla con barra |

### 8.5.3 Montaje recomendado

- **Tronco (pecho, cadera):** sensor plano sobre esternón/sacro, con un criterio fijo de ejes (ej. X derecha, Y arriba, Z adelante).
- **Brazos:** cara lateral del brazo/antebrazo, X a lo largo del hueso (distal), Y adelante, Z lateral.
- **Muslos/piernas:** cara lateral, X distal, Y adelante, Z lateral, lejos de la rodilla.
- Usar correas firmes, marcar izquierda/derecha y repetir la misma posición en cada sesión.
- Evitar músculos que cambian mucho de volumen y zonas cerca de articulaciones.

### 8.5.4 Cómo predeterminar los ejes sin recompilar

La vía práctica es un **gestor de presets** que escriba las claves de Unity PlayerPrefs:

```
HKCU\Software\DefaultCompany\Tesis
MoCap_MapX_<NombreDelSlot>
MoCap_MapY_<NombreDelSlot>
MoCap_MapZ_<NombreDelSlot>
```

Flujo:

1. Calibrar una vez cada grupo de montaje en la app (tronco, brazo, antebrazo, muslo, pierna).
2. Guardar y exportar los valores actuales a un JSON de presets.
3. Para cada ejercicio, aplicar al registro los mapas de los 6 slots correspondientes.
4. Abrir `Tesis.exe`; la app carga los mapas y el usuario solo pulsa “Guardar e Iniciar”.

Esto se puede hacer con un script `.ps1` + `.bat` sin tocar la app.

### 8.5.5 Solución automática de verdad

La solución robusta es un **offset de cuaternión por sensor**:

- En T-pose se guarda la orientación del sensor y la del hueso.
- En runtime se aplica el offset y se elimina la necesidad de los dropdowns.
- Funciona con cualquier rotación de montaje, no solo 90°.

**Corrección (2026-12-02):** el build 5.1.2 **ya trae la mitad de esto**, y conviene no reinventarlo. `ControladorHuesosMoCap.cs` tiene:

```csharp
private Dictionary<HumanBodyBones, Quaternion> sensorRotCalibracion = ...;
public void CalibrarTPose() { ... sensorRotCalibracion[bone] = rawSensorRot; ... }
...
Quaternion qRelLocal = Quaternion.Inverse(sensorRotCalibracion[bone]) * rawSensorRot;
```

Es decir: la referencia se captura sola en los primeros frames (o al pulsar `C`) y la rotación del hueso se calcula como `relative = inverse(q_ref) * q_sensor`, que es exactamente el offset relativo. Lo que **falta** no es el offset, es:

- **persistirlo por slot** entre sesiones (hoy se recalcula al arrancar o con `C`, y se reajusta cuando el movimiento es menor a 30),
- que **sustituya** a `mapX/mapY/mapZ`, que hoy se aplican antes de Madgwick y siguen siendo necesarios si el montaje está rotado.

Eso sí requiere el proyecto Unity completo. Mientras tanto, presets por slot + montaje repetible es lo viable.

---

## 9. Archivos del workspace

| Ruta | Rol |
|---|---|
| `sketch_oct23a\sketch_oct23a.ino` | Receptor ESP32 (usar este) |
| `sketch_oct23b\sketch_oct23b.ino` | Emisor ESP-01S (usar este en nodos) |
| `AGENTS.md` | Este documento |
| `README.md` | Entrada para humanos |
| `CLAUDE.md` | Instrucciones cortas para Claude Code (rol líder) |
| `init.ps1` | Verificación del arnés |
| `feature_list.json` | Backlog de features |
| `CHECKPOINTS.md` | Criterios de done |
| `.gitignore` / `.gitattributes` | Excluye el build de Unity; fuerza CRLF en `.bat` |
| `progress\` | Estado de sesiones |
| `docs\` | Arquitectura, convenciones, verificación, presets, harness, roadmap Unity |
| `.agents\` | Roles líder/implementador/revisor |
| `presets\presets_ejes.json` | Presets de ejes por slot/ejercicio |
| `scripts\` | Gestor de presets (4 `.ps1`) |
| `macs_esp01.ps1` | MACs y auditoría de módulos ESP-01S (modos Flasher/Receptor/Auditoria) |
| `macs_esp01.bat` | Menú para doble clic del script de MACs |
| `presets_ejes.bat` | Menú para doble clic del gestor de presets |
| `tests\test_presets.ps1` | Pruebas del gestor de presets (142 assertions) |
| `tests\run_all.ps1` | Ejecuta todos los `test_*.ps1` |
| `Tesis Unity\` | Proyecto Unity parcialmente recuperado |
| `Tesis Unity\Assets\Scripts\` | Fuente C# de trabajo (19 scripts) |
| `scripts\unity_preflight.ps1` | Verificaciones estáticas del proyecto Unity |
| `backups\MANIFEST.md` | Ubicación y SHA-256 del DLL archivado |
| `C:\Semillero-local\` | Entrega original, respaldo y ejecutables locales |
| `references\firmware-legacy\` | Firmware viejo de referencia (20 bytes) |
| `references\firmware-legacy\ICM20948\Test_dersarollo 2.html` | Visor HTML de referencia (1 Mbps, formato actual) |
| `docs\manuales\Manual de Usuario Semillero.docx` | Manual de usuario (1 Mbps, hardware) |
| `docs\manuales\Manual de Sistema_Semillero_GIMATICA.docx` | Manual de sistema (protocolo actual y diagramas históricos identificados) |

---

## 10. Inconsistencias documentales

- El `README.md` del repositorio viejo y los diagramas históricos del manual de sistema muestran **cuaterniones de 16 bytes**. La operación actual usa **22 bytes binarios por ESP-NOW** y **texto CSV por serial a 1.000.000 baudios**.
- Ambos manuales describen el protocolo actual. Las figuras históricas y las capturas ilustrativas se identifican en sus respectivas secciones.
- `sketch_oct23a.ino` dice “ESP32-S3” en el comentario, pero funciona en **ESP32 DevKit V1 clásica**.
- El código viejo `ICM20948/Emisor.cpp` y `Receptor.cpp` usa **20 bytes**; el actual usa **22**.
- El visor HTML de `references\firmware-legacy\ICM20948\` abre a **1.000.000** y parsea el formato actual.
- `docs/unity-roadmap.md` trataba H-005 como si el offset hubiera que “agregarlo”. El build 5.1.2 ya lo trae parcialmente (ver 8.5.5).

---

## 11. Reglas y cosas que NO hacer

- **No** abras Arduino IDE (Monitor Serie) y `Tesis MoCap` al mismo tiempo sobre COM3.
- **No** dejes el flasher FTDI conectado mientras la app intenta conectarse; puede ser elegido como COM6.
- **No** uses 5 V en el ESP-01S.
- **No** grabes `sketch_oct23b` en la ESP32 ni `sketch_oct23a` en un ESP-01S.
- **No** mezcles firmware de 20 bytes con el receptor de 22 bytes.
- Cambia el código de la app en `Tesis Unity\Assets\Scripts\` y genera un nuevo build cuando se complete la entrega.
- **No** cambies el baudios del receptor sin cambiar también la app y el visor.
- Para restaurar `Assembly-CSharp.dll` en la copia que ejecutas, sigue `backups/MANIFEST.md`.
- Antes de parchear `Assembly-CSharp.dll`, haz una copia de respaldo.

---

## 12. Próximos pasos / TODO

- [x] Confirmar que `Tesis MoCap` abre **COM3** y no COM4/5/6: el `Player.log` del 2026-12-02 registra `Conectado exitosamente en COM3 a 1000000 baudios`, así que en esa sesión el conflicto de puerto **no** era la causa. El problema fue que no llegaban tramas (nodos apagados o sin MAC registrada).
- [ ] Reemplazar las **diez MACs de ejemplo** (`84:CC:A8:12:34:5x/6x`) por las reales de cada ESP-01S (ver 6.1). Sin esto el avatar no puede mover esos huesos.
- [ ] Instalar el core **esp8266** en este equipo para poder compilar y flashear los nodos (hoy solo hay `esp32`).
- [ ] Cerrar Arduino IDE/Monitor Serie antes de iniciar la app.
- [ ] Desconectar el flasher FTDI (COM6) durante la operación.
- [ ] Registrar en la app la MAC de cada ESP-01S (no la del receptor).
- [ ] Probar con **un solo nodo** y una sola extremidad.
- [ ] Verificar que el panel del sensor cambie de `SENSOR FUERA DE LÍNEA` a datos.
- [ ] Si la app sigue sin datos, probar COM3 con PowerShell y revisar `DtrEnable/RtsEnable`.
- [ ] Completar la entrega Unity y validar el build antes de corregir `Conexion.ConnectToPort()` / `GestorConfiguracionInicial.InicializarPuertoCOM()`.

---

## 13. Créditos

Proyecto del semillero **GIMATICA** / **SINCO**, Universidad de Cartagena, Programa de Ingeniería de Sistemas. Sistema de captura de movimiento con ESP-NOW, ICM-20948 y `Tesis MoCap`.
