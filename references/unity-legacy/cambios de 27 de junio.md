# Registro de Cambios - 27 de Junio de 2026

> **Bitácora histórica.** Las rutas locales de código corresponden a la máquina de origen. EasyChart se usaba en una versión anterior.

Este documento detalla las modificaciones y tareas de mantenimiento realizadas en el proyecto de Tesis de Captura de Movimiento (MoCap) en esta fecha.

---

## 1. Análisis del Flujo de Recepción de Datos (Unity)
Se realizó una auditoría y documentación detallada del script de comunicación [Conexion.cs](file:///D:/Creacion%20de%20juegos/Tesis/Assets/Scripts/Conexion.cs) para clarificar cómo se reciben, procesan y distribuyen los datos biomecánicos:
*   **Conexión Física:** Lectura en hilo secundario a través de `SerialPort` por el puerto `COM2` a `115200` o `921600` baudios, forzando la desactivación de las señales `DTR` y `RTS` para evitar el reinicio físico del hardware receptor.
*   **Formatos Soportados:** 
    *   *Formato A (CSV entre llaves):* `{MAC,ax,ay,az,gx,gy,gz,mx,my,mz}` (optimizado, parseado con `CultureInfo.InvariantCulture`).
    *   *Formato B (JSON estándar):* Decodificación directa a clase `IMUData` mediante `JsonUtility.FromJson`.
*   **Procesamiento (Fusión de Datos):** Fusión y reducción de ruido con el algoritmo `FiltroMadgwick` por cada sensor inercial activo.
*   **Mapeo de Coordenadas:** Conversión del cuaternión resultante de la IMU (Z-Up, diestra) a Unity (Y-Up, siniestra) intercambiando e invirtiendo los ejes `Y` y `Z` (`qy = -z` y `qz = -y`).
*   **Destino de los Datos:** Guardado en el diccionario dinámico `SensoresActivos` para ser consumido por el avatar virtual (`ControladorHuesosMoCap.cs`) y la grabación biométrica (`GrabadorDatosCSV.cs`).

---

## 2. Limpieza de Advertencias de Compilación en EasyChart
Se silenciaron múltiples advertencias molestas causadas por obsolescencias del **UI Toolkit** en versiones modernas de Unity (como Unity 2023+ o Unity 6) y variables no leídas en el plugin de visualización de gráficos `EasyChart`. 

Esto se realizó de forma segura usando directivas `#pragma warning disable` en los siguientes archivos para no alterar su lógica ni arriesgar la compatibilidad de la librería:

### Archivos Modificados:

#### 1. [ChartElement.cs](file:///D:/Creacion%20de%20juegos/Tesis/Assets/EasyChart/Scripts/Runtime/ChartElement.cs)
*   **Advertencias silenciadas:** `CS0618` (Obsolescencia de `UxmlFactory` y `VisualElement.UxmlTraits` del UI Toolkit).

#### 2. [ChartLabelController.cs](file:///D:/Creacion%20de%20juegos/Tesis/Assets/EasyChart/Scripts/Runtime/Internal/ChartLabelController.cs)
*   **Advertencias silenciadas:** `CS0618` (Obsolescencia de `VisualElement.transform` e `ITransform.scale` en favor de `VisualElement.style.scale`).

#### 3. [ChartLegendController.cs](file:///D:/Creacion%20de%20juegos/Tesis/Assets/EasyChart/Scripts/Runtime/Internal/ChartLegendController.cs)
*   **Advertencias silenciadas:** `CS0618` (Obsolescencia de `IStyle.unityBackgroundScaleMode`).

#### 4. [LineSeriesRenderer.cs](file:///D:/Creacion%20de%20juegos/Tesis/Assets/EasyChart/Scripts/Runtime/Layers/LineSeriesRenderer.cs)
*   **Advertencias silenciadas:** `CS8321` (Función local `DrawClippedLine` declarada pero no utilizada en el renderizador).

#### 5. [UGUIChartBridge.cs](file:///D:/Creacion%20de%20juegos/Tesis/Assets/EasyChart/Scripts/Runtime/UGUI/UGUIChartBridge.cs)
*   **Advertencias silenciadas:** `CS0618` (Obsolescencia de `VisualElement.transform` e `ITransform.scale` en la vinculación con la interfaz UGUI).

#### 6. [ChartLabelRefreshController.cs](file:///D:/Creacion%20de%20juegos/Tesis/Assets/EasyChart/Scripts/Runtime/Internal/ChartLabelRefreshController.cs)
*   **Advertencias silenciadas:** `CS0414` (El campo privado `_scheduled` se asigna pero nunca se lee).

#### 7. [EasyChartLibraryWindow.cs](file:///D:/Creacion%20de%20juegos/Tesis/Assets/EasyChart/Scripts/Editor/EasyChartLibraryWindow.cs)
*   **Advertencias silenciadas:** `CS0618` y `CS0414` (Obsolescencia de `EventBase.PreventDefault()` y campo sin leer `_jsonExampleMode` en el editor del plugin).

#### 8. [EasyChartLibraryWindow.Tree.cs](file:///D:/Creacion%20de%20juegos/Tesis/Assets/EasyChart/Scripts/Editor/EasyChartLibraryWindow.Tree.cs)
*   **Advertencias silenciadas:** `CS0618` (Obsolescencia de `EventBase.PreventDefault()` al interceptar eventos de arrastrar y soltar elementos de UI Toolkit en el editor).
