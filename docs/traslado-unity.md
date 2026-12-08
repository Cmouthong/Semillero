# Traslado de SINCO a otro equipo Windows

## Qué llevar

- Copia del repositorio con su carpeta `.git`. El repositorio todavía se llama `Semillero`; en Unity Hub se abre `Tesis Unity/` desde su raíz.
- El modelo `Tesis Unity/Assets/Kevin Iglesias/Human Animations/Models/HumanM_Model.fbx` **y su `.meta`** (GUID `2faa610713d3b3c439473daa55e8c60a`). La copia USB los incluye en su ruta de Unity. Si clonas desde GitHub, restáuralos desde la USB o desde el paquete autorizado [Human Basic Motions FREE](https://assetstore.unity.com/packages/3d/animations/human-basic-motions-free-154271).
- El receptor ESP32 con su cable USB de datos, el sensor #4 cargado y el soporte con la guía de 30°. Lleva los otros cinco nodos si vas a probar el sistema completo.
- `Banco-H005/`: scripts del verificador físico y evidencia de la sesión. `Opcional/` incluye el controlador del receptor CP210x y puede contener un analizador de una entrega anterior.

En el otro equipo, copia la carpeta de la USB a un disco local con una ruta corta, por ejemplo `C:\MoCap`. Instala **Unity Hub y Unity Editor 6000.5.8f1** y activa la licencia de la cuenta de destino. Unity necesita acceso a sus paquetes en la primera importación; puede tardar mientras reconstruye `Library`. No hace falta copiar `Library`, `Temp`, `Logs`, `UserSettings` ni la instalación de Unity.

Añade `Tesis Unity/` en Unity Hub y deja terminar la importación de paquetes. Desde la raíz del repositorio, ejecuta `powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1 -RequireUnity` y abre `Assets/Scenes/MenuPrincipal.unity`. Si Windows no reconoce el receptor, instala el controlador Silicon Labs CP210x. Consulta el COM asignado; el proyecto permite indicarlo en Captura, pero el verificador físico actual exige **COM3**. Cierra el Monitor Serie de Arduino y cualquier otra aplicación que utilice ese puerto.

Para usar **Comparación**, instala las dependencias de Python o genera `Tesis Unity/codigos python/analizador_mocap_dtw.exe` con `compilar_analizador.py`. Consulta [Registro y análisis de sesiones](../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md#preparar-el-auxiliar-autónomo) para los comandos. Si ya generaste ese auxiliar desde la versión que vas a trasladar, puedes llevarlo junto al proyecto. `Opcional/comparar_sesiones.exe` corresponde a la entrega anterior. El ejecutable instalado de Tesis MoCap 5.1.2 es un producto aparte y se distribuye mediante su instalador autorizado.

## Retomar H-005

La prueba física del sensor #4 queda aplazada hasta que el usuario indique retomarla. El catálogo y el analizador se pueden verificar con datos sintéticos. Los pasos siguientes quedan como referencia para la próxima sesión física.

1. Lee [`progress/current.md`](../progress/current.md). El control alineado recuperó la referencia guardada sin **C**, pero el neutro mundial varió 18,92°. El último montaje físico medido fue de 56,05°. Las capturas previas son evidencia, y sus referencias no se deben usar como calibración de 30°.
2. Para levantar un banco nuevo, copia `Banco-H005/H005Fisico.cs`, `Preparar.ps1` y `Arrancar.ps1` juntos a una carpeta vacía de ruta corta (por ejemplo `C:\H5-nuevo`). Desde la raíz del repositorio, ejecuta `powershell -NoProfile -ExecutionPolicy Bypass -File C:\H5-nuevo\Preparar.ps1 -Repositorio (Resolve-Path .).Path`. Añade `-UnityEditorPath` si el Editor está en otra ruta. El script prepara una copia aislada para el #4 y un producto PlayerPrefs de prueba.
3. Verifica el montaje de 30° contra la referencia alineada y usa la misma pose neutra **antes de la primera trama** en las fases `Guardar` y `Recuperar`. Repite ambos giros conocidos y sus retornos; compara también la orientación mundial de `Hips` al arrancar, no solo los ángulos relativos de cada fase. El procedimiento y la limitación de rumbo 6-DoF están en [Roadmap Unity](unity-roadmap.md#arranque-y-rumbo).

Los PlayerPrefs viven en el registro de Windows de cada usuario y no viajan con el proyecto. En el nuevo equipo configura puerto y MAC de nuevo (el #4 es `CC:50:E3:3B:C4:81`, slot `Cadera`). Genera las preferencias de prueba en el primer proceso y conserva el mismo producto de prueba en el segundo. Si quieres trasladar grabaciones o vídeos propios, copia sus carpetas aparte; no son necesarias para retomar H-005.
