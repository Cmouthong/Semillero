# Traslado de SINCO a otro equipo Windows

## Qué llevar

- Copia del repositorio con su carpeta `.git`. El repositorio todavía se llama `Semillero`; en Unity Hub se abre `Tesis Unity/` desde su raíz.
- El modelo `Tesis Unity/Assets/Kevin Iglesias/Human Animations/Models/HumanM_Model.fbx` **y su `.meta`** (GUID `2faa610713d3b3c439473daa55e8c60a`). La copia USB los incluye en su ruta de Unity. Si clonas desde GitHub, restáuralos desde la USB o desde el paquete autorizado [Human Basic Motions FREE](https://assetstore.unity.com/packages/3d/animations/human-basic-motions-free-154271).
- El receptor ESP32 con su cable USB de datos y los nodos cargados que vayas a usar.
- `Opcional/` incluye el controlador del receptor CP210x y puede contener un analizador de una entrega anterior.

En el otro equipo, copia la carpeta de la USB a un disco local con una ruta corta y sigue el [arranque desde una copia limpia](architecture.md#arranque-desde-una-copia-limpia). Si ya generaste `analizador_mocap_dtw.exe` desde la versión que vas a trasladar, puedes llevarlo junto al proyecto en `Tesis Unity/codigos python/`. `Opcional/comparar_sesiones.exe` y **Tesis MoCap 5.1.2** corresponden a entregas anteriores. Consulta el [diagnóstico serie](architecture.md#diagnóstico-del-enlace-serie) para configurar el COM de destino.

## Retomar H-005

H-005 está cerrada sin el requisito de un ensayo instrumentado a 30°. El banco físico anterior y sus medidas se conservan como [evidencia histórica](../progress/impl_H-005.md#runner-físico-preparado-para-el-sensor-4). Para calibrar en el montaje habitual, sigue la [guía de usuario](../Tesis%20Unity/Documentacion/Perfiles%20de%20ejercicio.md#preparar-y-comprobar-los-sensores).

Los PlayerPrefs viven en el registro de Windows de cada usuario y no viajan con el proyecto. En el nuevo equipo configura el puerto y las MAC de nuevo (el #4 es `CC:50:E3:3B:C4:81`, slot `Cadera`) y calibra con el montaje que vayas a usar. Las grabaciones y los vídeos se trasladan por separado.
