# Manual de Integración: EasyChart y Selectores de Archivos Nativos (Win32) en Unity 6

> **Referencia histórica.** EasyChart, el reporte y las rutas de este documento corresponden a una versión anterior. Consulta [Registro y análisis de sesiones](../../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md) para el analizador DTW y el gráfico nativo vigentes.

Este documento detalla la implementación, el flujo de arquitectura y los pasos paso a paso para configurar y utilizar el sistema de visualización interactiva **EasyChart** junto con los **Selectores de Archivos Nativos de WindowsExplorer** en la escena de comparación cinemática.

---

## 1. Introducción y Arquitectura de la Solución

Anteriormente, la escena de comparación cinemática dependía de un gráfico estático de Matplotlib renderizado en Python, guardado en disco como una imagen PNG e importado de forma asíncrona a Unity. Aunque esta solución cumplía el estándar técnico, presentaba limitaciones de interacción y dependía de la latencia de renderizado de archivos.

El nuevo sistema implementado migra esta lógica hacia una **gráfica de barras interactiva nativa** dentro de Unity Canvas empleando el Asset **EasyChart**, alimentado por una transferencia de datos serializada en formato **JSON** desde Python. Adicionalmente, se reemplazaron los inputs de texto rígidos por **selectores de archivos nativos de WindowsExplorer** que se despliegan directamente al presionar los botones del Canvas.

```mermaid
graph TD
    A["Usuario (Canvas UI)"] -->|1. Clic Botón CSV| B["Selector de Archivos Nativo (Windows dialog)"]
    B -->|2. Retorna ruta física .csv| C["ComparadorSesionesMoCap.cs (C#)"]
    C -->|3. Copiado de seguridad si está fuera| D[("Carpeta Registros_MoCap")]
    C -->|4. Lanza Subproceso Oculto con argumentos| E["python.exe comparar_sesiones.py"]
    E -->|5. Procesa Random Forest (IA)| F["Imprime __JSON_DATA__:{...}"]
    F -->|6. Captura y parsea JSON| C
    C -->|7. Inyecta ChartFeed JSON| G["EasyChart (UGUI Runtime JSON)"]
    G -->|8. Renderiza Gráfico Animado| H["Visualización en Canvas"]
```

---

## 2. Lógica del Selector de Archivos Nativo (P/Invoke)

Para permitir que el usuario examine su computadora y seleccione archivos `.csv` en tiempo de ejecución, se implementó una integración directa con la API nativa de Windows (`comdlg32.dll`) utilizando marshalling de estructuras de C++.

### Ventajas de este enfoque frente a otros métodos:
*   **Compilación Segura (Zero Errors)**: No utiliza la directiva de edición `UnityEditor.EditorUtility`, la cual está restringida y bloquea la compilación (build) del ejecutable de producción. Este script compilará perfectamente en producción `.exe` y en el editor de Unity.
*   **Cero dependencias externas**: No requiere importar paquetes pesados de terceros o configurar plugins de terceros en el proyecto.
*   **Gestión de Rutas Inteligente**: Si el ciclista selecciona un archivo `.csv` desde cualquier otra carpeta de su computadora, el script realiza de manera silenciosa una copia del archivo dentro de la carpeta local de la tesis (`D:\Creacion de juegos\Tesis\Registros_MoCap`). Esto garantiza que el subproceso de Python pueda leer la sesión inercial de inmediato sin fallos de rutas o permisos del sistema de archivos.

---

## 3. Integración en Tiempo de Ejecución con EasyChart

El asset EasyChart en UGUI utiliza un modelo de inyección de datos en tiempo de ejecución mediante la clase `UGUIRuntimeJsonInjection`. El script de C# construye de forma dinámica la firma del modelo `ChartFeed` estructurada en formato JSON:

```json
{
  "axes": [
    {
      "axisId": "XBottom",
      "labels": ["Rodilla Izquierda", "Cadera Derecha", "Tobillo Izquierdo"]
    }
  ],
  "series": [
    {
      "name": "Peso de Desviación %",
      "datas": [
        { "value": 39.15 },
        { "value": 24.09 },
        { "value": 13.13 }
      ]
    }
  ]
}
```

### Algoritmo de Mapeo Tolerante
Dado que Python devuelve los nombres de las articulaciones con sufijos de unidades (ej. `"Tobillo_Izq(deg)"` o `"Rodilla_Der(deg)"`), se desarrolló en C# un algoritmo que normaliza las cadenas en tiempo de ejecución:
1. Convierte todo el texto a minúsculas.
2. Elimina espacios en blanco intermedios y guiones bajos (`_`).
3. Remueve sufijos de grados como `(deg)`.
4. Utiliza comparaciones por subcadenas (`Contains`).
Esto permite que se realice la coincidencia correcta sin importar si en Unity la barra se configuró como `"Tobillo_Izq"` y en Python se devolvió como `"Tobillo_Izq(deg)"`.

---

## 4. Instrucciones Paso a Paso para la Configuración en Unity 6

Como la lógica del código ya está completamente implementada, debes seguir estos sencillos pasos en el Editor de Unity 6 para configurar las referencias visuales de tu Canvas:

### Paso 1: Configurar el Prefab de EasyChart en el Canvas
1. Elige un prefab de EasyChart desde la carpeta del Asset (por ejemplo: `Assets/EasyChart/Prefabs/UGUI/UGUI Bar Chart` o `UGUI Column Chart`).
2. Arrástralo y suéltalo dentro del panel derecho de tu Canvas (el espacio que está reservado para la gráfica).
3. Selecciona el objeto del gráfico en la Jerarquía.
4. Ve al Inspector, presiona el botón **Add Component** y busca: **`UGUI Runtime JSON Injection`** para agregarlo.

### Paso 2: Vincular las referencias en el Inspector del Canvas
1. Selecciona el GameObject que controla la escena de comparación (por ejemplo, el objeto raíz del Canvas o un objeto `GestorComparacion` vacío).
2. Asegúrate de tener asignado el script **`ComparadorSesionesMoCap`**.
3. Arrastra las referencias desde la Jerarquía al Inspector del script:
   * **Text Resultados**: Arrastra el componente de texto `TextMeshPro - Text` del panel izquierdo (el que muestra `"Resultados..."`).
   * **Chart Injection**: Arrastra el GameObject del gráfico de EasyChart (el que configuramos en el Paso 1).
   * **Input Archivo Base**: Arrastra el componente de entrada de texto (`TMP_InputField`) correspondiente a *"Archivo base csv"*.
   * **Input Archivo Comparar**: Arrastra el componente de entrada de texto (`TMP_InputField`) correspondiente a *"Archivo a comparar csv"*.

### Paso 3: Asignar Eventos OnClick en los Botones del Canvas
Debes configurar cada botón de la UI para que llame a las funciones correctas del script cuando el ciclista haga clic en ellos:

1.  **Botón "Archivo base csv"**:
    *   Selecciona este botón en la Jerarquía.
    *   En su componente **`Button`** ➔ **`On Click ()`**, haz clic en el botón **`+`**.
    *   Arrastra el GameObject que tiene tu script `ComparadorSesionesMoCap` al campo de objeto.
    *   En el menú desplegable de la derecha, selecciona: **`ComparadorSesionesMoCap` ➔ `SeleccionarArchivoBaseUI()`**.
2.  **Botón "Archivo a comparar csv"**:
    *   Selecciona este botón en la Jerarquía.
    *   En su componente **`Button`** ➔ **`On Click ()`**, haz clic en el botón **`+`**.
    *   Arrastra el GameObject con tu script `ComparadorSesionesMoCap`.
    *   Selecciona la función: **`ComparadorSesionesMoCap` ➔ `SeleccionarArchivoCompararUI()`**.
3.  **Botón verde "Iniciar"**:
    *   Selecciona este botón en la Jerarquía.
    *   En su componente **`Button`** ➔ **`On Click ()`**, haz clic en el botón **`+`**.
    *   Arrastra el GameObject con tu script `ComparadorSesionesMoCap`.
    *   Selecciona la función: **`ComparadorSesionesMoCap` ➔ `EjecutarComparacionConIA()`**.
4.  **Botón rojo "Volver a el menú"**:
    *   Selecciona este botón en la Jerarquía.
    *   En su componente **`Button`** ➔ **`On Click ()`**, haz clic en el botón **`+`**.
    *   Arrastra el GameObject que tenga el script **`GestorMenuPrincipal`** de tu escena.
    *   Selecciona la función: **`GestorMenuPrincipal` ➔ `IrAlMenuPrincipal()`**.

---

## 5. Requisitos de Dependencias en Windows
Para asegurar la comunicación correcta del subproceso silencioso, la computadora debe contar con las siguientes librerías de Python instaladas:

```bash
pip install pandas numpy scikit-learn matplotlib
```
El ejecutable `python.exe` debe estar registrado en las variables de entorno de Windows (`PATH`).

---
*Manual técnico desarrollado el 31 de Mayo de 2026. Todos los scripts de C# y de Python han sido actualizados, depurados y validados con éxito para su compilación e interactividad en tiempo de ejecución.*
