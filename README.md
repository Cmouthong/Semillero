# SINCO — sistema de captura de movimiento

SINCO es un prototipo para quienes entrenan fuerza o estudian el movimiento durante el entrenamiento. Con sensores corporales muestra el movimiento en un avatar de Unity, guarda los ángulos de la sesión en CSV y permite compararlos con una referencia.

Incluye cinco perfiles: **Press banca plano**, **Press banca inclinado**, **Press de hombros de pie**, **Sentadilla** y **Peso muerto**. Cada uno propone seis segmentos y trae una referencia sintética para probar la comparación. **Sin carga externa** marca un ensayo del mismo gesto sin peso añadido; es una condición de la sesión y no modifica el cálculo. Para un gesto de calistenia distinto, como una flexión en el suelo, usa **Configuración manual** y un CSV de referencia propio, o [crea un perfil en Unity](docs/architecture.md#añadir-un-perfil).

## Preparar una copia limpia en Windows

1. Desde la raíz del repositorio, ubica el proyecto en `Tesis Unity/`. Necesitas **PowerShell 5.1 o superior**, Unity Hub y **Unity 6000.5.8f1** con licencia activa, según [`ProjectVersion.txt`](Tesis%20Unity/ProjectSettings/ProjectVersion.txt).
2. Con Unity cerrado, restaura el avatar original de [Human Basic Motions FREE](https://assetstore.unity.com/packages/3d/animations/human-basic-motions-free-154271). Indica el `.unitypackage` local o una carpeta con `HumanM_Model.fbx` y su `.meta` original:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\preparar_desarrollo.ps1 -OrigenAvatar "C:\Ruta\Human Basic Motions FREE.unitypackage"
   ```

   La [guía técnica](docs/architecture.md#restaurar-el-avatar-original) explica cómo conseguir el recurso y qué rutas admite el script. Si el par ya está en el clon, ejecuta el comando sin `-OrigenAvatar` para comprobarlo.
3. Para comparar CSV, [prepara el analizador](Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md#preparar-el-analizador): usa `python.exe` con sus dependencias en el `PATH` que hereda Unity, o genera el [auxiliar autónomo](Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md#preparar-el-auxiliar-autónomo). El [codificador de MP4](Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md#preparar-el-codificador-de-vídeo) solo hace falta si quieres exportar vídeo.
4. Añade `Tesis Unity/` desde Unity Hub y deja que el Editor resuelva los paquetes e importe el proyecto. Comprueba la estructura y las referencias con este comando desde la raíz del repositorio. El preflight es estático; revisa también la consola de Unity después de la importación.

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1 -RequireUnity
   ```

## Demostración rápida sin sensores

1. Abre SINCO. Si usas el Editor, abre `Assets/Scenes/MenuPrincipal.unity` en `Tesis Unity/`, pulsa **Play** y ve a **Game**.
2. Desde Inicio, pulsa **Probar sin sensores**. SINCO carga dos CSV sintéticos distintos de press banca plano: una referencia y una sesión evaluada.
3. Pulsa **Iniciar comparación** para ver la similitud angular, las cuatro series de hombros y codos y el informe. Ambos archivos se identifican como demostración. Para usar tus CSV, vuelve a Inicio y elige **Comparar archivos**.

Sigue la [demostración en la guía de usuario](Tesis%20Unity/Documentacion/Perfiles%20de%20ejercicio.md#demostración-sin-sensores) para repetirla o encontrar las gráficas. Con las dependencias de Python listas, puedes comprobar el análisis de los ejemplos sin abrir Unity, desde la raíz:

```powershell
python .\tests\verificar_analizador.py
```

El porcentaje expresa el parecido entre ángulos del avatar después de alinearlos con DTW. La demostración comprueba el flujo de comparación; no valida la técnica ni mide fuerza, carga, potencia o ritmo. Para comparar ejecuciones reales, usa grabaciones con una referencia adecuada al gesto y a la condición de la sesión.

## Capturar con sensores

1. Usa el par compatible: [emisor `sketch_oct23b`](sketch_oct23b/sketch_oct23b.ino) en los **ESP-01S + ICM-20948** y [receptor `sketch_oct23a`](sketch_oct23a/sketch_oct23a.ino) en el **ESP32 DevKit V1**. Se comunican por **ESP-NOW**, canal 1, con paquetes de **22 bytes**; el receptor envía las tramas al PC por USB a **1.000.000 baudios**. El emisor debe apuntar a la MAC del receptor. Las [notas de flasheo](AGENTS.md#8-cómo-flashear-y-probar) detallan las placas y los cores.
2. Conecta el receptor y cierra el Monitor Serie. Identifica el **COM del receptor USB CP210x** en el Administrador de dispositivos de Windows (`COM3` en el banco documentado; puede variar). En **Preparar captura**, indica ese puerto, asigna a cada segmento la **MAC del nodo** o su número de inventario y pulsa **Guardar e iniciar**. Si no llega señal, consulta el [diagnóstico del enlace serie](docs/architecture.md#diagnóstico-del-enlace-serie).
3. Comprueba que los sensores necesarios estén **En línea**. Con el montaje firme, ponte de pie con los brazos abajo y las palmas hacia los muslos. Quédate quieto y pulsa **Centrar postura** o **C**. Revisa qué segmentos se centraron para esta sesión antes de pulsar **Grabar**. Para ensayar con un solo módulo, asigna el [nodo 2 a Brazo Derecho](docs/presets.md#montaje-físico-estándar).
4. Pulsa **Detener** para guardar el CSV en `Registros_MoCap/`. Si solo grabaste **Brazo Derecho**, Captura indica **Solo telemetría**: puedes reabrir el CSV para consultar las orientaciones del sensor. **Comparar esta sesión** solo está disponible si la toma incluye series articulares respaldadas por los sensores y ha terminado el procesamiento del vídeo, si lo hay. Consulta la [guía para grabar y comparar](Tesis%20Unity/Documentacion/Perfiles%20de%20ejercicio.md#grabar-y-comparar).

## Estado del proyecto

- **Operativo en el Editor:** selección de perfiles, preparación del puerto, configuración y calibración, captura de CSV y comparación. El flujo sin sensores se ha verificado en una copia aislada y existe [evidencia previa de captura con seis nodos](progress/review_H-007.md).
- **Beta de Windows x64:** [receta de compilación e instalación](docs/distribucion-windows.md), con analizador DTW autónomo y sesiones en la carpeta de usuario.
- **Nombres y versiones:** **SINCO** es la marca del proyecto actual en `Tesis Unity/`. **Tesis MoCap 5.1.2** es la aplicación instalada de una entrega anterior. La carpeta del workspace y el repositorio de GitHub (`origin`) siguen llamándose **Semillero**.

## Documentación y contribución

- [Guía de usuario](Tesis%20Unity/Documentacion/Perfiles%20de%20ejercicio.md) · [Guía técnica y arquitectura](docs/architecture.md) · [CSV y análisis DTW](Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md)
- [Informar de errores, proponer mejoras o enviar cambios](CONTRIBUTING.md)
- [Verificación](docs/verification.md) · [Arnés de contribución](docs/harness.md) · [Convenciones](docs/conventions.md)
- [Wiki de SINCO: decisiones, evidencia y límites](docs/wiki/index.md)
- [Traslado a otro equipo](docs/traslado-unity.md) · [Presets de ejes manuales](docs/presets.md) · [Manuales y material histórico](docs/manuales/README.md)

Proyecto del semillero GIMATICA, Programa de Ingeniería de Sistemas, Universidad de Cartagena.

## Licencia

El código original de SINCO y su documentación propia se distribuyen bajo la [licencia MIT](LICENSE). Los componentes de terceros, incluidos Unity Player, el avatar, las tipografías y las dependencias del analizador, conservan sus propias licencias. Consulta los [avisos de terceros](scripts/distribucion/AVISOS.txt) y la [licencia del firmware histórico](references/firmware-legacy/LICENSE).
